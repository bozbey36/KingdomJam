using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class RailAutoRebuild
{
    static readonly HashSet<Pushable> dirty = new HashSet<Pushable>();
    static readonly Dictionary<Pushable, string> shape = new Dictionary<Pushable, string>();

    static RailAutoRebuild()
    {
        Undo.postprocessModifications += OnModified;
        Undo.undoRedoPerformed += MarkAll;
        SceneView.duringSceneGui += OnSceneGui;
        EditorApplication.delayCall += MarkAll;
        EditorSceneManager.sceneOpened += (s, m) => MarkAll();
    }

    static UndoPropertyModification[] OnModified(UndoPropertyModification[] mods)
    {
        if (Application.isPlaying) return mods;
        foreach (var m in mods)
        {
            var t = m.currentValue != null ? m.currentValue.target as Transform : null;
            if (!t) continue;
            foreach (var p in Object.FindObjectsByType<Pushable>())
                if (p.UsesRailPoint(t)) dirty.Add(p);
        }
        return mods;
    }

    static void MarkAll()
    {
        if (Application.isPlaying) return;
        foreach (var p in Object.FindObjectsByType<Pushable>())
        {
            if (!p.HasRail) continue;
            string now = Shape(p);
            if (shape.TryGetValue(p, out string before) && before != now) dirty.Add(p);
            shape[p] = now;
        }
    }

    static void OnSceneGui(SceneView view)
    {
        if (dirty.Count == 0 || Application.isPlaying || GUIUtility.hotControl != 0) return;
        var list = new List<Pushable>(dirty);
        dirty.Clear();
        EditorApplication.delayCall += () => { foreach (var p in list) if (p) Rebuild(p); };
    }

    public static void Rebuild(Pushable p)
    {
        if (!p || !p.HasRail || !p.transform.parent) return;
        var path = p.SampleRail();
        Vector3 tangent = path.Count > 1 ? path[1] - path[0] : p.transform.forward;
        tangent.y = 0f;
        if (tangent.sqrMagnitude > 0.0001f)
        {
            tangent.Normalize();
            Vector3 face = Vector3.Dot(p.transform.forward, tangent) >= 0f ? tangent : -tangent;
            p.transform.rotation = Quaternion.LookRotation(face);
        }
        RailBuilder.Build(p, p.transform.parent, "Rails", p.RailScale, p.transform.position.y + p.RailFloorOffset, p.RailStartExtra, p.RailEndExtra, true);
        EditorSceneManager.MarkSceneDirty(p.gameObject.scene);
        shape[p] = Shape(p);
    }

    static string Shape(Pushable p)
    {
        var sb = new System.Text.StringBuilder(p.transform.position.ToString("F3"));
        var so = new SerializedObject(p);
        var end = so.FindProperty("railEnd").objectReferenceValue as Transform;
        if (end) sb.Append(end.position.ToString("F3"));
        var bends = so.FindProperty("bends");
        for (int i = 0; i < bends.arraySize; i++)
        {
            var b = bends.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if (b) sb.Append(b.position.ToString("F3"));
        }
        return sb.ToString();
    }

    [MenuItem("Tools/KingdomJam/Rebuild All Rails")]
    static void RebuildAll()
    {
        foreach (var p in Object.FindObjectsByType<Pushable>()) Rebuild(p);
    }
}

[CustomEditor(typeof(Pushable))]
public class PushableEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var p = (Pushable)target;
        if (!p.HasRail) return;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Move the cart, its bends or its rail end: the rail mesh rebuilds when you let go. Move the whole puzzle by its parent object.", MessageType.Info);
        if (GUILayout.Button("Rebuild Rail")) RailAutoRebuild.Rebuild(p);
    }
}
