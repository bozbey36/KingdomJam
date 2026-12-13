using System;
using Unity.Cinemachine;
using UnityEngine;

// Player-side combat feel:
// - Perfect dodge: dash just before an enemy hit lands -> slow motion, dash refunded, energy, sparkle.
// - Getting hit: short freeze, camera shake, body flash (turquoise = shield took it, red = health).
// - Bond break: heavy slow motion and a strong shake.
[RequireComponent(typeof(PlayerMotor), typeof(PlayerVitals))]
public class PlayerFeedback : MonoBehaviour
{
    [SerializeField] CinemachineImpulseSource impulse;
    [SerializeField] Renderer bodyRenderer;

    [Header("Perfect dodge")]
    [Tooltip("Dash this many seconds or less before an enemy hit lands counts as perfect.")]
    [SerializeField] float perfectWindow = 0.2f;
    // Shop upgrade 'Usta refleks'.
    public float PerfectWindowScale { get; set; } = 1f;
    [SerializeField] float perfectSlowTime = 0.7f;
    [SerializeField] float perfectSlowScale = 0.25f;
    [SerializeField] float perfectEnergy = 15f;
    [SerializeField] float perfectShield = 8f;

    [Header("Getting hit")]
    [SerializeField] float hurtFreeze = 0.07f;
    [SerializeField] float hurtShake = 0.6f;
    [SerializeField] float flashTime = 0.12f;
    [SerializeField] Color shieldFlash = new Color(0.31f, 0.89f, 0.82f);
    [SerializeField] Color healthFlash = new Color(1f, 0.2f, 0.15f);
    [Tooltip("Glow strength of the hurt flash (HDR emission), so it reads on the textured body.")]
    [SerializeField] float flashGlow = 1.6f;
    [Tooltip("Camera FOV punch in degrees when hit.")]
    [SerializeField] float hurtKick = 2.5f;
    [Tooltip("Gamepad rumble strength and length when hit.")]
    [SerializeField] float hurtRumble = 0.5f;
    [SerializeField] float rumbleTime = 0.15f;

    [Header("Bond break")]
    [SerializeField] float bondBreakSlowTime = 0.8f;
    [SerializeField] float bondBreakSlowScale = 0.2f;
    [SerializeField] float bondBreakShake = 1.6f;

    // For SFX / UI later.
    public event Action PerfectDodged;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    PlayerMotor motor;
    PlayerVitals vitals;
    MaterialPropertyBlock block;
    float flashUntil = float.NegativeInfinity;
    bool flashing;
    float rumbleUntil;

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        vitals = GetComponent<PlayerVitals>();
        block = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        motor.DashStarted += OnDashStarted;
        vitals.Damaged += OnDamaged;
        vitals.BondBroken += OnBondBroken;
    }

    void OnDisable()
    {
        motor.DashStarted -= OnDashStarted;
        vitals.Damaged -= OnDamaged;
        vitals.BondBroken -= OnBondBroken;
        if (rumbleUntil > 0f) UnityEngine.InputSystem.Gamepad.current?.SetMotorSpeeds(0f, 0f);
        rumbleUntil = 0f;
    }

    void OnDashStarted()
    {
        bool perfect = false;
        foreach (var threat in Threats.All)
        {
            if (!threat.Threatens(transform.position, perfectWindow * PerfectWindowScale)) continue;
            threat.MarkDodged();
            perfect = true;
        }
        if (!perfect) return;

        HitStop.Slow(perfectSlowTime, perfectSlowScale);
        motor.RefundDash();
        vitals.AddEnergy(perfectEnergy);
        vitals.AddShield(perfectShield); // GDD: a perfect dodge gives a little shield back
        HitFX.Spawn(transform.position + Vector3.up, Vector3.up, true);
        Shake(0.3f);
        Flash(Color.white);
        CameraFeel.Kick(-4.5f); // cancels the dash widen and zooms in for the slow-mo moment
        PerfectDodged?.Invoke();
    }

    void OnDamaged(float amount, bool shieldHit)
    {
        HitStop.Do(hurtFreeze);
        Shake(hurtShake * Mathf.Clamp(amount / 20f, 0.5f, 1.5f));
        Flash(shieldHit ? shieldFlash : healthFlash);
        float weight = Mathf.Clamp(amount / 20f, 0.6f, 1.5f);
        CameraFeel.Kick(hurtKick * weight * (shieldHit ? 1f : 1.4f));
        Rumble(hurtRumble * weight * (shieldHit ? 0.7f : 1f));
    }

    void Rumble(float strength)
    {
        var pad = UnityEngine.InputSystem.Gamepad.current;
        if (pad == null || strength <= 0f) return;
        pad.SetMotorSpeeds(strength * 0.6f, strength);
        rumbleUntil = Time.unscaledTime + rumbleTime;
    }

    void OnBondBroken()
    {
        HitStop.Slow(bondBreakSlowTime, bondBreakSlowScale);
        Shake(bondBreakShake);
    }

    void Shake(float strength)
    {
        if (impulse) impulse.GenerateImpulseWithVelocity(UnityEngine.Random.insideUnitSphere.normalized * strength);
    }

    void Flash(Color color)
    {
        if (!bodyRenderer) return;
        bodyRenderer.GetPropertyBlock(block);
        block.SetColor(BaseColorId, Color.Lerp(Color.white, color, 0.5f));
        block.SetColor(EmissionId, color * flashGlow);
        bodyRenderer.SetPropertyBlock(block);
        flashing = true;
        flashUntil = Time.unscaledTime + flashTime;
    }

    void Update()
    {
        if (rumbleUntil > 0f && Time.unscaledTime >= rumbleUntil)
        {
            rumbleUntil = 0f;
            UnityEngine.InputSystem.Gamepad.current?.SetMotorSpeeds(0f, 0f);
        }
        if (!flashing || Time.unscaledTime < flashUntil) return;
        flashing = false;
        bodyRenderer.SetPropertyBlock(null);
    }
}
