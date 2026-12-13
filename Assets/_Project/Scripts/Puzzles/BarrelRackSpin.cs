// Kingdom Game Jam - barrel rack idle spin (Unity, any render pipeline).
// Put it on the root of Prop_BarrelRack_Animated (the object named "BarrelRack_Animated").
// It finds the moving children by name and turns them forever at the real gear ratios:
//   worm shaft 1 turn -> girth gear 1 tooth (bottom 36 teeth, top 32), side stack = 4 equal gears.
// Directions match Efe's drawing (seen from the room): bottom barrels counter-clockwise, top barrels clockwise,
// side gears alternating. Angles are rebuilt from the start pose every frame, so nothing drifts.
using UnityEngine;

public class BarrelRackSpin : MonoBehaviour
{
    [System.Serializable]
    public class Part
    {
        public Transform target;
        [Tooltip("Local axis of the part (after FBX import: barrels Z, shafts and side gears X).")]
        public Vector3 axis = Vector3.forward;
        [Tooltip("Turns of this part per turn of the bottom worm shaft (sign = direction).")]
        public float ratio = 1f;
        [HideInInspector] public Quaternion start;
    }

    [Tooltip("Worm shaft speed in turns per second. 0.9 -> bottom barrels 40 s/turn, top barrels 35.6 s/turn.")]
    public float shaftTurnsPerSecond = 0.9f;
    [Tooltip("Tick if everything turns the wrong way after import.")]
    public bool reverse = false;
    public bool randomStartAngle = false;
    public Part[] parts;

    double shaftDegrees;

    void Reset() { AutoSetup(); }

    [ContextMenu("Auto Setup")]
    public void AutoSetup()
    {
        var spec = new (string name, Vector3 axis, float ratio)[]
        {
            ("Barrel_B0", Vector3.forward,  1f / 36f), ("Barrel_B1", Vector3.forward,  1f / 36f), ("Barrel_B2", Vector3.forward,  1f / 36f),
            ("Barrel_T0", Vector3.forward, -1f / 32f), ("Barrel_T1", Vector3.forward, -1f / 32f), ("Barrel_T2", Vector3.forward, -1f / 32f),
            ("WormShaft_B", Vector3.right,  1f), ("DriveGear_B", Vector3.right,  1f),
            ("Idler_1",     Vector3.right, -1f), ("Idler_2",     Vector3.right,  1f),   // Idler_2 carries the crank
            ("DriveGear_T", Vector3.right, -1f), ("WormShaft_T", Vector3.right, -1f),
        };
        var list = new System.Collections.Generic.List<Part>();
        foreach (var s in spec)
        {
            var t = FindDeep(transform, s.name);
            if (t == null) { Debug.LogWarning("BarrelRackSpin: missing " + s.name, this); continue; }
            list.Add(new Part { target = t, axis = s.axis, ratio = s.ratio });
        }
        parts = list.ToArray();
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform c in root.GetComponentsInChildren<Transform>(true))
            if (c.name == name) return c;
        return null;
    }

    void Awake()
    {
        if (parts == null || parts.Length == 0) AutoSetup();
        foreach (var p in parts)
            if (p.target) p.start = p.target.localRotation;
        // any whole number of shaft turns keeps the worms and side gears meshed
        if (randomStartAngle) shaftDegrees = 360.0 * Random.Range(0, 288);
    }

    void Update()
    {
        shaftDegrees += (reverse ? -1.0 : 1.0) * shaftTurnsPerSecond * 360.0 * Time.deltaTime;
        foreach (var p in parts)
        {
            if (!p.target) continue;
            float a = (float)((shaftDegrees * p.ratio) % 360.0);
            p.target.localRotation = p.start * Quaternion.AngleAxis(a, p.axis);
        }
    }
}
