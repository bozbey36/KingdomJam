using UnityEngine;

// Hold Interact to turn the wheel. Let go early and it slowly unwinds. Fully turned = active, and it locks.
// Feel: the wheel fights back (eases), clicks at each quarter, and flashes when it locks.
public class Valve : Interactable
{
    [SerializeField] Transform wheel;
    [SerializeField] Renderer wheelRenderer;
    [SerializeField] float turnTime = 1.5f;
    [SerializeField] float unwindTime = 3f;
    [SerializeField] float totalDegrees = 360f;
    [SerializeField] ValveSignal signal;

    float progress;
    bool locked;
    float lastHeld = float.NegativeInfinity;
    int lastQuarter;
    float bump;
    MaterialPropertyBlock block;
    Quaternion wheelBase;

    public override string Prompt => "Hold: E";
    public override bool CanInteract => !locked;
    public override string Hint => "TURN";
    public override bool HintDone => locked;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (wheel) wheelBase = wheel.localRotation;
        if (!signal) signal = GetComponent<ValveSignal>();
    }

    public override void Interact(bool pressed, bool held)
    {
        if (held) lastHeld = Time.time;
    }

    void Update()
    {
        if (!locked)
        {
            bool turning = Time.time - lastHeld < 0.05f;
            progress = Mathf.MoveTowards(progress, turning ? 1f : 0f, Time.deltaTime / (turning ? turnTime : unwindTime));
            int quarter = Mathf.FloorToInt(progress * 4f);
            if (quarter > lastQuarter) bump = 1f; // click
            lastQuarter = quarter;
            if (progress >= 1f)
            {
                locked = true;
                bump = 2f;
                if (signal) signal.Set(true);
            }
        }

        bump = Mathf.Lerp(bump, 0f, 1f - Mathf.Exp(-12f * Time.deltaTime));
        if (wheel)
        {
            float eased = 1f - (1f - progress) * (1f - progress);
            wheel.localRotation = wheelBase * Quaternion.Euler(0f, 0f, -eased * totalDegrees);
            wheel.localScale = Vector3.one * (1f + 0.06f * bump);
        }
        if (wheelRenderer)
        {
            wheelRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", Color.Lerp(new Color(0.55f, 0.42f, 0.2f), new Color(1f, 0.85f, 0.4f), locked ? 1f : bump * 0.5f));
            wheelRenderer.SetPropertyBlock(block);
        }
    }
}
