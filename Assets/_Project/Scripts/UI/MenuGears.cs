using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MenuGears : MonoBehaviour
{
    const float Module = 0.2f;

    class Gear
    {
        public Transform t;
        public int teeth;
        public float ratio, phase;
        public Vector3 center;
        public Transform plane;
    }

    readonly List<Gear> gears = new List<Gear>();
    Transform rig;
    Material material;

    public RawImage Build(Transform canvas, Color background)
    {
        rig = new GameObject("MenuGearRig").transform;
        rig.position = new Vector3(0f, -1000f, 0f);
        material = Resources.Load<Material>("Menu/M_MenuGear");

        var rt = new RenderTexture(480, 270, 24) { filterMode = FilterMode.Point, antiAliasing = 1 };
        var cam = new GameObject("GearCamera").AddComponent<Camera>();
        cam.transform.SetParent(rig, false);
        cam.transform.localPosition = new Vector3(0f, 0f, -20f);
        cam.fieldOfView = 30f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.targetTexture = rt;

        var light = new GameObject("GearLight").AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.88f, 0.68f);
        light.intensity = 1f;
        light.transform.SetParent(rig, false);
        light.transform.localRotation = Quaternion.Euler(28f, 32f, 0f);

        var a = Add(18, Plane(new Vector3(-8.2f, 3.6f, 4f), new Vector3(10f, 25f, 0f)));
        Mesh(a, 12, 230f);
        Mesh(a, 10, 15f);
        var b = Add(22, Plane(new Vector3(8.4f, -3.6f, 3f), new Vector3(-8f, -25f, 0f)));
        Mesh(b, 10, 75f);
        Mesh(b, 8, 200f);
        Add(14, Plane(new Vector3(-7.8f, -4.4f, 5f), new Vector3(0f, 30f, 0f)));
        Add(9, Plane(new Vector3(9f, 4.6f, 5f), new Vector3(15f, -20f, 0f)));

        var img = new GameObject("Gears", typeof(RectTransform)).AddComponent<RawImage>();
        img.transform.SetParent(canvas, false);
        img.texture = rt;
        img.raycastTarget = false;
        img.color = new Color(0.6f, 0.6f, 0.6f);
        UiKit.Stretch(img.rectTransform);
        return img;
    }

    Transform Plane(Vector3 position, Vector3 tilt)
    {
        var plane = new GameObject("GearPlane").transform;
        plane.SetParent(rig, false);
        plane.localPosition = position;
        plane.localRotation = Quaternion.Euler(tilt);
        return plane;
    }

    Gear Add(int teeth, Transform plane, Vector3 center = default, float ratio = 1f, float phase = 0f)
    {
        var go = new GameObject("Gear" + teeth, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(plane, false);
        go.transform.localPosition = center;
        go.GetComponent<MeshFilter>().sharedMesh = BuildMesh(teeth, teeth * Module * 0.5f, Module, 0.5f);
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        var g = new Gear { t = go.transform, teeth = teeth, ratio = ratio, phase = phase, center = center, plane = plane };
        gears.Add(g);
        return g;
    }

    Gear Mesh(Gear parent, int teeth, float direction)
    {
        float distance = (parent.teeth + teeth) * Module * 0.5f;
        float rad = direction * Mathf.Deg2Rad;
        var center = parent.center + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * distance;
        float k = (float)parent.teeth / teeth;
        float phase = direction + 180f - 180f / teeth + (direction - parent.phase) * k;
        return Add(teeth, parent.plane, center, -parent.ratio * k, phase);
    }

    public void Spin(float angle)
    {
        foreach (var g in gears) g.t.localRotation = Quaternion.Euler(0f, 0f, g.phase + angle * g.ratio);
    }

    void OnDestroy()
    {
        if (rig) Destroy(rig.gameObject);
    }

    static Mesh BuildMesh(int teeth, float radius, float module, float thickness)
    {
        float tip = radius + module, root = radius - module * 1.25f, hole = radius * 0.35f;
        float period = Mathf.PI * 2f / teeth;
        var outline = new List<Vector2>();
        float[] at = { -0.35f, -0.15f, 0.15f, 0.35f, 0.5f };
        float[] r = { root, tip, tip, root, root };
        for (int i = 0; i < teeth; i++)
            for (int j = 0; j < at.Length; j++)
            {
                float a = (i + at[j]) * period;
                outline.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r[j]);
            }

        var verts = new List<Vector3>();
        float f = -thickness * 0.5f, b = thickness * 0.5f;
        void Tri(Vector3 p, Vector3 q, Vector3 s) { verts.Add(p); verts.Add(q); verts.Add(s); }

        int n = outline.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 o0 = outline[i], o1 = outline[(i + 1) % n];
            Vector2 h0 = o0.normalized * hole, h1 = o1.normalized * hole;
            Tri(new Vector3(o0.x, o0.y, f), new Vector3(h0.x, h0.y, f), new Vector3(o1.x, o1.y, f));
            Tri(new Vector3(o1.x, o1.y, f), new Vector3(h0.x, h0.y, f), new Vector3(h1.x, h1.y, f));
            Tri(new Vector3(o0.x, o0.y, b), new Vector3(o1.x, o1.y, b), new Vector3(h0.x, h0.y, b));
            Tri(new Vector3(o1.x, o1.y, b), new Vector3(h1.x, h1.y, b), new Vector3(h0.x, h0.y, b));
            Tri(new Vector3(o0.x, o0.y, f), new Vector3(o1.x, o1.y, f), new Vector3(o0.x, o0.y, b));
            Tri(new Vector3(o1.x, o1.y, f), new Vector3(o1.x, o1.y, b), new Vector3(o0.x, o0.y, b));
            Tri(new Vector3(h0.x, h0.y, f), new Vector3(h0.x, h0.y, b), new Vector3(h1.x, h1.y, f));
            Tri(new Vector3(h1.x, h1.y, f), new Vector3(h0.x, h0.y, b), new Vector3(h1.x, h1.y, b));
        }

        var mesh = new Mesh();
        mesh.SetVertices(verts);
        var tris = new int[verts.Count];
        for (int i = 0; i < tris.Length; i++) tris[i] = i;
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
