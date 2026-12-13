using UnityEngine;

// Light puzzle target: charges up while a LightEmitter beam hits it, then activates (latches by default).
public class LightTarget : PuzzleSignal
{
    [SerializeField] Renderer targetRenderer;
    [SerializeField] Light glow;
    [Tooltip("Seconds of continuous light to activate.")]
    [SerializeField] float chargeTime = 0.6f;
    [SerializeField] bool latch = true;
    [SerializeField] Color idleColor = new Color(0.3f, 0.3f, 0.35f);
    [SerializeField] Color litColor = new Color(1f, 0.9f, 0.5f);
    [SerializeField] Color idleGlow = new Color(0.25f, 0.55f, 0.75f);

    float charge;
    float lastLit = float.NegativeInfinity;
    float flash;
    MaterialPropertyBlock block;

    void Awake() => block = new MaterialPropertyBlock();

    public void Lit() => lastLit = Time.time;

    void Update()
    {
        bool lit = Time.time - lastLit < 0.1f;
        if (!(latch && IsActive)) charge = Mathf.MoveTowards(charge, lit ? 1f : 0f, Time.deltaTime / chargeTime);
        bool active = charge >= 1f;
        if (active && !IsActive) flash = 1f; // burst when it locks in
        SetActive(active);

        flash = Mathf.Lerp(flash, 0f, 1f - Mathf.Exp(-6f * Time.deltaTime));
        float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f), 6f);
        if (glow) glow.intensity = charge * 2f + flash * 6f + (1f - charge) * (0.3f + 1.4f * beat);
        if (targetRenderer)
        {
            targetRenderer.GetPropertyBlock(block);
            Color c = Color.Lerp(idleColor, litColor, charge);
            block.SetColor("_BaseColor", Color.Lerp(c, Color.white, flash));
            block.SetColor("_EmissionColor", litColor * (charge + flash * 2f) + idleGlow * (1f - charge) * (0.5f + 1.5f * beat));
            targetRenderer.SetPropertyBlock(block);
        }
    }
}
