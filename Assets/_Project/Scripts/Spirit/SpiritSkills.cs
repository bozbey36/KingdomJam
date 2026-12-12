using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// The spirit's special skills. Each costs energy and has a cooldown; only usable while bonded.
// Cooldowns pause while the spirit is away and continue where they were when it returns.
// Three slots (Q / LB, R / RB, F / LT) hold any of the skills; level-up cards will fill them later.
// - Push: short charge-up, then a shockwave that throws every enemy around the player outward.
// - Pull: the spirit darts to the locked (or aimed-at) enemy and yanks it to the player.
// - Lift: enemies in a cone in front are thrown into the air and the player leaps up with them (AirCombo).
// - Barrage: flaming fists, a rapid stream of punches in front for a few seconds, ending in a heavy blow;
//   automatic (no clicking), can walk slowly; dash, parry or pressing the key again cancels it. Cooldown starts when it ends.
// - Frenzy: for a few seconds attacks run at double speed.
// Each skill has one level-up upgrade (see UpgradeDescription).
// Presses are buffered and can cut into an attack's recovery, like a combo.
[RequireComponent(typeof(PlayerMotor), typeof(PlayerVitals))]
public class SpiritSkills : MonoBehaviour
{
    [SerializeField] SpiritCompanion spirit;
    [SerializeField] CinemachineImpulseSource impulse;
    [Tooltip("Material for the shockwave ring and the pull beam (additive, like the spirit trail).")]
    [SerializeField] Material fxMaterial;
    [SerializeField] Color fxColor = new Color(0.31f, 0.89f, 0.82f);
    [SerializeField] float inputBuffer = 0.3f;

    [Header("Push")]
    [SerializeField] float pushCost = 30f;
    [SerializeField] float pushCooldown = 4f;
    [SerializeField] float pushWindup = 0.12f;
    [SerializeField] float pushRecovery = 0.2f;
    [SerializeField] float pushRadius = 5f;
    [SerializeField] float pushDamage = 12f;
    [Tooltip("Knockback speed at the center; falls to 60% at the edge.")]
    [SerializeField] float pushKnockback = 16f;

    [Header("Pull")]
    [SerializeField] float pullCost = 25f;
    [SerializeField] float pullCooldown = 5f;
    [SerializeField] float pullWindup = 0.15f;
    [SerializeField] float pullRecovery = 0.15f;
    [SerializeField] float pullRange = 14f;
    [Tooltip("Without lock-on, aim cone around the camera's forward.")]
    [SerializeField] float pullAimAngle = 25f;
    [SerializeField] float pullDamage = 6f;
    [Tooltip("The enemy lands this far in front of the player.")]
    [SerializeField] float pullStopDistance = 1.6f;

    [Header("Lift")]
    [SerializeField] float liftCost = 25f;
    [SerializeField] float liftCooldown = 6f;
    [SerializeField] float liftWindup = 0.1f;
    [SerializeField] float liftRecovery = 0.15f;
    [SerializeField] float liftRange = 4f;
    [Tooltip("Full cone angle in front of the player (or toward the lock-on target).")]
    [SerializeField] float liftAngle = 60f;
    [SerializeField] float liftHeight = 4f;
    [SerializeField] float liftDamage = 8f;

    [Header("Barrage")]
    [SerializeField] float barrageCost = 35f;
    [SerializeField] float barrageCooldown = 10f;
    [SerializeField] float barrageWindup = 0.15f;
    [SerializeField] float barrageDuration = 2.2f;
    [SerializeField] float barragePunchInterval = 0.07f;
    [SerializeField] float barrageRange = 1.5f;
    [SerializeField] float barrageRadius = 1.3f;
    [SerializeField] float barrageDamage = 3f;
    [SerializeField] float barrageFinisherDamage = 20f;
    [SerializeField] float barrageFinisherKnockback = 9f;
    [SerializeField] float barrageMoveSpeed = 0.35f;
    [SerializeField] Material flameMaterial;
    [SerializeField] Color flameColor = new Color(1f, 0.45f, 0.1f);

    [Header("Frenzy")]
    [SerializeField] float frenzyCost = 30f;
    [SerializeField] float frenzyCooldown = 14f;
    [SerializeField] float frenzyWindup = 0.1f;
    [SerializeField] float frenzyRecovery = 0.1f;
    [SerializeField] float frenzyDuration = 4f;
    [SerializeField] float frenzyAttackSpeed = 2.35f;

    // None = empty slot (kept last so the serialized values of the others don't change).
    public enum Skill { Push, Pull, Lift, Barrage, Frenzy, None }
    public const int SkillCount = 5;

    [Tooltip("Skill in each slot: Q / LB, R / RB, F / LT. None = empty, filled by a level-up card.")]
    [SerializeField] Skill[] slots = { Skill.Push, Skill.Pull, Skill.None };

    public int SlotCount => slots.Length;
    public Skill SlotSkill(int slot) => slots[slot];
    public void SetSlot(int slot, Skill s) => slots[slot] = s;
    public bool Has(Skill s) => Array.IndexOf(slots, s) >= 0;
    public int EmptySlot => Array.IndexOf(slots, Skill.None);

    // Level-up cards. An upgrade stays with the skill even if it leaves its slot and comes back.
    public bool IsUpgraded(Skill s) => upgraded[(int)s];
    public void Upgrade(Skill s) => upgraded[(int)s] = true;
    // Card 'Akış': multiplies every cooldown.
    public float CooldownScale { get; set; } = 1f;

    public static string DisplayName(Skill s) => s switch
    {
        Skill.Push => "Push",
        Skill.Pull => "Pull",
        Skill.Lift => "Lift",
        Skill.Barrage => "Barrage",
        Skill.Frenzy => "Frenzy",
        _ => "—",
    };

    public static string Description(Skill s) => s switch
    {
        Skill.Push => "A shockwave knocks back everyone around you.",
        Skill.Pull => "Pulls the target to you.",
        Skill.Lift => "Launches the enemies in front of you into the air, and you leap after them.",
        Skill.Barrage => "Flaming fists unleash a storm of punches in front of you.",
        _ => "Attack very fast for a short time.",
    };

    public static string UpgradeName(Skill s) => s switch
    {
        Skill.Push => "Push: Wave",
        Skill.Pull => "Pull: Chain",
        Skill.Lift => "Lift: Storm",
        Skill.Barrage => "Barrage: Inferno",
        _ => "Frenzy: Rage",
    };

    public static string UpgradeDescription(Skill s) => s switch
    {
        Skill.Push => "Radius +30%",
        Skill.Pull => "Pulls 2 enemies at once",
        Skill.Lift => "90° cone, +0.5 s airtime",
        Skill.Barrage => "Duration +1 s, finisher x2 damage",
        _ => "Duration +1.5 s",
    };

    // UI: 0 = ready, 1 = just used.
    public float CooldownRatio(Skill s) => s == Skill.None ? 0f : cooldownLeft[(int)s] / CooldownOf(s);
    public float Cost(Skill s) => s switch
    {
        Skill.Push => pushCost,
        Skill.Pull => pullCost,
        Skill.Lift => liftCost,
        Skill.Barrage => barrageCost,
        Skill.Frenzy => frenzyCost,
        _ => 0f,
    };
    float PushRadius => pushRadius * (upgraded[(int)Skill.Push] ? 1.3f : 1f);
    float LiftAngle => upgraded[(int)Skill.Lift] ? 90f : liftAngle;
    // UI: the skill is running right now (barrage / frenzy).
    public bool IsActive(Skill s) => s == Skill.Barrage ? barraging : s == Skill.Frenzy && Time.time < frenzyUntil;
    public bool IsCasting => casting || barraging;

    float CooldownOf(Skill s) => CooldownScale * s switch
    {
        Skill.Push => pushCooldown,
        Skill.Pull => pullCooldown,
        Skill.Lift => liftCooldown,
        Skill.Barrage => barrageCooldown,
        _ => frenzyCooldown,
    };
    float WindupOf(Skill s) => s switch
    {
        Skill.Push => pushWindup,
        Skill.Pull => pullWindup,
        Skill.Lift => liftWindup,
        Skill.Barrage => barrageWindup,
        _ => frenzyWindup,
    };
    float RecoveryOf(Skill s) => s switch
    {
        Skill.Push => pushRecovery,
        Skill.Pull => pullRecovery,
        Skill.Lift => liftRecovery,
        Skill.Barrage => 0f,
        _ => frenzyRecovery,
    };
    // For SFX / UI later.
    public event Action<Skill> Cast;
    public event Action<Skill> Denied;
    public event Action<bool> Punched;

    PlayerMotor motor;
    PlayerVitals vitals;
    PlayerCombat combat;
    LockOn lockOn;
    AirCombo airCombo;
    InputAction[] slotActions;
    Camera mainCam;
    float[] pressed;
    readonly float[] cooldownLeft = new float[SkillCount];
    readonly bool[] upgraded = new bool[SkillCount];
    bool barraging;
    float barrageEnd, nextPunch;
    int punchCount;
    ParticleSystem flameL, flameR, fists;
    Light fistLight;
    PlayerParry parry;
    float frenzyUntil = float.NegativeInfinity;
    readonly System.Collections.Generic.List<Damageable> liftTargets = new System.Collections.Generic.List<Damageable>();
    bool casting;
    Skill current;
    float castTime;
    bool fired;
    Damageable pullTarget;
    LineRenderer ring, beam;
    float ringT = 1f, beamT = 1f;
    readonly Collider[] overlap = new Collider[32];

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        vitals = GetComponent<PlayerVitals>();
        combat = GetComponent<PlayerCombat>();
        lockOn = GetComponent<LockOn>();
        slotActions = new[]
        {
            InputSystem.actions.FindAction("Player/Skill1", true),
            InputSystem.actions.FindAction("Player/Skill2", true),
            InputSystem.actions.FindAction("Player/Skill3", true),
        };
        pressed = new[] { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
        airCombo = GetComponent<AirCombo>();
        mainCam = Camera.main;
        ring = MakeLine("PushRing", 48, true);
        beam = MakeLine("PullBeam", 2, false);
        parry = GetComponent<PlayerParry>();
        MakeFlames();
    }

    void OnEnable()
    {
        motor.DashStarted += CancelBarrage;
        if (parry) parry.Raised += CancelBarrage;
    }

    void OnDisable()
    {
        motor.DashStarted -= CancelBarrage;
        if (parry) parry.Raised -= CancelBarrage;
    }

    void Update()
    {
        for (int i = 0; i < slotActions.Length && i < slots.Length; i++)
            if (slotActions[i].WasPressedThisFrame()) pressed[i] = Time.time;

        if (vitals.HasSpirit)
        {
            for (int i = 0; i < cooldownLeft.Length; i++) cooldownLeft[i] = Mathf.Max(0f, cooldownLeft[i] - Time.deltaTime);
        }
        else
        {
            CancelBarrage();
            frenzyUntil = float.NegativeInfinity;
        }

        if (casting) TickCast();
        else if (barraging) TickBarrage();
        else if (!motor.IsDashing && (combat == null || combat.CanBeInterrupted))
        {
            for (int i = 0; i < slotActions.Length && i < slots.Length; i++)
            {
                if (Time.time - pressed[i] > inputBuffer) continue;
                pressed[i] = float.NegativeInfinity;
                TryCast(slots[i]);
                break;
            }
        }

        if (combat) combat.AttackSpeed = Time.time < frenzyUntil ? frenzyAttackSpeed : 1f;
        AnimateRing();
        AnimateBeam();
    }

    void TryCast(Skill s)
    {
        if (s == Skill.None) return;
        float cost = Cost(s);
        Damageable target = s == Skill.Pull ? FindPullTarget() : s == Skill.Lift ? FindLiftTargets() : null;
        bool needsTarget = s == Skill.Pull || s == Skill.Lift;
        // Pull and Lift need someone to hit; a whiff costs nothing (the spirit just says no).
        bool ok = vitals.HasSpirit && cooldownLeft[(int)s] <= 0f && vitals.Energy >= cost && (!needsTarget || target != null);
        if (!ok || !vitals.TrySpendEnergy(cost))
        {
            if (spirit && vitals.HasSpirit) spirit.Deny();
            Denied?.Invoke(s);
            return;
        }

        if (combat) combat.Cancel();
        casting = true;
        current = s;
        castTime = 0f;
        fired = false;
        motor.MovementLocked = true;
        vitals.MarkInCombat();
        if (s != Skill.Barrage) cooldownLeft[(int)s] = CooldownOf(s);

        if (s == Skill.Push)
        {
            if (spirit) spirit.Flare(4f);
            CameraFeel.Kick(-1f); // inhale before the burst
        }
        else if (s == Skill.Barrage || s == Skill.Frenzy)
        {
            if (spirit) spirit.Flare(3f);
            CameraFeel.Kick(-0.8f);
        }
        else if (s == Skill.Lift)
        {
            Vector3 to = Flat(target.transform.position - transform.position);
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            // The spirit dives under the enemy and carries it up.
            if (spirit) spirit.Perform(target.transform.position, liftWindup + 0.3f);
            CameraFeel.Kick(-0.8f);
        }
        else
        {
            pullTarget = target;
            Vector3 to = Flat(target.transform.position - transform.position);
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            if (spirit) spirit.Perform(target.transform.position + Vector3.up * 0.5f, pullWindup + 0.25f);
            beamT = 0f;
        }
        Cast?.Invoke(s);
    }

    void TickCast()
    {
        castTime += Time.deltaTime;
        float windup = WindupOf(current);
        float recovery = RecoveryOf(current);

        if (!fired && castTime >= windup)
        {
            fired = true;
            switch (current)
            {
                case Skill.Push: FirePush(); break;
                case Skill.Pull: FirePull(); break;
                case Skill.Lift: FireLift(); break;
                case Skill.Barrage: StartBarrage(); break;
                default: FireFrenzy(); break;
            }
        }
        if (castTime >= windup + recovery)
        {
            casting = false;
            motor.MovementLocked = false;
        }
    }

    void FirePush()
    {
        ringT = 0f;
        Shake(1.1f);
        CameraFeel.Kick(3.5f); // burst outward
        if (spirit) spirit.Flare(6f);

        int n = Physics.OverlapSphereNonAlloc(transform.position, PushRadius, overlap, ~0, QueryTriggerInteraction.Ignore);
        bool any = false;
        for (int i = 0; i < n; i++)
        {
            var d = overlap[i].GetComponentInParent<Damageable>();
            if (d == null || d.IsDead) continue;
            Vector3 to = Flat(d.transform.position - transform.position);
            float falloff = Mathf.Lerp(1f, 0.6f, to.magnitude / PushRadius);
            Vector3 dir = to.sqrMagnitude > 0.01f ? to.normalized : transform.forward;
            Vector3 point = overlap[i].ClosestPoint(transform.position + Vector3.up);
            d.TakeHit(new HitInfo { damage = pushDamage, point = point, direction = dir, knockback = pushKnockback * falloff, heavy = true });
            HitFX.Spawn(point, dir, true);
            any = true;
        }
        if (any)
        {
            HitStop.Do(0.07f);
            vitals.MarkInCombat();
        }
    }

    void FirePull()
    {
        if (pullTarget == null || pullTarget.IsDead) return;
        PullOne(pullTarget);
        // Chain upgrade: the nearest other enemy in range comes along too.
        if (upgraded[(int)Skill.Pull])
        {
            Damageable second = null;
            float best = pullRange * pullRange;
            int n = Physics.OverlapSphereNonAlloc(transform.position, pullRange, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var d = overlap[i].GetComponentInParent<Damageable>();
                if (d == null || d.IsDead || d == pullTarget) continue;
                float dist = Flat(d.transform.position - transform.position).sqrMagnitude;
                if (dist < best) { best = dist; second = d; }
            }
            if (second) PullOne(second);
        }
        HitStop.Do(0.05f);
        Shake(0.5f);
        CameraFeel.Kick(-1.5f);
    }

    void PullOne(Damageable target)
    {
        Vector3 to = Flat(target.transform.position - transform.position);
        float travel = Mathf.Max(0f, to.magnitude - pullStopDistance);
        Vector3 point = target.transform.position + Vector3.up * 0.5f;
        // Knockback is a decaying speed: travel = speed / drag, so this lands the enemy pullStopDistance away.
        target.TakeHit(new HitInfo { damage = pullDamage, point = point, direction = -to.normalized, knockback = travel * HitInfo.KnockbackDrag, heavy = true });
        HitFX.Spawn(point, -to.normalized, false);
    }

    void StartBarrage()
    {
        barraging = true;
        barrageEnd = Time.time + barrageDuration + (upgraded[(int)Skill.Barrage] ? 1f : 0f);
        nextPunch = Time.time;
        punchCount = 0;
        motor.SpeedScale = barrageMoveSpeed;
        flameL.Play();
        flameR.Play();
        fistLight.enabled = true;
        Sfx.Play("dash", 0.6f, 0.7f);
        Shake(0.5f);
        CameraFeel.Kick(-1f);
    }

    void TickBarrage()
    {
        for (int i = 0; i < slotActions.Length && i < slots.Length; i++)
            if (slots[i] == Skill.Barrage && slotActions[i].WasPressedThisFrame()) { pressed[i] = float.NegativeInfinity; CancelBarrage(); return; }
        fistLight.intensity = Mathf.Lerp(fistLight.intensity, 1.2f, 1f - Mathf.Exp(-12f * Time.deltaTime));
        if (Time.time >= barrageEnd) { Punch(true); EndBarrage(); return; }
        if (lockOn && lockOn.Target)
        {
            Vector3 to = Flat(lockOn.Target.transform.position - transform.position);
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-12f * Time.deltaTime));
        }
        while (barraging && Time.time >= nextPunch)
        {
            nextPunch += barragePunchInterval;
            Punch(false);
        }
    }

    void Punch(bool finisher)
    {
        bool left = punchCount++ % 2 == 0;
        float s = transform.localScale.y;
        Vector3 fwd = transform.forward;
        Vector3 side = transform.right * (left ? -0.25f : 0.25f) * s;
        Vector3 center = transform.position + Vector3.up * s + fwd * barrageRange * s;
        Vector3 fist = transform.position + side + Vector3.up * (0.9f + UnityEngine.Random.Range(-0.2f, 0.3f)) * s + fwd * 0.6f * s
                       + transform.right * UnityEngine.Random.Range(-0.3f, 0.3f) * s;
        for (int k = finisher ? 0 : 1; k < 2; k++)
        {
            Vector3 jitter = finisher ? Vector3.zero : (transform.right * UnityEngine.Random.Range(-0.35f, 0.35f) + Vector3.up * UnityEngine.Random.Range(-0.25f, 0.25f)) * s;
            fists.Emit(new ParticleSystem.EmitParams
            {
                position = fist + jitter,
                velocity = fwd * (finisher ? 9f : 7f) * s,
                startSize = (finisher ? 1.1f : 0.6f) * s,
                startLifetime = finisher ? 0.22f : 0.12f,
                rotation = UnityEngine.Random.Range(-15f, 15f),
                startColor = Color.Lerp(flameColor, Color.white, 0.35f),
            }, 1);
        }
        fistLight.intensity = finisher ? 6f : 3f;

        int n = Physics.OverlapSphereNonAlloc(center, (finisher ? barrageRadius * 1.3f : barrageRadius) * s, overlap, ~0, QueryTriggerInteraction.Ignore);
        bool any = false;
        float finisherDamage = barrageFinisherDamage * (upgraded[(int)Skill.Barrage] ? 2f : 1f);
        for (int i = 0; i < n; i++)
        {
            var d = overlap[i].GetComponentInParent<Damageable>();
            if (d == null || d.IsDead) continue;
            Vector3 to = Flat(d.transform.position - transform.position);
            Vector3 dir = to.sqrMagnitude > 0.01f ? to.normalized : fwd;
            Vector3 point = overlap[i].ClosestPoint(fist);
            d.TakeHit(finisher
                ? new HitInfo { damage = finisherDamage, point = point, direction = dir, knockback = barrageFinisherKnockback, heavy = true }
                : new HitInfo { damage = barrageDamage, point = point, direction = dir, knockback = 0.4f, heavy = false });
            if (finisher || punchCount % 2 == 0) HitFX.Spawn(point, dir, finisher);
            var air = d.GetComponent<Airborne>();
            if (air && air.IsAirborne && !finisher) air.Juggle(barragePunchInterval * 3f);
            any = true;
        }
        Punched?.Invoke(left);
        if (finisher)
        {
            Sfx.Play("impact_heavy", 1f, 0.9f);
            HitStop.Do(any ? 0.14f : 0.05f);
            Shake(1.2f);
            CameraFeel.Kick(-2f);
            if (any) vitals.MarkInCombat();
            return;
        }
        if (!any) { Sfx.Play("swing", 0.25f, 1.7f, 0.12f); return; }
        Sfx.Play("impact", 0.45f, UnityEngine.Random.Range(1.1f, 1.35f), 0.05f);
        if (punchCount % 3 == 0) Shake(0.2f);
        CameraFeel.Kick(-0.12f);
        vitals.MarkInCombat();
    }

    void CancelBarrage() => EndBarrage();

    void EndBarrage()
    {
        if (!barraging) return;
        barraging = false;
        cooldownLeft[(int)Skill.Barrage] = CooldownOf(Skill.Barrage);
        motor.SpeedScale = 1f;
        flameL.Stop();
        flameR.Stop();
        fistLight.enabled = false;
    }

    void MakeFlames()
    {
        Transform handL = transform, handR = transform;
        foreach (var a in GetComponentsInChildren<Animator>(true))
        {
            if (!a.isHuman) continue;
            handL = a.GetBoneTransform(HumanBodyBones.LeftHand) ?? transform;
            handR = a.GetBoneTransform(HumanBodyBones.RightHand) ?? transform;
            break;
        }
        var flameMat = MakeFxMaterial(MakeTexture(false));
        var fistMat = MakeFxMaterial(MakeTexture(true));
        flameL = MakeParticles("FlameL", handL, true, flameMat);
        flameR = MakeParticles("FlameR", handR, true, flameMat);
        fists = MakeParticles("BarrageFists", transform, false, fistMat);
        fistLight = flameR.gameObject.AddComponent<Light>();
        fistLight.type = LightType.Point;
        fistLight.color = flameColor;
        fistLight.range = 3f;
        fistLight.intensity = 0f;
        fistLight.shadows = LightShadows.None;
        fistLight.enabled = false;
    }

    ParticleSystem MakeParticles(string name, Transform parent, bool aura, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;
        main.startColor = new ParticleSystem.MinMaxGradient(flameColor, Color.Lerp(flameColor, new Color(1f, 0.85f, 0.3f), 0.7f));
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
        main.gravityModifier = aura ? -0.5f : 0f;
        var emission = ps.emission;
        emission.rateOverTime = aura ? 70f : 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.07f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, aura ? 0f : 1.6f));
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.35f, 0.1f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    void FireFrenzy()
    {
        frenzyUntil = Time.time + frenzyDuration + (upgraded[(int)Skill.Frenzy] ? 1.5f : 0f);
        Shake(0.6f);
        CameraFeel.Kick(-1.5f); // a sharp breath in
        HitStop.Do(0.05f);
        HitFX.Spawn(transform.position + Vector3.up, Vector3.up, true);
        if (spirit) spirit.Flare(6f);
    }

    void FireLift()
    {
        Airborne first = null;
        float firstDist = float.MaxValue;
        foreach (var d in liftTargets)
        {
            if (d == null || d.IsDead) continue;
            Vector3 point = d.transform.position + Vector3.up * 0.3f;
            // Heavy hit: interrupts its attack. No knockback, it goes straight up.
            d.TakeHit(new HitInfo { damage = liftDamage, point = point, direction = Vector3.up, knockback = 0f, heavy = true });
            HitFX.Spawn(point, Vector3.up, true);
            var a = d.GetComponent<Airborne>();
            if (a == null || !a.Launch(liftHeight, upgraded[(int)Skill.Lift] ? 0.5f : 0f)) continue; // too heavy: only staggers
            float dist = Flat(d.transform.position - transform.position).sqrMagnitude;
            if (dist < firstDist) { firstDist = dist; first = a; }
        }
        HitStop.Do(0.06f);
        Shake(0.8f);
        CameraFeel.Kick(2f);
        if (spirit) spirit.Flare(5f);
        vitals.MarkInCombat();
        if (first && airCombo) airCombo.OnLaunched(first);
    }

    // Fills liftTargets; returns the closest one (null = nothing in the cone).
    Damageable FindLiftTargets()
    {
        liftTargets.Clear();
        Vector3 aim = lockOn && lockOn.Target ? Flat(lockOn.Target.transform.position - transform.position) : transform.forward;
        if (aim.sqrMagnitude < 0.01f) aim = transform.forward;
        int n = Physics.OverlapSphereNonAlloc(transform.position, liftRange, overlap, ~0, QueryTriggerInteraction.Ignore);
        Damageable best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var d = overlap[i].GetComponentInParent<Damageable>();
            if (d == null || d.IsDead || liftTargets.Contains(d)) continue;
            Vector3 to = Flat(d.transform.position - transform.position);
            if (to.sqrMagnitude > 0.5f && Vector3.Angle(aim, to) > LiftAngle * 0.5f) continue;
            liftTargets.Add(d);
            if (to.sqrMagnitude < bestDist) { bestDist = to.sqrMagnitude; best = d; }
        }
        return best;
    }

    Damageable FindPullTarget()
    {
        if (lockOn && lockOn.Target && Flat(lockOn.Target.transform.position - transform.position).magnitude <= pullRange)
            return lockOn.Target;

        Vector3 aim = Flat(mainCam.transform.forward).normalized;
        int n = Physics.OverlapSphereNonAlloc(transform.position, pullRange, overlap, ~0, QueryTriggerInteraction.Ignore);
        Damageable best = null;
        float bestAngle = pullAimAngle;
        for (int i = 0; i < n; i++)
        {
            var d = overlap[i].GetComponentInParent<Damageable>();
            if (d == null || d.IsDead) continue;
            float angle = Vector3.Angle(aim, Flat(d.transform.position - transform.position));
            if (angle < bestAngle) { bestAngle = angle; best = d; }
        }
        return best;
    }

    // Shockwave: a ring that races out to the push radius, thinning and fading.
    void AnimateRing()
    {
        if (ringT >= 1f) { ring.enabled = false; return; }
        ringT = Mathf.Min(1f, ringT + Time.deltaTime / 0.28f);
        float ease = 1f - (1f - ringT) * (1f - ringT);
        float radius = Mathf.Lerp(0.5f, PushRadius, ease);
        Vector3 c = transform.position + Vector3.up * 0.1f;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float a = i / (float)ring.positionCount * Mathf.PI * 2f;
            ring.SetPosition(i, c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
        }
        ring.widthMultiplier = Mathf.Lerp(0.6f, 0.05f, ease);
        SetLineAlpha(ring, 1f - ringT);
        ring.enabled = true;
    }

    // Pull beam: player to the target while the spirit grabs it, then fades.
    void AnimateBeam()
    {
        if (beamT >= 1f || pullTarget == null) { beam.enabled = false; return; }
        beamT = Mathf.Min(1f, beamT + Time.deltaTime / (pullWindup + 0.3f));
        beam.SetPosition(0, transform.position + Vector3.up * 0.3f);
        beam.SetPosition(1, spirit ? spirit.transform.position : pullTarget.transform.position);
        beam.widthMultiplier = Mathf.Lerp(0.12f, 0.02f, beamT);
        SetLineAlpha(beam, 1f - beamT * beamT);
        beam.enabled = true;
    }

    Material MakeFxMaterial(Texture2D texture)
    {
        var source = flameMaterial ? flameMaterial : fxMaterial;
        var m = source ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        return m;
    }

    static Texture2D MakeTexture(bool fist)
    {
        const int n = 64;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float a = fist ? FistAlpha(u, v) : Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 2f);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    static float FistAlpha(float u, float v)
    {
        float d = RoundBox(u, v + 0.12f, 0.58f, 0.42f, 0.2f);
        for (int i = 0; i < 4; i++)
        {
            float cx = -0.42f + 0.28f * i, cy = 0.28f;
            d = Mathf.Min(d, Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - 0.16f);
        }
        float thumb = RoundBox(u + 0.08f, v + 0.34f, 0.4f, 0.11f, 0.1f);
        d = Mathf.Min(d, thumb);
        float a = Mathf.Clamp01((0.03f - d) / 0.07f);
        for (int i = 0; i < 3; i++)
            if (Mathf.Abs(u - (-0.28f + 0.28f * i)) < 0.03f && v > -0.15f) a *= 0.35f;
        if (Mathf.Abs(thumb) < 0.025f && v > -0.34f) a *= 0.4f;
        return a;
    }

    static float RoundBox(float u, float v, float w, float h, float r)
    {
        float qx = Mathf.Abs(u) - w + r, qy = Mathf.Abs(v) - h + r;
        float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
        return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    LineRenderer MakeLine(string name, int points, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = loop;
        line.positionCount = points;
        line.sharedMaterial = fxMaterial;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.enabled = false;
        return line;
    }

    void SetLineAlpha(LineRenderer line, float alpha)
    {
        Color c = fxColor;
        c.a = Mathf.Clamp01(alpha);
        line.startColor = c;
        line.endColor = c;
    }

    void Shake(float strength)
    {
        if (impulse) impulse.GenerateImpulseWithVelocity(UnityEngine.Random.insideUnitSphere.normalized * strength);
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
