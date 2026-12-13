using UnityEngine;

public class Lever : Interactable
{
    [SerializeField] Transform handle;
    [SerializeField] Renderer handleRenderer;
    [SerializeField] float throwAngle = 50f;
    [SerializeField] float throwTime = 0.35f;
    [SerializeField] ValveSignal signal;
    [SerializeField] Vector3 axis = Vector3.right;
    [SerializeField] PuzzleSignal requires;

    float t = 1f, from, to;
    float flash;
    Quaternion handleBase;
    MaterialPropertyBlock block;

    public override string Prompt => "Pull: E";
    public override bool CanInteract => !requires || requires.IsActive;
    public override string Hint => "PULL";

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (!signal) signal = GetComponent<ValveSignal>();
        if (handle) handleBase = handle.localRotation;
        from = to = -throwAngle;
        Pose(to);
    }

    public override void Interact(bool pressed, bool held)
    {
        if (!pressed || t < 1f) return;
        bool on = !(signal && signal.IsActive);
        from = to;
        to = on ? throwAngle : -throwAngle;
        t = 0f;
        Sfx.Play("impact_1", 0.6f, 0.55f, 0.03f);
    }

    void Update()
    {
        if (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / throwTime);
            float e = t < 0.6f ? 0.25f * (t / 0.6f) * (t / 0.6f) : 0.25f + 0.75f * Mathf.Sin((t - 0.6f) / 0.4f * Mathf.PI * 0.5f);
            Pose(Mathf.LerpUnclamped(from, to, e));
            if (t >= 1f)
            {
                if (signal) signal.Set(to > 0f);
                flash = 1f;
                Sfx.Play("impact_heavy", 0.7f, 0.7f, 0.03f);
                CameraFeel.Kick(-0.4f);
            }
        }

        flash = Mathf.Lerp(flash, 0f, 1f - Mathf.Exp(-6f * Time.deltaTime));
        if (handleRenderer)
        {
            handleRenderer.GetPropertyBlock(block);
            Color lit = signal && signal.IsActive ? new Color(1f, 0.7f, 0.25f) : new Color(0.3f, 0.55f, 1f);
            block.SetColor("_EmissionColor", lit * (0.4f + 2f * flash));
            handleRenderer.SetPropertyBlock(block);
        }
    }

    void Pose(float angle)
    {
        if (handle) handle.localRotation = handleBase * Quaternion.AngleAxis(angle, axis);
    }
}
