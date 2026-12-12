# Isolate the walking figure (Fireman.009), join, feet on ground, 1.9 m tall, save .blend, render grid views.
import bpy, sys, math
from mathutils import Vector
argv = sys.argv[sys.argv.index("--") + 1:]
src, blend_out, img_out = argv[0], argv[1], argv[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
keep = {"Fireman.009", "Cylinder.004", "Fireman.010", "Fireman.011"}
for o in list(bpy.data.objects):
    if o.name not in keep:
        bpy.data.objects.remove(o, do_unlink=True)
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = bpy.data.objects["Fireman.009"]
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
bpy.ops.object.join()
body = bpy.context.view_layer.objects.active
body.name = "Aeronaut"
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
vs = [v.co for v in body.data.vertices]
mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
s = 1.9 / (mx.z - mn.z)
off = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
for v in body.data.vertices:
    v.co = (v.co - off) * s
print("SCALE", s, "SIZE", (mx - mn) * s)
bpy.ops.wm.save_as_mainfile(filepath=blend_out)

# Grid: lines every 0.1 m, darker every 0.5 m, in the planes the cameras look at.
scene = bpy.context.scene
def line(name, a, b, w, dark):
    d = b - a
    bpy.ops.mesh.primitive_cube_add(size=1, location=(a + b) / 2)
    c = bpy.context.active_object
    c.scale = (max(abs(d.x), w), max(abs(d.y), w), max(abs(d.z), w))
    c.color = (0.1, 0.1, 0.1, 1) if dark else (0.55, 0.55, 0.55, 1)
for i in range(-10, 11):
    x = i * 0.1
    dark = i % 5 == 0
    line("v", Vector((x, 1.5, -0.1)), Vector((x, 1.5, 2.0)), 0.004 if not dark else 0.008, dark)  # front view verticals (x)
    line("v", Vector((1.5, x, -0.1)), Vector((1.5, x, 2.0)), 0.004 if not dark else 0.008, dark)  # side view verticals (y)
for i in range(-1, 21):
    z = i * 0.1
    dark = i % 5 == 0
    line("h", Vector((-1.0, 1.5, z)), Vector((1.0, 1.5, z)), 0.004 if not dark else 0.008, dark)
    line("h", Vector((1.5, -1.0, z)), Vector((1.5, 1.0, z)), 0.004 if not dark else 0.008, dark)
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.color_type = "OBJECT"
body.color = (0.9, 0.6, 0.3, 1)
scene.render.resolution_x, scene.render.resolution_y = 1000, 1000
cam_data = bpy.data.cameras.new("c"); cam_data.type = "ORTHO"; cam_data.ortho_scale = 2.2
for name, loc, rot in [("front", (0, -10, 0.95), (math.radians(90), 0, 0)), ("side", (-10, 0, 0.95), (math.radians(90), 0, math.radians(-90)))]:
    cam = bpy.data.objects.new(name, cam_data); scene.collection.objects.link(cam)
    cam.location = loc; cam.rotation_euler = rot
    scene.camera = cam
    scene.render.filepath = img_out + "_" + name + ".png"
    bpy.ops.render.render(write_still=True)
