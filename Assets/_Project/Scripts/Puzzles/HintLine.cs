using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class HintLine : MonoBehaviour
{
    [SerializeField] PuzzleSignal source;
    [SerializeField] Transform from;
    [SerializeField] Transform to;
    [SerializeField] float height = 0.08f;
    [SerializeField] Color offColor = new Color(0.3f, 0.6f, 0.75f, 0.25f);
    [SerializeField] Color onColor = new Color(1f, 0.82f, 0.4f, 1f);
    [SerializeField] float width = 0.12f;

    LineRenderer line;
    float lit;

    void Start()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.widthMultiplier = width;
        line.numCapVertices = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!line.sharedMaterial) line.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        Vector3 a = from.position, b = to.position;
        a.y = b.y = Mathf.Min(a.y, b.y) + height;
        int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(a, b) / 1.5f));
        line.positionCount = n;
        for (int i = 0; i < n; i++) line.SetPosition(i, Vector3.Lerp(a, b, i / (float)(n - 1)));
    }

    void Update()
    {
        lit = Mathf.MoveTowards(lit, source && source.IsActive ? 1f : 0f, Time.deltaTime * 1.5f);
        float shimmer = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
        var c = Color.Lerp(offColor, onColor, lit);
        c.a *= lit > 0.99f ? 1f : shimmer;
        line.startColor = line.endColor = c;
    }
}
