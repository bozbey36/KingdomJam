using Unity.Cinemachine;
using UnityEngine;

// Opens when its inputs are active (all of them, or any). Timed door: stays open for stayOpenSeconds
// after the inputs turn off, blinking as time runs out, then closes.
// Feel: eased slide with a heavy stop (camera bump), never a linear move.
public class PuzzleDoor : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] PuzzleSignal[] inputs;
    [SerializeField] bool requireAll = true;
    [SerializeField] bool invert;
    [SerializeField] Renderer[] inputLamps;
    [SerializeField] Transform door;
    [SerializeField] Renderer doorRenderer;
    [SerializeField] Vector3 openOffset = new Vector3(0f, 4f, 0f);
    [SerializeField] float openTime = 0.8f;
    [SerializeField] float closeTime = 0.5f;
    [Tooltip("0 = closes as soon as the inputs turn off. Above 0 = timed door.")]
    [SerializeField] float stayOpenSeconds;
    [SerializeField] float warnSeconds = 2f;
    [SerializeField] CinemachineImpulseSource impulse;

    public bool IsOpen => wantOpen;

    Vector3 closedPos;
    Bounds closedBounds;
    readonly Collider[] jam = new Collider[8];
    float progress;
    bool wantOpen;
    float closeAt = float.PositiveInfinity;
    bool settled = true;
    MaterialPropertyBlock block;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (door) closedPos = door.localPosition;
        if (doorRenderer) closedBounds = doorRenderer.bounds;
        if (PuzzleSignal.Evaluate(inputs, requireAll) != invert) { wantOpen = true; progress = 1f; }
    }

    void Update()
    {
        bool inputsOn = PuzzleSignal.Evaluate(inputs, requireAll) != invert;
        if (inputsOn)
        {
            wantOpen = true;
            closeAt = float.PositiveInfinity;
        }
        else if (wantOpen)
        {
            if (stayOpenSeconds <= 0f) wantOpen = false;
            else if (float.IsPositiveInfinity(closeAt)) closeAt = Time.time + stayOpenSeconds;
            else if (Time.time >= closeAt) wantOpen = false;
        }

        if (!wantOpen && progress > 0f && Jammed()) wantOpen = true;

        float before = progress;
        float speed = 1f / Mathf.Max(0.01f, wantOpen ? openTime : closeTime);
        progress = Mathf.MoveTowards(progress, wantOpen ? 1f : 0f, speed * Time.deltaTime);
        if (progress != before) settled = false;
        else if (!settled) { settled = true; Bump(); } // reached the end: heavy stop
        if (progress != before && (before == 0f || before == 1f)) Sfx.Play("impact_2", 0.5f, wantOpen ? 0.5f : 0.6f, 0.03f);

        if (door) door.localPosition = closedPos + openOffset * Ease(progress, wantOpen);
        Blink();
        Lamps();
    }

    bool Jammed()
    {
        if (closedBounds.size == Vector3.zero) return false;
        int n = Physics.OverlapBoxNonAlloc(closedBounds.center, closedBounds.extents * 0.9f, jam, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (jam[i].GetComponentInParent<Pushable>() || jam[i].GetComponentInParent<PlayerVitals>()) return true;
        return false;
    }

    void Lamps()
    {
        if (inputLamps == null) return;
        for (int i = 0; i < inputLamps.Length && i < inputs.Length; i++)
        {
            if (!inputLamps[i]) continue;
            bool on = inputs[i] && inputs[i].IsActive;
            inputLamps[i].GetPropertyBlock(block);
            float flicker = 0.7f + 0.3f * Mathf.Sin(Time.time * 3f + i * 1.7f) + 0.25f * Mathf.PerlinNoise(Time.time * 7f, i);
            block.SetColor(EmissionId, on ? new Color(1f, 0.7f, 0.25f) * 3f : new Color(0.5f, 0.08f, 0.03f) * flicker);
            inputLamps[i].SetPropertyBlock(block);
        }
    }

    // Opening starts slow and speeds up (heavy); closing slams.
    static float Ease(float t, bool opening) => opening ? t * t * (3f - 2f * t) : t * t;

    void Bump()
    {
        Sfx.Play("impact_heavy", 0.6f, 0.6f, 0.03f);
        if (impulse) impulse.GenerateImpulseWithForce(0.4f);
    }

    void Blink()
    {
        if (!doorRenderer) return;
        float left = closeAt - Time.time;
        bool warn = wantOpen && left < warnSeconds;
        if (!warn) { doorRenderer.SetPropertyBlock(null); return; }
        // Faster blinking as the timer runs out.
        float rate = Mathf.Lerp(12f, 4f, left / warnSeconds);
        bool on = Mathf.Sin(Time.time * rate * Mathf.PI) > 0f;
        doorRenderer.GetPropertyBlock(block);
        block.SetColor(BaseColorId, on ? new Color(1f, 0.6f, 0.2f) : Color.gray);
        doorRenderer.SetPropertyBlock(block);
    }
}
