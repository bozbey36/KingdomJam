using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// Light combo + heavy attack. Each attack has windup (anticipation), active (hits land) and recovery.
// Feel: input buffer, soft lock-on aim, lunge, hitstop, camera shake, sparks, dash-cancel.
// Without the spirit: 2-hit combo, no heavy, 30% damage.
[RequireComponent(typeof(PlayerMotor), typeof(PlayerVitals))]
public class PlayerCombat : MonoBehaviour
{
    [Serializable]
    public class Attack
    {
        public string name = "Light";
        [Header("Timing (s)")]
        public float windup = 0.08f;
        public float active = 0.08f;
        public float recovery = 0.22f;
        [Header("Hit")]
        public float damage = 10f;
        public float reach = 1.6f;
        public float radius = 1.1f;
        public float knockback = 3f;
        [Header("Feel")]
        public float hitStop = 0.05f;
        public float shake = 0.25f;
        public float lunge = 1.2f;
        [Header("Placeholder weapon swing (pitch, yaw)")]
        public Vector2 swingFrom = new Vector2(10f, 100f);
        public Vector2 swingTo = new Vector2(10f, -80f);
    }

    [SerializeField] Attack[] lightCombo;
    [SerializeField] Attack heavy;
    [Header("Air combo (used while AirCombo.InAir)")]
    [SerializeField] Attack[] airLight =
    {
        new Attack { name = "Air 1", windup = 0.06f, active = 0.08f, recovery = 0.16f, damage = 9f, reach = 1.6f, radius = 1.3f, knockback = 0.3f,
                     hitStop = 0.045f, shake = 0.25f, lunge = 0.3f, swingFrom = new Vector2(-20f, 90f), swingTo = new Vector2(30f, -80f) },
        new Attack { name = "Air 2", windup = 0.06f, active = 0.08f, recovery = 0.16f, damage = 10f, reach = 1.6f, radius = 1.3f, knockback = 0.3f,
                     hitStop = 0.05f, shake = 0.3f, lunge = 0.3f, swingFrom = new Vector2(30f, -90f), swingTo = new Vector2(-10f, 80f) },
    };
    [SerializeField] Attack airSlam = new Attack
    {
        name = "Air Slam", windup = 0.14f, active = 0.12f, recovery = 0.3f, damage = 20f, reach = 1.6f, radius = 1.6f, knockback = 2f,
        hitStop = 0.09f, shake = 1.2f, lunge = 0.4f, swingFrom = new Vector2(-70f, 0f), swingTo = new Vector2(80f, 0f),
    };
    [SerializeField] Transform weaponPivot;
    [SerializeField] TrailRenderer weaponTrail;
    [SerializeField] CinemachineImpulseSource impulse;

    [Header("Rules")]
    [SerializeField] float spiritlessDamage = 0.3f;
    [SerializeField] int spiritlessComboLength = 2;
    [Tooltip("A press this long before an attack can start still triggers it.")]
    [SerializeField] float inputBuffer = 0.35f;
    [Tooltip("The combo continues if the next press comes within this time after an attack ends.")]
    [SerializeField] float comboResetTime = 0.5f;
    [Tooltip("Share of the recovery that must play before the next attack can start.")]
    [SerializeField, Range(0f, 1f)] float recoveryLock = 0.65f;
    [Header("Parry counter")]
    [SerializeField] float counterDamage = 2.5f;
    [SerializeField] float counterWindupSpeed = 3f;

    [Header("Soft lock-on")]
    [SerializeField] float softLockRange = 5f;
    [SerializeField] float softLockAngle = 70f;
    [SerializeField] LayerMask hitMask = ~0;
    [SerializeField] Vector2 restPose = new Vector2(40f, 30f);

    enum Phase { None, Windup, Active, Recovery }

    public bool IsAttacking => phase != Phase.None;
    // Skills may cut into the recovery of an attack, not its windup or swing.
    public bool CanBeInterrupted => phase == Phase.None || phase == Phase.Recovery;
    public void Cancel() { if (phase != Phase.None) EndAttack(); }
    public void CancelFor(float seconds)
    {
        Cancel();
        lightPressedTime = heavyPressedTime = float.NegativeInfinity;
        blockedUntil = Time.time + seconds;
    }
    // Frenzy skill: every attack phase runs this many times faster.
    public float AttackSpeed { get; set; } = 1f;
    [SerializeField] float baseAttackSpeed = 0.85f;
    float SwingSpeed => AttackSpeed * baseAttackSpeed;
    // Shop upgrades.
    public float DamageMultiplier { get; set; } = 1f;
    public float SpiritlessDamageBonus { get; set; }
    // Fraction of damage dealt that comes back as health.
    public float Lifesteal { get; set; }
    // Animation: which attack started ("Light1".."LightN", "Heavy", "Air1", "Air2", "Slam"),
    // seconds until the swing ends (windup + active) and the recovery after it, both at the current attack speed.
    public event Action<string, float, float> AttackStarted;
    // Off when an animated character holds the blade in its hand (PlayerAnimator).
    public bool DriveWeaponPose { get; set; } = true;

    PlayerMotor motor;
    PlayerVitals vitals;
    LockOn lockOn;
    SpiritSkills skills;
    AirCombo airCombo;
    int airSwing;
    [SerializeField] Color frenzyColor = new Color(1f, 0.45f, 0.15f, 1f);
    float frenzyGlow;
    Color trailStart, trailEnd;
    InputAction lightAction, heavyAction;
    Attack current;
    Phase phase;
    float phaseTime;
    int nextComboIndex;
    float lastAttackEndTime = float.NegativeInfinity;
    float lightPressedTime = float.NegativeInfinity;
    float heavyPressedTime = float.NegativeInfinity;
    float lungeSpeed;
    bool riposte;
    float blockedUntil;
    Transform attackTarget;
    Vector3 attackFacing;
    [SerializeField] float attackTurnSharpness = 25f;
    [Tooltip("Without lock-on, an enemy this close is auto-faced from any angle.")]
    [SerializeField] float autoFaceRange = 2.5f;
    Vector2 windupStartPose;
    Vector2 currentPose;
    readonly Collider[] overlap = new Collider[16];
    readonly HashSet<Damageable> hitThisSwing = new HashSet<Damageable>();

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        vitals = GetComponent<PlayerVitals>();
        lockOn = GetComponent<LockOn>();
        skills = GetComponent<SpiritSkills>();
        airCombo = GetComponent<AirCombo>();
        lightAction = InputSystem.actions.FindAction("Player/Attack", true);
        heavyAction = InputSystem.actions.FindAction("Player/HeavyAttack", true);
        currentPose = restPose;
        if (weaponTrail)
        {
            weaponTrail.emitting = false;
            trailStart = weaponTrail.startColor;
            trailEnd = weaponTrail.endColor;
        }
    }

    void Update()
    {
        if (lightAction.WasPressedThisFrame()) lightPressedTime = Time.time;
        if (heavyAction.WasPressedThisFrame()) heavyPressedTime = Time.time;

        if (phase != Phase.None && motor.IsDashing) EndAttack(); // dash-cancel
        bool skillCasting = skills && skills.IsCasting;
        if (Time.time >= blockedUntil && (phase == Phase.None || (phase == Phase.Recovery && phaseTime >= current.recovery * recoveryLock)) && !motor.IsDashing && !skillCasting) TryStartBufferedAttack();
        if (phase != Phase.None) Tick();
        UpdateWeaponPose();
    }

    void TryStartBufferedAttack()
    {
        bool lightQueued = Time.time - lightPressedTime <= inputBuffer;
        bool heavyQueued = motor.HasSpirit && Time.time - heavyPressedTime <= inputBuffer;
        if (!lightQueued && !heavyQueued) return;

        if (airCombo && airCombo.InAir)
        {
            lightPressedTime = heavyPressedTime = float.NegativeInfinity;
            bool slam = heavyQueued || airCombo.NextIsSlam;
            int swing = airSwing % airLight.Length;
            Attack air = slam ? airSlam : airLight[airSwing++ % airLight.Length];
            StartAttack(air, slam ? "Slam" : "Air" + (swing + 1));
            airCombo.OnAirAttack(air.windup + air.active);
            return;
        }

        if (heavyQueued)
        {
            heavyPressedTime = float.NegativeInfinity;
            nextComboIndex = 0;
            StartAttack(heavy, "Heavy");
            return;
        }

        lightPressedTime = float.NegativeInfinity;
        int comboLength = motor.HasSpirit ? lightCombo.Length : Mathf.Min(spiritlessComboLength, lightCombo.Length);
        bool continuing = phase == Phase.Recovery || Time.time - lastAttackEndTime <= comboResetTime;
        int index = continuing ? nextComboIndex % comboLength : 0;
        nextComboIndex = (index + 1) % comboLength;
        StartAttack(lightCombo[index], "Light" + (index + 1));
    }

    void StartAttack(Attack attack, string key)
    {
        AttackStarted?.Invoke(key, (attack.windup + attack.active) / SwingSpeed, attack.recovery / SwingSpeed);
        current = attack;
        phase = Phase.Windup;
        riposte = !key.StartsWith("Air") && key != "Slam" && PlayerParry.ConsumeCounter();
        phaseTime = 0f;
        hitThisSwing.Clear();
        windupStartPose = currentPose;
        motor.MovementLocked = true;
        vitals.MarkInCombat();

        // Aim: nearest enemy roughly where the player is pushing (or facing), else the push direction.
        Vector3 aim = motor.MoveInput.sqrMagnitude > 0.01f ? motor.MoveInput.normalized : transform.forward;
        Transform target = lockOn && lockOn.Target ? lockOn.Target.transform : FindSoftLockTarget(aim);
        attackTarget = target;
        attackFacing = target ? Flat(target.position - transform.position) : aim;

        // Lunge toward the target but stop at hitting distance.
        float lunge = attack.lunge;
        if (target) lunge = Mathf.Clamp(Flat(target.position - transform.position).magnitude - attack.reach * transform.localScale.y * 0.7f, 0f, attack.lunge * transform.localScale.y);
        lungeSpeed = lunge / Mathf.Max(0.01f, attack.windup + attack.active);
    }

    void Tick()
    {
        phaseTime += Time.deltaTime * SwingSpeed * (riposte && phase == Phase.Windup ? counterWindupSpeed : 1f);
        if (phase != Phase.Recovery) TurnToAttack();
        switch (phase)
        {
            case Phase.Windup:
                motor.Nudge(transform.forward * (lungeSpeed * SwingSpeed * Time.deltaTime));
                if (phaseTime < current.windup) break;
                phase = Phase.Active;
                phaseTime = 0f;
                if (weaponTrail) weaponTrail.emitting = true;
                CheckHits();
                if (current == airSlam && airCombo) airCombo.Slam(null); // the player drops even on a miss
                break;
            case Phase.Active:
                motor.Nudge(transform.forward * (lungeSpeed * SwingSpeed * Time.deltaTime));
                CheckHits();
                if (phaseTime < current.active) break;
                phase = Phase.Recovery;
                phaseTime = 0f;
                if (weaponTrail) weaponTrail.emitting = false;
                break;
            case Phase.Recovery:
                if (phaseTime >= current.recovery) EndAttack();
                break;
        }
    }

    void TurnToAttack()
    {
        if (attackTarget && phase == Phase.Windup) attackFacing = Flat(attackTarget.position - transform.position);
        if (attackFacing.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(attackFacing), 1f - Mathf.Exp(-attackTurnSharpness * Time.deltaTime));
    }

    void EndAttack()
    {
        riposte = false;
        phase = Phase.None;
        lastAttackEndTime = Time.time;
        motor.MovementLocked = false;
        if (weaponTrail) weaponTrail.emitting = false;
    }

    void CheckHits()
    {
        float s = transform.localScale.y;
        Vector3 dir0 = attackFacing.sqrMagnitude > 0.001f ? attackFacing.normalized : transform.forward;
        Vector3 center = transform.position + dir0 * (current.reach * s * 0.6f);
        int n = Physics.OverlapSphereNonAlloc(center, current.radius * s, overlap, hitMask, QueryTriggerInteraction.Ignore);
        bool isHeavy = current == heavy || current == airSlam || riposte;
        bool any = false;
        float damageScale = (riposte ? counterDamage : 1f) * (motor.HasSpirit ? 1f : spiritlessDamage * (1f + SpiritlessDamageBonus)) * DamageMultiplier;
        float dealt = 0f;

        for (int i = 0; i < n; i++)
        {
            var target = overlap[i].GetComponentInParent<Damageable>();
            if (target == null || target.IsDead || !hitThisSwing.Add(target)) continue;

            Vector3 point = overlap[i].ClosestPoint(center);
            Vector3 dir = Flat(target.transform.position - transform.position).normalized;
            target.TakeHit(new HitInfo
            {
                damage = current.damage * damageScale,
                point = point,
                direction = dir,
                knockback = (riposte ? Mathf.Max(current.knockback, 8f) : current.knockback) * (motor.HasSpirit ? 1f : 0.5f),
                heavy = isHeavy,
            });
            HitFX.Spawn(point, dir, isHeavy);
            any = true;
            dealt += current.damage * damageScale;

            // Juggle: hits keep an airborne enemy up; the slam spikes it down.
            var air = target.GetComponent<Airborne>();
            if (air && air.IsAirborne && airCombo)
            {
                if (current == airSlam) airCombo.Slam(air);
                else airCombo.OnAirHit(air);
            }
        }

        if (!any) return;
        bool big = isHeavy || current.shake > 0.4f;
        Sfx.Play(big ? "impact_heavy" : "impact", 1f, riposte ? 1.12f : 1f + 0.06f * (nextComboIndex == 0 ? 0 : nextComboIndex - 1), 0.04f);
        Sfx.Play(big ? "hit_heavy" : "hit", 0.35f);
        // Frenzy: shorter freezes, or the fast swings would stutter.
        if (riposte) HitStop.Do(0.16f);
        else HitStop.Do(AttackSpeed > 1f ? current.hitStop * 0.5f : current.hitStop);
        CameraFeel.Kick(riposte ? -2.4f : isHeavy ? -1.8f : current.shake > 0.4f ? -1.2f : -0.5f); // zoom punch, finisher/heavy bigger
        if (impulse) impulse.GenerateImpulseWithVelocity(new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), -1f, 0f) * current.shake);
        if (Lifesteal > 0f) vitals.Heal(dealt * Lifesteal);
        vitals.MarkInCombat();
    }

    Transform FindSoftLockTarget(Vector3 aim)
    {
        int n = Physics.OverlapSphereNonAlloc(transform.position, softLockRange * transform.localScale.y, overlap, hitMask, QueryTriggerInteraction.Ignore);
        Transform best = null;
        float bestScore = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var d = overlap[i].GetComponentInParent<Damageable>();
            if (d == null || d.IsDead) continue;
            Vector3 to = Flat(d.transform.position - transform.position);
            float angle = Vector3.Angle(aim, to);
            if (angle > softLockAngle && to.magnitude > autoFaceRange * transform.localScale.y) continue;
            float score = to.magnitude + angle * 0.05f; // prefer close, then centered
            if (score < bestScore) { bestScore = score; best = d.transform; }
        }
        return best;
    }

    void UpdateWeaponPose()
    {
        if (!weaponPivot) return;
        UpdateTrailColor();
        switch (phase)
        {
            case Phase.None:
                currentPose = Vector2.Lerp(currentPose, restPose, 1f - Mathf.Exp(-12f * Time.deltaTime));
                break;
            case Phase.Windup:
                currentPose = Vector2.Lerp(windupStartPose, current.swingFrom, EaseOut(phaseTime / current.windup));
                break;
            case Phase.Active:
                currentPose = Vector2.Lerp(current.swingFrom, current.swingTo, EaseOut(phaseTime / current.active));
                break;
            case Phase.Recovery:
                currentPose = Vector2.Lerp(current.swingTo, restPose, Mathf.SmoothStep(0f, 1f, phaseTime / current.recovery));
                break;
        }
        if (DriveWeaponPose) weaponPivot.localRotation = Quaternion.Euler(currentPose.x, currentPose.y, 0f);
    }

    // Frenzy: the trail burns orange so the speed-up reads at a glance.
    void UpdateTrailColor()
    {
        if (!weaponTrail) return;
        float target = AttackSpeed > 1f || PlayerParry.CounterReady || riposte ? 1f : 0f;
        frenzyGlow = Mathf.Lerp(frenzyGlow, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
        weaponTrail.startColor = Color.Lerp(trailStart, frenzyColor, frenzyGlow);
        weaponTrail.endColor = Color.Lerp(trailEnd, new Color(frenzyColor.r, frenzyColor.g, frenzyColor.b, 0f), frenzyGlow);
    }

    static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    void OnDrawGizmosSelected()
    {
        if (lightCombo == null || lightCombo.Length == 0) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + transform.forward * (lightCombo[0].reach * 0.6f), lightCombo[0].radius);
    }
}
