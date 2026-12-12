using UnityEngine;

// Press Interact to turn the mirror 45 degrees. Its colliders reflect LightEmitter beams.
// Feel: quick eased turn with a small overshoot.
public class Mirror : Interactable
{
    [SerializeField] Transform pivot;
    [SerializeField] float step = 45f;
    [SerializeField] float turnTime = 0.25f;

    float targetYaw, fromYaw, t = 1f;

    public override string Prompt => "Turn: E";

    void Awake()
    {
        if (!pivot) pivot = transform;
        targetYaw = fromYaw = pivot.localEulerAngles.y;
    }

    public override void Interact(bool pressed, bool held)
    {
        if (!pressed) return;
        fromYaw = pivot.localEulerAngles.y;
        targetYaw += step;
        t = 0f;
    }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.deltaTime / turnTime);
        // Back-out ease: overshoots ~8% then settles.
        float s = 1.7f;
        float e = 1f + (s + 1f) * Mathf.Pow(t - 1f, 3f) + s * Mathf.Pow(t - 1f, 2f);
        Vector3 euler = pivot.localEulerAngles;
        euler.y = Mathf.LerpUnclamped(fromYaw, fromYaw + Mathf.DeltaAngle(fromYaw, targetYaw), e);
        pivot.localEulerAngles = euler;
    }
}
