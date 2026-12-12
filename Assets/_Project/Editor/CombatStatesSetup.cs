using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CombatStatesSetup
{
    const string Controller = "Assets/_Project/Animations/Player.controller";
    const string FlameMaterial = "Assets/_Project/Art/FX/M_FX_Spark.mat";
    static readonly string[] States = { "FrenzyDash", "FrenzyChop", "FrenzyHook", "PunchL", "PunchR" };

    [MenuItem("KingdomJam/Combat/Add Barrage + Frenzy States")]
    public static void Run()
    {
        var clips = new Dictionary<string, AnimationClip>();
        foreach (var path in new[] { "Assets/_Project/ThirdParty/Quaternius/UAL1/UAL1_Standard.fbx", "Assets/_Project/ThirdParty/Quaternius/UAL2/UAL2_Standard.fbx" })
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip c && !c.name.StartsWith("__preview"))
                    clips[c.name.Substring(c.name.IndexOf('|') + 1)] = c;

        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
        var sm = ctrl.layers[0].stateMachine;
        var existing = new HashSet<string>();
        foreach (var cs in sm.states) existing.Add(cs.state.name);
        int added = 0;
        foreach (var name in States)
        {
            if (existing.Contains(name)) continue;
            var s = sm.AddState(name);
            s.motion = clips[PlayerAnimator.StateClip(name)];
            s.speedParameterActive = true;
            s.speedParameter = "PlaySpeed";
            added++;
        }
        EditorUtility.SetDirty(ctrl);

        var player = GameObject.Find("Player");
        var skills = player ? player.GetComponent<SpiritSkills>() : null;
        if (skills)
        {
            var so = new SerializedObject(skills);
            so.FindProperty("flameMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(FlameMaterial);
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("CombatStatesSetup: " + added + " states added, flame material " + (skills ? "set" : "not set (open the game scene)"));
    }
}
