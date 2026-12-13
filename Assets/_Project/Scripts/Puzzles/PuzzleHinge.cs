using UnityEngine;

public class PuzzleHinge : MonoBehaviour
{
    [SerializeField] PuzzleSignal[] inputs;
    [SerializeField] bool requireAll = true;
    [SerializeField] Transform pivot;
    [SerializeField] Vector3 openEuler;
    [SerializeField] Vector3 openPosition;
    [SerializeField] Vector3 closedEuler;
    [SerializeField] Vector3 closedPosition;
    [SerializeField] float fallTime = 1.3f;
    [SerializeField] float startDelay = 0.6f;
    [SerializeField] float idleSway;
    [SerializeField] Collider[] disableWhenOpen;
    [TextArea] [SerializeField] string openLine;

    Quaternion closed, open;

    public Transform Pivot => pivot;
    public Vector3 OpenEuler { get => openEuler; set => openEuler = value; }
    public Vector3 OpenPosition { get => openPosition; set => openPosition = value; }
    public Vector3 ClosedEuler => closedEuler;
    public Vector3 ClosedPosition => closedPosition;
    float t, bounce = 1f, openAt = float.PositiveInfinity;
    bool falling, landed;

    void Awake()
    {
        closed = Quaternion.Euler(closedEuler);
        pivot.localPosition = closedPosition;
        pivot.localRotation = closed;
        open = Quaternion.Euler(openEuler);
        foreach (var box in pivot.GetComponentsInChildren<BoxCollider>(true))
            if (box.name == "TipRamp") Taper(box);
    }

    static void Taper(BoxCollider box)
    {
        var c = box.center;
        var s = box.size * 0.5f;
        float tip = s.z * 0.08f;
        var mesh = new Mesh
        {
            vertices = new[]
            {
                c + new Vector3(-s.x, -s.y, -s.z), c + new Vector3(s.x, -s.y, -s.z),
                c + new Vector3(-s.x, -s.y, s.z), c + new Vector3(s.x, -s.y, s.z),
                c + new Vector3(-s.x, s.y, -tip), c + new Vector3(s.x, s.y, -tip),
                c + new Vector3(-s.x, s.y, tip), c + new Vector3(s.x, s.y, tip)
            },
            triangles = new[]
            {
                0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5,
                0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3,
                0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6
            }
        };
        var mc = box.gameObject.AddComponent<MeshCollider>();
        mc.sharedMesh = mesh;
        mc.convex = true;
        box.enabled = false;
    }

    void Update()
    {
        if (!falling && PuzzleSignal.Evaluate(inputs, requireAll))
        {
            falling = true;
            openAt = Time.time + startDelay;
            Sfx.Play("elite_charge", 0.5f, 0.6f, 0.02f);
        }
        if (!falling)
        {
            if (idleSway > 0f) pivot.localRotation = closed * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.3f) * Mathf.Sin(Time.time * 0.37f) * idleSway);
            return;
        }

        if (!landed)
        {
            float wobble = Time.time < openAt ? Mathf.Sin(Time.time * 40f) * 0.6f : 0f;
            if (Time.time >= openAt) t = Mathf.Min(1f, t + Time.deltaTime / fallTime);
            pivot.localRotation = Quaternion.SlerpUnclamped(closed, open, t * t * t) * Quaternion.Euler(0f, 0f, wobble);
            pivot.localPosition = Vector3.LerpUnclamped(closedPosition, openPosition, t * t * t);
            if (t < 1f) return;
            landed = true;
            bounce = 0f;
            foreach (var c in disableWhenOpen) if (c) c.enabled = false;
            Sfx.Play("impact_heavy", 1f, 0.55f, 0.02f);
            Sfx.Play("land", 1f, 0.5f, 0.02f);
            CameraFeel.Kick(2.5f);
            if (!string.IsNullOrEmpty(openLine)) SpiritDialogue.Say(openLine);
        }

        if (bounce >= 1f) return;
        bounce = Mathf.Min(1f, bounce + Time.deltaTime / 0.7f);
        float back = Mathf.Abs(Mathf.Sin(bounce * Mathf.PI * 2f)) * (1f - bounce) * 0.06f;
        pivot.localRotation = Quaternion.SlerpUnclamped(open, closed, back);
        pivot.localPosition = Vector3.LerpUnclamped(openPosition, closedPosition, back);
    }
}
