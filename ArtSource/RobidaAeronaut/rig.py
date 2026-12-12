# Rig the Aeronaut: armature from joints.py, distance-based weights,
# straighten arms and legs into a T-pose, make that the rest pose, export FBX for Unity Humanoid.
# Usage: blender -b --factory-startup --python rig.py -- <aeronaut_src.blend> <out.fbx> <check_img_prefix> <dir with joints.py> <textures dir>
# aeronaut_src.blend comes from prep.py (isolates the standing figure from Scaphandrier_Sketchfab.fbx, 1.9 m, feet at 0).
import bpy, sys, math
from mathutils import Vector, Matrix
from mathutils.geometry import intersect_point_line
argv = sys.argv[sys.argv.index("--") + 1:]
blend_in, fbx_out, img_out, scripts, tex_dir = argv[0], argv[1], argv[2], argv[3], argv[4]
sys.path.insert(0, scripts)
from joints import J, BONES

bpy.ops.wm.open_mainfile(filepath=blend_in)
import os
for img in bpy.data.images:  # textures pointed at the author's disk
    img.filepath = os.path.join(tex_dir, os.path.basename(img.filepath.replace("\\", "/")))
    img.reload()
body = bpy.data.objects["Aeronaut"]

# Armature
arm_data = bpy.data.armatures.new("AeronautRig")
arm = bpy.data.objects.new("AeronautRig", arm_data)
bpy.context.scene.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
for name, h, t, parent in BONES:
    b = arm_data.edit_bones.new(name)
    b.head, b.tail = Vector(J[h]), Vector(J[t])
    if parent:
        b.parent = arm_data.edit_bones[parent]
        b.use_connect = False
bpy.ops.object.mode_set(mode="OBJECT")

# Skin: distance to each bone segment divided by that bone's thickness, soft blend of the two best.
# Heat weights failed on this blocky mesh (hands empty, backpack on the neck).
RADIUS = {"Hips": 0.17, "Spine": 0.17, "Chest": 0.2, "Neck": 0.09, "Head": 0.15, "Shoulder": 0.08, "UpperArm": 0.07,
          "LowerArm": 0.06, "Hand": 0.05, "UpperLeg": 0.09, "LowerLeg": 0.08, "Foot": 0.07}
def radius(n):
    return RADIUS[n.replace("Left", "").replace("Right", "")]
segs = {name: (Vector(J[h]), Vector(J[t])) for name, h, t, p in BONES}
def seg_dist(p, a, b):
    q, f = intersect_point_line(p, a, b)
    f = max(0.0, min(1.0, f))
    return (p - (a + (b - a) * f)).length
for name in segs:
    body.vertex_groups.new(name=name)
CHAINS = {side: [side + p for p in ("Shoulder", "UpperArm", "LowerArm", "Hand")] for side in ("Left", "Right")}
def chain_of(n):
    return next((c for c, bones in CHAINS.items() if n in bones), None)
def weigh(co, allowed):
    scored = sorted((seg_dist(co, *segs[n]) / radius(n), n) for n in allowed)[:2]
    w = [math.exp(-8.0 * s) for s, n in scored]
    return [(n, wi / sum(w)) for (s, n), wi in zip(scored, w)]
verts = body.data.vertices
weights = [weigh(v.co, segs) for v in verts]
# The forearms cross in front of the chest: cuff vertices there land on Chest and tear when the arm moves.
# A vertex whose neighbours mostly belong to one arm joins that arm.
nbrs = [[] for _ in verts]
for e in body.data.edges:
    a, b = e.vertices
    nbrs[a].append(b); nbrs[b].append(a)
for _ in range(3):
    best = [w[0][0] for w in weights]
    for i, v in enumerate(verts):
        votes = [chain_of(best[j]) for j in nbrs[i]]
        for c in CHAINS:
            if chain_of(best[i]) != c and nbrs[i] and votes.count(c) * 3 >= len(votes) * 2:
                weights[i] = weigh(v.co, CHAINS[c])
# Arm vertices take weight from their own arm only; the armpit blend lives on the torso side (and the shoulder).
for i, v in enumerate(verts):
    c = chain_of(weights[i][0][0])
    if c and not weights[i][0][0].endswith("Shoulder"):
        weights[i] = weigh(v.co, CHAINS[c])
# Soften the elbow and wrist folds: blend each arm vertex with its arm neighbours (bent-elbow verts tore at 7x).
for _ in range(2):
    new = []
    for i, w in enumerate(weights):
        c = chain_of(w[0][0])
        same = [j for j in nbrs[i] if chain_of(weights[j][0][0]) == c]
        if not c or not same:
            new.append(w); continue
        acc = {}
        for n, wi in w:
            acc[n] = acc.get(n, 0) + 0.5 * wi
        for j in same:
            for n, wi in weights[j]:
                acc[n] = acc.get(n, 0) + 0.5 * wi / len(same)
        top = sorted(acc.items(), key=lambda kv: -kv[1])[:3]
        new.append([(n, wi / sum(x for _, x in top)) for n, wi in top])
    weights = new
counts = {}
for i, w in enumerate(weights):
    for n, wi in w:
        body.vertex_groups[n].add([i], wi, "REPLACE")
    counts[w[0][0]] = counts.get(w[0][0], 0) + 1
print("DOMINANT", sorted(counts.items()))
mod = body.modifiers.new("Armature", "ARMATURE"); mod.object = arm
body.parent = arm

# T-pose: rotate each listed bone (parents first) so it points along the target direction.
targets = {
    "RightUpperArm": Vector((-1, 0, 0)), "RightLowerArm": Vector((-1, 0, 0)), "RightHand": Vector((-1, 0, 0)),
    "LeftUpperArm": Vector((1, 0, 0)), "LeftLowerArm": Vector((1, 0, 0)), "LeftHand": Vector((1, 0, 0)),
    "RightUpperLeg": Vector((0, 0, -1)), "RightLowerLeg": Vector((0, 0, -1)),
    "LeftUpperLeg": Vector((0, 0, -1)), "LeftLowerLeg": Vector((0, 0, -1)),
    "Head": Vector((0, 0, 1)), "Neck": Vector((0, 0.1, 1)).normalized(),
}
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="POSE")
for name, h, t, parent in BONES:
    if name not in targets:
        continue
    pb = arm.pose.bones[name]
    bpy.context.view_layer.update()
    cur = (pb.tail - pb.head).normalized()
    rot = cur.rotation_difference(targets[name]).to_matrix().to_4x4()
    head = pb.head.copy()
    pb.matrix = Matrix.Translation(head) @ rot @ Matrix.Translation(-head) @ pb.matrix
bpy.context.view_layer.update()
# Feet flat: keep the foot pointing forward-down as it was relative to the straightened shin
bpy.ops.object.mode_set(mode="OBJECT")

# Bake the posed mesh, then make the pose the rest pose.
bpy.context.view_layer.objects.active = body
bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="POSE")
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode="OBJECT")
m = body.modifiers.new("Armature", "ARMATURE"); m.object = arm

# Feet back on the ground after straightening the legs.
lowest = min((body.matrix_world @ v.co).z for v in body.data.vertices)
arm.location.z -= lowest
print("LIFT", -lowest, "HEIGHT", max((body.matrix_world @ v.co).z for v in body.data.vertices) - lowest)
bpy.context.view_layer.update()

bpy.ops.wm.save_as_mainfile(filepath=fbx_out.replace(".fbx", ".blend"))

# Check renders
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.color_type = "TEXTURE"
scene.render.resolution_x, scene.render.resolution_y = 900, 900
cam_data = bpy.data.cameras.new("c"); cam_data.type = "ORTHO"; cam_data.ortho_scale = 2.4
for name, loc, rot in [("front", (0, -10, 1.0), (math.radians(90), 0, 0)), ("side", (-10, 0, 1.0), (math.radians(90), 0, math.radians(-90)))]:
    cam = bpy.data.objects.new(name, cam_data); scene.collection.objects.link(cam)
    cam.location = loc; cam.rotation_euler = rot
    scene.camera = cam
    scene.render.filepath = img_out + "_" + name + ".png"
    bpy.ops.render.render(write_still=True)
for o in [o for o in scene.objects if o.type == "CAMERA"]:
    bpy.data.objects.remove(o, do_unlink=True)

bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=fbx_out, use_selection=True, object_types={"ARMATURE", "MESH"},
                         add_leaf_bones=False, bake_anim=False, path_mode="COPY", embed_textures=True,
                         apply_scale_options="FBX_SCALE_UNITS", armature_nodetype="NULL")
print("EXPORTED", fbx_out)
