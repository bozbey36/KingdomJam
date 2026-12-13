using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PuzzleHinge))]
public class PuzzleHingeEditor : Editor
{
    static bool editing;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var h = (PuzzleHinge)target;
        if (!h.Pivot) return;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("1. Show Fallen\n2. Drag the pencil in the Scene view (W move, E rotate)\n3. Save Fallen Pose", MessageType.Info);
        if (GUILayout.Button(editing ? "Editing fallen pose..." : "Show Fallen"))
        {
            editing = true;
            Pose(h, h.OpenPosition, h.OpenEuler);
        }
        GUI.enabled = editing;
        if (GUILayout.Button("Save Fallen Pose"))
        {
            Undo.RecordObject(h, "Save Fallen Pose");
            h.OpenEuler = h.Pivot.localEulerAngles;
            h.OpenPosition = h.Pivot.localPosition;
            EditorUtility.SetDirty(h);
            Stop(h);
        }
        if (GUILayout.Button("Cancel")) Stop(h);
        GUI.enabled = true;
    }

    void OnSceneGUI()
    {
        var h = (PuzzleHinge)target;
        if (!editing || !h.Pivot) return;
        Tools.hidden = true;
        var p = h.Pivot;
        EditorGUI.BeginChangeCheck();
        if (Tools.current == Tool.Rotate)
        {
            var rot = Handles.RotationHandle(p.rotation, p.position);
            if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(p, "Rotate Pencil"); p.rotation = rot; }
        }
        else
        {
            var pos = Handles.PositionHandle(p.position, p.rotation);
            if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(p, "Move Pencil"); p.position = pos; }
        }
    }

    void OnDisable()
    {
        if (editing && target) Stop((PuzzleHinge)target);
    }

    static void Stop(PuzzleHinge h)
    {
        editing = false;
        Tools.hidden = false;
        Pose(h, h.ClosedPosition, h.ClosedEuler);
    }

    static void Pose(PuzzleHinge h, Vector3 position, Vector3 euler)
    {
        Undo.RecordObject(h.Pivot, "Pencil Pose");
        h.Pivot.localPosition = position;
        h.Pivot.localRotation = Quaternion.Euler(euler);
    }
}
