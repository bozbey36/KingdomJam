using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Builds Scenes/Blockout_Workshop.unity: a block-only sample level for the GDD layout
// (giant alchemist workshop, ant-sized player). Rebuilding throws away manual edits in that scene.
//
// Copies Graybox_Movement (player, camera, HUD, systems), removes its test blocks, then builds:
// - Room corner (floor, north and west walls). Player is ~2 m; the room is ~280 m across.
// - Central arena on the floor (rug), with three spools as cover. Start, checkpoint and shop at its south edge.
// - Sanctuary 1, book tower: on the first shelf board (12 m) of a giant bookshelf, north. Route: fallen books, double jumps.
// - Sanctuary 2, jar lab: on a giant table (18 m), east. Route: crates, then a wall-jump chimney beside a table leg.
// - Sanctuary 3, clock: on top of the clock body (15 m), west. Route: gear platforms, double jumps and one dash gap.
// - Each sanctuary has a shortcut ramp back to the arena, closed by a red gate for now.
// Routes need spiritless moves (double jump, wall jump, long dash): the bonded player can only fight in the arena.
// The existing sanctuaries and their puzzles are moved onto the new platforms as they are.
public static class WorkshopBlockout
{
    const string Source = "Assets/_Project/Scenes/Graybox_Movement.unity";
    const string Target = "Assets/_Project/Scenes/Blockout_Workshop.unity";
    const string MatFolder = "Assets/_Project/Art/Materials/Blockout";

    static Material floor, wall, wood, bookA, bookB, bookC, metal, glass, rug, crate, shortcut, gate;
    static Font font;

    [MenuItem("KingdomJam/Blockout/Build Workshop Level")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.DeleteAsset(Target);
        AssetDatabase.CopyAsset(Source, Target);
        var scene = EditorSceneManager.OpenScene(Target);
        MakeMaterials();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var level = GameObject.Find("Level").transform;
        var keep = new[] { "Step_3_5m_DoubleJump", "WallJump_Left", "WallJump_Right", "WallJump_TopLedge" };
        for (int i = level.childCount - 1; i >= 0; i--)
        {
            var c = level.GetChild(i);
            if (System.Array.IndexOf(keep, c.name) < 0) Object.DestroyImmediate(c.gameObject);
        }

        BuildRoom(Group(level, "Room"));
        BuildArena(Group(level, "Arena"));
        BuildBookshelf(Group(level, "S1_BookTower"));
        BuildTable(Group(level, "S2_JarLab"));
        BuildClock(Group(level, "S3_Clock"));

        // Sanctuary kits: sanctuary + its puzzle + the blocks it stood on, moved as one.
        MoveKit(new Vector3(-23f, 12f, 112f), Find(level, "S1_BookTower"), "Sanctuary_FarGround", "Puzzle_FarGround_PushBlock");
        MoveKit(new Vector3(74f, 18f, -4f), Find(level, "S2_JarLab"), "Sanctuary_StepTop", "Puzzle_StepTop_Valve", "Step_3_5m_DoubleJump");
        MoveKit(new Vector3(-84f, 15f, -5f), Find(level, "S3_Clock"), "Sanctuary_WallLedge", "Puzzle_WallLedge_Light", "WallJump_Left", "WallJump_Right", "WallJump_TopLedge");
        MoveKit(new Vector3(-81f, 15f, -4f), Find(level, "S3_Clock"), "Puzzle_TimedDoor");

        PlaceActors();
        BuildLabels(Group(level, "Labels"));

        var sun = GameObject.Find("Directional Light");
        if (sun) sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f); // from the south-east: walls shadow outward

        BakeNavMesh();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Workshop blockout built: " + Target);
    }

    // --- Areas ---

    static void BuildRoom(Transform p)
    {
        Box("Floor", p, new Vector3(-125f, -1f, -155f), new Vector3(155f, 0f, 118f), floor);
        Box("Wall_North", p, new Vector3(-125f, 0f, 115f), new Vector3(155f, 50f, 118f), wall);
        Box("Wall_West", p, new Vector3(-125f, 0f, -155f), new Vector3(-122f, 50f, 118f), wall);
    }

    static void BuildArena(Transform p)
    {
        Box("Rug", p, new Vector3(-25f, 0f, -25f), new Vector3(25f, 0.05f, 25f), rug);
        Cylinder("Spool_1", p, new Vector3(12f, 1.5f, 8f), 4f, 3f, wood);
        Cylinder("Spool_2", p, new Vector3(-13f, 1.5f, -4f), 4f, 3f, wood);
        Cylinder("Spool_3", p, new Vector3(4f, 1.5f, -12f), 4f, 3f, wood);
    }

    static void BuildBookshelf(Transform p)
    {
        Box("Upright_L", p, new Vector3(-33f, 0f, 84f), new Vector3(-31f, 40f, 111f), wood);
        Box("Upright_R", p, new Vector3(31f, 0f, 84f), new Vector3(33f, 40f, 111f), wood);
        Box("Back", p, new Vector3(-33f, 0f, 110f), new Vector3(33f, 40f, 111f), wood);
        Box("Board_1", p, new Vector3(-31f, 10.5f, 84f), new Vector3(31f, 12f, 110f), wood);
        Box("Board_2", p, new Vector3(-31f, 26f, 84f), new Vector3(31f, 27.5f, 110f), wood);
        for (int i = 0; i < 6; i++) // standing books on the shelf, decoration
            Box("ShelfBook_" + i, p, new Vector3(-29f + i * 1.8f, 12f, 99f), new Vector3(-27.6f + i * 1.8f, 12f + 8f + (i % 3), 109f), BookMat(i));

        // Fallen books: each top +2.6 m (double jump), 3-4 m gaps.
        var route = Group(p, "Route_FallenBooks");
        StepBook(route, 0, new Vector3(0f, 0f, 45f), 1.4f);
        StepBook(route, 1, new Vector3(6f, 0f, 53f), 4.0f);
        StepBook(route, 2, new Vector3(0f, 0f, 61f), 6.6f);
        StepBook(route, 3, new Vector3(-6f, 0f, 69f), 9.2f);
        StepBook(route, 4, new Vector3(6f, 0f, 78f), 10f);

        // Shortcut: a ruler from the shelf down to the arena.
        var sc = Group(p, "Shortcut_Ruler");
        Slope("Ruler", sc, new Vector3(28f, 0f, 42f), new Vector3(28f, 12f, 86f), 4f, 0.4f, shortcut);
        Box("Gate_Closed", sc, new Vector3(24f, 12f, 83f), new Vector3(31f, 15f, 85f), gate);
    }

    static void StepBook(Transform p, int i, Vector3 baseCenter, float top)
    {
        Box("Book_" + i, p, baseCenter + new Vector3(-4f, 0f, -2.5f), baseCenter + new Vector3(4f, top, 2.5f), BookMat(i));
    }

    static void BuildTable(Transform p)
    {
        Box("Top", p, new Vector3(70f, 16.5f, -20f), new Vector3(110f, 18f, 20f), wood);
        Box("Leg_SW", p, new Vector3(70f, 0f, -20f), new Vector3(73f, 16.5f, -17f), wood);
        Box("Leg_SE", p, new Vector3(107f, 0f, -20f), new Vector3(110f, 16.5f, -17f), wood);
        Box("Leg_NW", p, new Vector3(70f, 0f, 17f), new Vector3(73f, 16.5f, 20f), wood);
        Box("Leg_NE", p, new Vector3(107f, 0f, 17f), new Vector3(110f, 16.5f, 20f), wood);
        Cylinder("Jar_1", p, new Vector3(78f, 22.5f, 12f), 5f, 9f, glass);
        Cylinder("Jar_2", p, new Vector3(101f, 22.5f, -12f), 5f, 9f, glass);
        Cylinder("Jar_3", p, new Vector3(103f, 22.5f, 11f), 5f, 9f, glass);
        Cylinder("Jar_4", p, new Vector3(80f, 21f, -12f), 4f, 6f, glass);

        // Crates up to 6.6 m, then a 3 m wall-jump chimney between a plank and the table leg up to the top (18 m).
        var route = Group(p, "Route_Crates_Chimney");
        Box("Crate_1", route, new Vector3(50f, 0f, -34f), new Vector3(56f, 1.4f, -28f), crate);
        Box("Crate_2", route, new Vector3(59f, 0f, -30f), new Vector3(64f, 4f, -25f), crate);
        Box("Chimney_Step", route, new Vector3(67f, 0f, -27f), new Vector3(70f, 6.6f, -17f), crate);
        Box("Chimney_Plank", route, new Vector3(66f, 0f, -21f), new Vector3(67f, 19f, -15f), wood);

        var sc = Group(p, "Shortcut_BookSlide");
        Slope("BookSlide", sc, new Vector3(34f, 0f, 12f), new Vector3(70f, 18f, 12f), 4f, 0.4f, shortcut);
        Box("Gate_Closed", sc, new Vector3(70f, 18f, 9f), new Vector3(71f, 21f, 15f), gate);
    }

    static void BuildClock(Transform p)
    {
        Box("Body", p, new Vector3(-112f, 0f, -32f), new Vector3(-80f, 15f, 16f), metal);
        var face = Cylinder("Face", p, new Vector3(-116f, 40f, -8f), 44f, 2f, wood);
        face.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        var hand1 = Box("Hand_Hour", p, new Vector3(-115f, 40f, -8.75f), new Vector3(-114.4f, 52f, -7.25f), metal);
        var hand2 = Box("Hand_Minute", p, new Vector3(-115f, 39.4f, -8f), new Vector3(-114.4f, 40.6f, 10f), metal);
        hand2.transform.RotateAround(new Vector3(-115f, 40f, -8f), Vector3.right, -35f);
        Object.DestroyImmediate(hand1.GetComponent<Collider>());
        Object.DestroyImmediate(hand2.GetComponent<Collider>());

        // Gears: +2.5 m each (double jump), one 8 m flat gap (jump + dash).
        var route = Group(p, "Route_Gears");
        Gear(route, 1, new Vector3(-34f, 2.5f, -6f));
        Gear(route, 2, new Vector3(-41f, 5f, 0f));
        Gear(route, 3, new Vector3(-48f, 7.5f, 6f));
        Gear(route, 4, new Vector3(-62f, 7.5f, 6f)); // dash gap
        Gear(route, 5, new Vector3(-69f, 10f, 0f));
        Gear(route, 6, new Vector3(-76f, 12.5f, -6f));

        var sc = Group(p, "Shortcut_Pipe");
        Slope("Pipe", sc, new Vector3(-30f, 0f, 12f), new Vector3(-80f, 15f, 12f), 3f, 0.4f, shortcut);
        Box("Gate_Closed", sc, new Vector3(-81f, 15f, 10f), new Vector3(-80f, 18f, 14f), gate);
    }

    static void Gear(Transform p, int i, Vector3 top)
    {
        Cylinder("Gear_" + i, p, top - new Vector3(0f, 0.5f, 0f), 6f, 1f, metal);
        // Pillar under it, so it reads as standing on something.
        Cylinder("GearAxle_" + i, p, new Vector3(top.x, (top.y - 1f) * 0.5f, top.z), 0.8f, top.y - 1f, metal);
    }

    static void PlaceActors()
    {
        Set("Player", new Vector3(0f, 1.05f, -32f));
        Set("Spirit", new Vector3(1.3f, 1.25f, -32f));
        Set("PlayerCam", new Vector3(0f, 3.07f, -37.3f));
        Set("Main Camera", new Vector3(0f, 3.07f, -37.3f));
        Set("CameraLookPoint", new Vector3(0f, 1.65f, -32f));
        Set("Checkpoint_1", new Vector3(-5f, 0f, -34f));
        Set("Shop_1", new Vector3(4f, 0f, -34f));
        Set("Checkpoint_2", new Vector3(-30f, 0f, -14f));
        Set("Shop_2", new Vector3(-30f, 0f, -21f));

        var dummies = GameObject.Find("TrainingDummies").transform;
        var dummyPos = new[] { new Vector3(12f, 1f, -40f), new Vector3(15f, 1f, -43f), new Vector3(18f, 1f, -39f) };
        for (int i = 0; i < dummies.childCount && i < dummyPos.Length; i++) dummies.GetChild(i).position = dummyPos[i];

        // Enemies in the arena: the existing three plus two more melee.
        var enemies = GameObject.Find("Enemies").transform;
        var enemyPos = new[] { new Vector3(8f, 0f, 12f), new Vector3(-10f, 0f, 8f), new Vector3(0f, 0f, 20f) };
        for (int i = 0; i < enemies.childCount && i < enemyPos.Length; i++) enemies.GetChild(i).position = enemyPos[i];
        var melee = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemy_Melee.prefab");
        foreach (var pos in new[] { new Vector3(16f, 0f, -2f), new Vector3(-16f, 0f, -10f) })
        {
            var e = (GameObject)PrefabUtility.InstantiatePrefab(melee, enemies);
            e.transform.position = pos;
        }
    }

    static void BuildLabels(Transform p)
    {
        Label(p, "ARENA", new Vector3(0f, 9f, 0f), 0f, 0.5f);
        Label(p, "Start · checkpoint · shop", new Vector3(0f, 6f, -34f), 0f, 0.2f);
        Label(p, "Sanctuary 1: Book tower\n(shelf, 12 m)", new Vector3(0f, 20f, 84f), 0f, 0.4f);
        Label(p, "Route: fallen books\ndouble jump", new Vector3(-10f, 6f, 50f), 0f, 0.2f);
        Label(p, "Sanctuary 2: Jar lab\n(desk, 18 m)", new Vector3(70f, 27f, 0f), 90f, 0.4f);
        Label(p, "Route: crates + wall-jump chimney", new Vector3(58f, 10f, -28f), 0f, 0.2f);
        Label(p, "Sanctuary 3: Clock\n(clock body, 15 m)", new Vector3(-80f, 24f, -8f), -90f, 0.4f);
        Label(p, "Route: gears\ndouble jump + dash gap", new Vector3(-55f, 14f, 6f), -90f, 0.2f);
        Label(p, "Shortcut (closed)", new Vector3(28f, 4f, 42f), 0f, 0.2f);
        Label(p, "Shortcut (closed)", new Vector3(36f, 4f, 12f), 90f, 0.2f);
        Label(p, "Shortcut (closed)", new Vector3(-32f, 4f, 12f), -90f, 0.2f);
    }

    // --- Helpers ---

    static void MoveKit(Vector3 delta, Transform parent, params string[] names)
    {
        foreach (var n in names)
        {
            var go = GameObject.Find(n);
            if (!go) { Debug.LogWarning("Blockout: missing " + n); continue; }
            go.transform.position += delta;
            go.transform.SetParent(parent, true);
        }
    }

    static void Set(string name, Vector3 pos)
    {
        var go = GameObject.Find(name);
        if (go) go.transform.position = pos;
        else Debug.LogWarning("Blockout: missing " + name);
    }

    static Transform Group(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static Transform Find(Transform level, string name) => level.Find(name);

    static GameObject Box(string name, Transform parent, Vector3 min, Vector3 max, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = (min + max) * 0.5f;
        go.transform.localScale = max - min;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.isStatic = true;
        return go;
    }

    // Vertical cylinder; the default capsule collider is swapped for the real shape.
    static GameObject Cylinder(string name, Transform parent, Vector3 center, float diameter, float height, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.AddComponent<MeshCollider>().convex = true;
        go.isStatic = true;
        return go;
    }

    // A plank whose top runs from `from` to `to`.
    static GameObject Slope(string name, Transform parent, Vector3 from, Vector3 to, float width, float thickness, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        Vector3 along = to - from;
        go.transform.rotation = Quaternion.LookRotation(along.normalized, Vector3.up);
        go.transform.localScale = new Vector3(width, thickness, along.magnitude);
        go.transform.position = (from + to) * 0.5f - go.transform.up * (thickness * 0.5f);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.isStatic = true;
        return go;
    }

    static void Label(Transform parent, string text, Vector3 pos, float yaw, float size)
    {
        var go = new GameObject("Label_" + text.Split('\n')[0]);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    static Material BookMat(int i) => (i % 3) switch { 0 => bookA, 1 => bookB, _ => bookC };

    static void MakeMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets/_Project/Art/Materials", "Blockout");
        floor = Mat("M_BO_Floor", new Color(0.55f, 0.52f, 0.48f));
        wall = Mat("M_BO_Wall", new Color(0.42f, 0.4f, 0.38f));
        wood = Mat("M_BO_Wood", new Color(0.55f, 0.36f, 0.2f));
        bookA = Mat("M_BO_BookRed", new Color(0.6f, 0.2f, 0.18f));
        bookB = Mat("M_BO_BookBlue", new Color(0.2f, 0.3f, 0.55f));
        bookC = Mat("M_BO_BookGreen", new Color(0.25f, 0.45f, 0.25f));
        metal = Mat("M_BO_Brass", new Color(0.7f, 0.55f, 0.25f));
        glass = Mat("M_BO_Glass", new Color(0.55f, 0.8f, 0.8f));
        rug = Mat("M_BO_Rug", new Color(0.45f, 0.12f, 0.12f));
        crate = Mat("M_BO_Crate", new Color(0.75f, 0.6f, 0.38f));
        shortcut = Mat("M_BO_Shortcut", new Color(0.85f, 0.8f, 0.3f));
        gate = Mat("M_BO_GateClosed", new Color(0.9f, 0.15f, 0.15f));
    }

    static Material Mat(string name, Color c)
    {
        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void BakeNavMesh()
    {
        // Through the package's editor baker, so the NavMesh is saved as an asset next to the scene.
        var surface = GameObject.Find("NavMesh")?.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
        var manager = System.Type.GetType("Unity.AI.Navigation.Editor.NavMeshAssetManager, Unity.AI.Navigation.Editor");
        if (!surface || manager == null) { Debug.LogWarning("Blockout: NavMesh not baked"); return; }
        var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.FlattenHierarchy;
        var instance = manager.GetProperty("instance", flags).GetValue(null);
        manager.GetMethod("StartBakingSurfaces").Invoke(instance, new object[] { new Object[] { surface } });
    }
}
