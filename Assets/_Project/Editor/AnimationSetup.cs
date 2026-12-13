using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Builds the Animator controllers from the Quaternius clips and puts the mannequin into the player
// (open scene) and the enemy prefabs. Safe to run again: old mannequins are replaced.
// State names must match PlayerAnimator / EnemyAnimator.
public static class AnimationSetup
{
    const string Root = "Assets/_Project/";
    const string Ual1 = Root + "ThirdParty/Quaternius/UAL1/UAL1_Standard.fbx";
    const string Ual2 = Root + "ThirdParty/Quaternius/UAL2/UAL2_Standard.fbx";
    const string MannequinName = "Mannequin";
    // Player body: Robida aeronaut rigged in Blender (ArtSource/RobidaAeronaut). Enemies stay on the Quaternius mannequin.
    const string PlayerModel = Root + "ThirdParty/RobidaAeronaut/Aeronaut_Rigged.fbx";
    const string PlayerMaterial = Root + "ThirdParty/RobidaAeronaut/M_Aeronaut.mat";

    static Dictionary<string, AnimationClip> clips;

    [MenuItem("KingdomJam/Animation/Build Controllers + Rig Mannequins")]
    public static void Run()
    {
        LoadClips();
        var player = BuildController("Player", new[] { "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop" }, new[] { 0f, 1.2f, 6f, 9f },
            new Dictionary<string, string>
            {
                { "Jump", "Jump_Start" }, { "Air", "Jump_Loop" }, { "AirJump", "NinjaJump_Start" }, { "Land", "Jump_Land" },
                { "Roll", "Roll" }, { "Hit", "Hit_Chest" }, { "Death", "Death01" }, { "Cast", "Spell_Simple_Shoot" },
                { "Light1", null }, { "Light2", null }, { "Light3", null }, { "Light4", null },
                { "Heavy", null }, { "Air1", null }, { "Air2", null }, { "Slam", null }, { "Push", "Push_Loop" },
            });
        var enemyStates = new Dictionary<string, string>
        {
            { "Hit", "Hit_Chest" }, { "HitHeavy", "Hit_Knockback" }, { "Air", "Jump_Loop" }, { "GetUp", "LayToIdle" },
        };
        var melee = BuildController("Enemy_Melee", new[] { "Zombie_Idle_Loop", "Zombie_Walk_Fwd_Loop", "Jog_Fwd_Loop" }, new[] { 0f, 1f, 3.5f },
            new Dictionary<string, string>(enemyStates) { { "Attack", "Zombie_Scratch" } });
        var ranged = BuildController("Enemy_Ranged", new[] { "Spell_Simple_Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop" }, new[] { 0f, 1f, 3f },
            new Dictionary<string, string>(enemyStates) { { "Attack", "Spell_Simple_Shoot" } });

        RigPlayer(player);
        RigEnemy("Enemy_Melee", melee, clips["Zombie_Scratch"], 1f);
        RigEnemy("Enemy_Ranged", ranged, clips["Spell_Simple_Shoot"], 0.9f);
        AssetDatabase.SaveAssets();
        Debug.Log("AnimationSetup: controllers built, mannequins rigged.");
    }

    // Ground speed (m/s) each locomotion clip shows at 1x, measured from the planted foot. The blend tree plays
    // each clip at threshold / natural speed so the feet do not slide at the game's (fast) move speeds.
    static readonly Dictionary<string, float> NaturalSpeed = new Dictionary<string, float>
    {
        { "Walk_Loop", 0.8f }, { "Zombie_Walk_Fwd_Loop", 0.75f }, { "Jog_Fwd_Loop", 3.5f }, { "Sprint_Loop", 4.7f },
    };

    static void LoadClips()
    {
        clips = new Dictionary<string, AnimationClip>();
        foreach (var path in new[] { Ual1, Ual2 })
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip c && !c.name.StartsWith("__preview"))
                    clips[c.name.Substring(c.name.IndexOf('|') + 1)] = c;
    }

    static AnimatorController BuildController(string name, string[] moveClips, float[] thresholds, Dictionary<string, string> states)
    {
        string path = Root + "Animations/" + name + ".controller";
        // Rebuild in place: deleting the asset would change its GUID and break scenes that use it.
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (!ctrl) ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        else
        {
            while (ctrl.parameters.Length > 0) ctrl.RemoveParameter(0);
            while (ctrl.layers.Length > 0) ctrl.RemoveLayer(0);
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub != ctrl && sub) Object.DestroyImmediate(sub, true);
            ctrl.AddLayer("Base Layer");
        }
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "PlaySpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

        var move = ctrl.CreateBlendTreeInController("Move", out BlendTree tree);
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        for (int i = 0; i < moveClips.Length; i++) tree.AddChild(clips[moveClips[i]], thresholds[i]);
        var children = tree.children;
        for (int i = 0; i < children.Length; i++)
            if (NaturalSpeed.TryGetValue(moveClips[i], out float natural)) children[i].timeScale = thresholds[i] / natural;
        tree.children = children;
        Speedable(move);

        var sm = ctrl.layers[0].stateMachine;
        sm.defaultState = move;
        foreach (var kv in states)
        {
            var s = sm.AddState(kv.Key);
            s.motion = clips[kv.Value ?? PlayerAnimator.StateClip(kv.Key)];
            Speedable(s);
        }
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    static void Speedable(AnimatorState s)
    {
        s.speedParameterActive = true;
        s.speedParameter = "PlaySpeed";
    }

    static Animator AddMannequin(string model, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, RuntimeAnimatorController ctrl)
    {
        var old = parent.Find(MannequinName);
        if (old) Object.DestroyImmediate(old.gameObject);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model), parent);
        go.name = MannequinName;
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = localScale;
        var anim = go.GetComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterial = mat; r.updateWhenOffscreen = true; }
        return anim;
    }

    static void RigPlayer(RuntimeAnimatorController ctrl)
    {
        var player = GameObject.Find("Player");
        if (!player) { Debug.LogWarning("AnimationSetup: no Player in the open scene."); return; }
        var capsule = player.GetComponent<MeshRenderer>();
        var weapon = player.GetComponentInChildren<TrailRenderer>(true).transform.parent; // WeaponPivot
        weapon.SetParent(player.transform, false); // out of the old mannequin before it is deleted

        var anim = AddMannequin(PlayerModel, player.transform, new Vector3(0f, -1f, 0f), Vector3.one, AssetDatabase.LoadAssetAtPath<Material>(PlayerMaterial), ctrl);
        capsule.enabled = false;

        // The fresh model is in its T-pose: grip a little past the wrist, blade pointing forward, then follow the hand.
        var hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        var lower = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
        weapon.SetPositionAndRotation(hand.position + (hand.position - lower.position).normalized * 0.07f,
            Quaternion.LookRotation(player.transform.forward, player.transform.up));
        weapon.localScale = Vector3.one;
        weapon.SetParent(hand, true);

        var driver = player.GetComponent<PlayerAnimator>();
        if (!driver) driver = player.AddComponent<PlayerAnimator>(); // no ?? : Unity's fake null
        Set(driver, "animator", anim);
        Set(player.GetComponent<PlayerFeedback>(), "bodyRenderer", anim.GetComponentInChildren<SkinnedMeshRenderer>());
        EditorSceneManager.MarkSceneDirty(player.scene);
    }

    static void RigEnemy(string prefab, RuntimeAnimatorController ctrl, AnimationClip attackClip, float size)
    {
        string path = Root + "Prefabs/" + prefab + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var body = root.transform.Find("Body");
        var bodyRenderer = body.GetComponent<MeshRenderer>();
        foreach (var r in body.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;

        // Under Body so the brain's hop and the attack lean still move it; undo Body's squash.
        Vector3 s = body.localScale;
        var anim = AddMannequin(Ual1, body, new Vector3(0f, -body.localPosition.y / s.y, 0f), new Vector3(size / s.x, size / s.y, size / s.z), bodyRenderer.sharedMaterial, ctrl);
        var skin = anim.GetComponentInChildren<SkinnedMeshRenderer>();

        Set(root.GetComponent<HitReaction>(), "renderers", skin);
        MonoBehaviour attack = root.GetComponent<EnemyMeleeAttack>();
        if (!attack) attack = root.GetComponent<EnemyRangedAttack>();
        Set(attack, "renderers", skin);
        var driver = root.GetComponent<EnemyAnimator>();
        if (!driver) driver = root.AddComponent<EnemyAnimator>();
        Set(driver, "animator", anim);
        Set(driver, "attackClip", attackClip);

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // Field is an object reference, or an array of them (then it becomes a one-item array).
    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p.isArray) { p.arraySize = 1; p.GetArrayElementAtIndex(0).objectReferenceValue = value; }
        else p.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
