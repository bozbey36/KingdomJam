using UnityEngine;

// Pressed by the player or a pushable block standing on it. Latching plates stay down once pressed.
// Feel: the plate sinks with a little bounce and lights up.
public class PressurePlate : PuzzleSignal
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] Transform plate;
    [SerializeField] Renderer plateRenderer;
    [SerializeField] Vector3 detectSize = new Vector3(1.6f, 1f, 1.6f);
    [SerializeField] bool latch;
    [SerializeField] float sinkDepth = 0.08f;
    [SerializeField] Color idleColor = new Color(0.55f, 0.42f, 0.2f);
    [SerializeField] Color activeColor = new Color(1f, 0.75f, 0.3f);
    [Tooltip("Only a pushable block presses it; the player is too light.")]
    [SerializeField] bool heavyOnly;
    [SerializeField] string tooLightLine;
    float nextLightLine;

    Vector3 plateBase;
    float depth, depthVelocity;
    MaterialPropertyBlock block;
    readonly Collider[] overlap = new Collider[8];

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (plate) plateBase = plate.localPosition;
        Paint(false);
    }

    void Update()
    {
        bool pressed = latch && IsActive || SomethingOnTop();
        if (!pressed && plateRenderer) PlayerHUD.ShowHint(this, new Vector3(plateRenderer.bounds.center.x, plateRenderer.bounds.max.y + 0.6f, plateRenderer.bounds.center.z), heavyOnly ? "CART HERE" : "STEP ON");
        if (pressed != IsActive)
        {
            SetActive(pressed);
            Paint(pressed);
            if (pressed) depthVelocity = -1.2f; // overshoot down a bit, spring back
        }

        // Spring toward the target depth, so the plate thunks instead of sliding.
        float target = IsActive ? -sinkDepth : 0f;
        depthVelocity += (target - depth) * 400f * Time.deltaTime;
        depthVelocity *= Mathf.Exp(-22f * Time.deltaTime);
        depth += depthVelocity * Time.deltaTime;
        if (plate) plate.localPosition = plateBase + Vector3.up * depth;
    }

    bool SomethingOnTop()
    {
        Vector3 center = transform.position + Vector3.up * (detectSize.y * 0.5f);
        int n = Physics.OverlapBoxNonAlloc(center, detectSize * 0.5f, overlap, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        bool player = false;
        for (int i = 0; i < n; i++)
        {
            if (overlap[i].GetComponentInParent<Pushable>()) return true;
            if (overlap[i].GetComponentInParent<PlayerVitals>()) player = true;
        }
        if (player && heavyOnly && !IsActive && !string.IsNullOrEmpty(tooLightLine) && Time.time >= nextLightLine)
        {
            nextLightLine = Time.time + 15f;
            SpiritDialogue.Say(tooLightLine);
        }
        return player && !heavyOnly;
    }

    void Paint(bool on)
    {
        if (!plateRenderer) return;
        plateRenderer.GetPropertyBlock(block);
        block.SetColor(BaseColorId, on ? activeColor : idleColor);
        block.SetColor(EmissionId, on ? activeColor * 1.5f : Color.black);
        plateRenderer.SetPropertyBlock(block);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.up * (detectSize.y * 0.5f), detectSize);
    }
}
