using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class RailBuilder
{
    const string RailPath = "Assets/_Project/Art/Props/Ahmet/Puzzle/Prop_Rail.fbx";
    const string StopPath = "Assets/_Project/Art/Props/Ahmet/Puzzle/Prop_RailStop.fbx";
    const string OutDir = "Assets/_Project/Art/Props/Ahmet/Puzzle/Generated";
    const float PieceLength = 1.5f;

    public static GameObject Build(Pushable block, Transform parent, string name, float scale, float floorY, float startExtra, float endExtra, bool stopAtEnd)
    {
        var pts = block.SampleRail();
        var poly = new List<Vector3>();
        foreach (var p in pts) poly.Add(new Vector3(p.x, floorY, p.z));
        Vector3 t0 = (poly[1] - poly[0]).normalized;
        Vector3 t1 = (poly[poly.Count - 1] - poly[poly.Count - 2]).normalized;
        poly.Insert(0, poly[0] - t0 * startExtra);
        poly.Add(poly[poly.Count - 1] + t1 * endExtra);
        var dist = new List<float> { 0f };
        for (int i = 1; i < poly.Count; i++) dist.Add(dist[i - 1] + Vector3.Distance(poly[i - 1], poly[i]));
        float total = dist[dist.Count - 1];
        float seg = PieceLength * scale;

        var old = parent.Find(name);
        if (old) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);

        float bodyStart = seg, bodyEnd = stopAtEnd ? total - seg : total;
        PlaceStop(root, poly, dist, seg * 0.5f, scale, true);
        if (stopAtEnd) PlaceStop(root, poly, dist, total - seg * 0.5f, scale, false);

        var src = LoadMesh(RailPath, out Matrix4x4 toRoot, out Material[] mats);
        int count = Mathf.Max(1, Mathf.RoundToInt((bodyEnd - bodyStart) / seg));
        float stretch = (bodyEnd - bodyStart) / (count * seg);
        var sv = new List<Vector3>();
        var sn = new List<Vector3>();
        var srcTris = new List<int>[src.subMeshCount];
        var rawV = src.vertices;
        var rawN = src.normals;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            srcTris[s] = new List<int>();
            var tris = src.GetTriangles(s);
            for (int t = 0; t < tris.Length; t += 3)
                Subdivide(toRoot.MultiplyPoint3x4(rawV[tris[t]]), toRoot.MultiplyPoint3x4(rawV[tris[t + 1]]), toRoot.MultiplyPoint3x4(rawV[tris[t + 2]]),
                    toRoot.MultiplyVector(rawN[tris[t]]), toRoot.MultiplyVector(rawN[tris[t + 1]]), toRoot.MultiplyVector(rawN[tris[t + 2]]), sv, sn, srcTris[s]);
        }
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var subs = new List<int>[src.subMeshCount];
        for (int s = 0; s < subs.Length; s++) subs[s] = new List<int>();
        for (int n = 0; n < count; n++)
        {
            float d0 = bodyStart + (n + 0.5f) * seg * stretch;
            int baseIndex = verts.Count;
            for (int v = 0; v < sv.Count; v++)
            {
                Vector3 lv = sv[v] * scale;
                Vector3 ln = sn[v];
                float d = d0 + lv.z * stretch;
                Frame(poly, dist, d, out Vector3 pos, out Vector3 tan);
                Vector3 right = Vector3.Cross(Vector3.up, tan);
                verts.Add(pos + right * lv.x + Vector3.up * lv.y);
                normals.Add((right * ln.x + Vector3.up * ln.y + tan * ln.z).normalized);
            }
            for (int s = 0; s < subs.Length; s++)
                foreach (var idx in srcTris[s]) subs[s].Add(baseIndex + idx);
        }
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        Vector3 origin = poly[0];
        for (int i = 0; i < verts.Count; i++) verts[i] -= origin;
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.subMeshCount = subs.Length;
        for (int s = 0; s < subs.Length; s++) mesh.SetTriangles(subs[s], s);
        mesh.RecalculateBounds();
        if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/_Project/Art/Props/Ahmet/Puzzle", "Generated");
        string assetPath = OutDir + "/" + parent.name + "_" + name + ".asset";
        AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(mesh, assetPath);
        var body = new GameObject("Track");
        body.transform.SetParent(root, false);
        body.transform.position = origin;
        body.AddComponent<MeshFilter>().sharedMesh = mesh;
        body.AddComponent<MeshRenderer>().sharedMaterials = mats;
        return root.gameObject;
    }

    static void PlaceStop(Transform root, List<Vector3> poly, List<float> dist, float d, float scale, bool facingBack)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StopPath);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
        Frame(poly, dist, d, out Vector3 pos, out Vector3 tan);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.LookRotation(facingBack ? -tan : tan);
        g.transform.localScale = Vector3.one * scale;
    }

    static void Subdivide(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, List<Vector3> verts, List<Vector3> normals, List<int> tris)
    {
        float ab = Mathf.Abs(a.z - b.z), bc = Mathf.Abs(b.z - c.z), ca = Mathf.Abs(c.z - a.z);
        float longest = Mathf.Max(ab, Mathf.Max(bc, ca));
        if (longest <= 0.12f)
        {
            tris.Add(verts.Count); verts.Add(a); normals.Add(na);
            tris.Add(verts.Count); verts.Add(b); normals.Add(nb);
            tris.Add(verts.Count); verts.Add(c); normals.Add(nc);
            return;
        }
        if (longest == ab)
        {
            Vector3 m = (a + b) * 0.5f, nm = (na + nb).normalized;
            Subdivide(a, m, c, na, nm, nc, verts, normals, tris);
            Subdivide(m, b, c, nm, nb, nc, verts, normals, tris);
        }
        else if (longest == bc)
        {
            Vector3 m = (b + c) * 0.5f, nm = (nb + nc).normalized;
            Subdivide(a, b, m, na, nb, nm, verts, normals, tris);
            Subdivide(a, m, c, na, nm, nc, verts, normals, tris);
        }
        else
        {
            Vector3 m = (c + a) * 0.5f, nm = (nc + na).normalized;
            Subdivide(a, b, m, na, nb, nm, verts, normals, tris);
            Subdivide(m, b, c, nm, nb, nc, verts, normals, tris);
        }
    }

    static void Frame(List<Vector3> poly, List<float> dist, float d, out Vector3 pos, out Vector3 tan)
    {
        d = Mathf.Clamp(d, 0f, dist[dist.Count - 1]);
        int i = 1;
        while (i < poly.Count - 1 && dist[i] < d) i++;
        float len = dist[i] - dist[i - 1];
        float f = len > 0f ? (d - dist[i - 1]) / len : 0f;
        pos = Vector3.Lerp(poly[i - 1], poly[i], f);
        Vector3 a = (poly[i] - poly[i - 1]).normalized;
        Vector3 b = i + 1 < poly.Count ? (poly[i + 1] - poly[i]).normalized : a;
        Vector3 p = i - 2 >= 0 ? (poly[i - 1] - poly[i - 2]).normalized : a;
        tan = (f < 0.5f ? Vector3.Lerp((p + a).normalized, a, f * 2f) : Vector3.Lerp(a, (a + b).normalized, f * 2f - 1f)).normalized;
    }

    static Mesh LoadMesh(string path, out Matrix4x4 toRoot, out Material[] mats)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (!importer.isReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
        }
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var mf = go.GetComponentInChildren<MeshFilter>();
        toRoot = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
        return mf.sharedMesh;
    }
}
