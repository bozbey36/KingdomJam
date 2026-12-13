using UnityEngine;

// Drives the player's Animator from gameplay events. Gameplay owns the timing: every clip is sped up or slowed
// down to fit the action, and states are cross-faded by name (no transition graph to keep in sync).
// Also plays the matching placeholder sounds (Sfx): footsteps by distance, swings, jumps, landings, hurt.
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] float fade = 0.08f;
    [SerializeField] float pushBackOffset = 0.28f;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int PlaySpeedId = Animator.StringToHash("PlaySpeed");

    PlayerMotor motor;
    PlayerCombat combat;
    PlayerVitals vitals;
    SpiritSkills skills;
    PlayerParry parry;
    string current;
    float lockUntil;
    float stepDistance;
    const float StepLength = 1.6f; // metres per footstep sound
    Vector3 modelBase;
    float pushLean;

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        combat = GetComponent<PlayerCombat>();
        vitals = GetComponent<PlayerVitals>();
        skills = GetComponent<SpiritSkills>();
        parry = GetComponent<PlayerParry>();
        combat.DriveWeaponPose = false; // the blade sits in the hand now
        modelBase = animator.transform.localPosition;
    }

    void OnEnable()
    {
        combat.AttackStarted += OnAttack;
        motor.Jumped += OnJump;
        motor.Landed += OnLand;
        motor.DashStarted += OnDash;
        vitals.Damaged += OnDamaged;
        vitals.Died += OnDied;
        if (skills) { skills.Cast += OnCast; skills.Punched += OnPunch; }
        if (parry) { parry.Raised += OnParry; parry.Succeeded += OnParryHit; }
    }

    void OnDisable()
    {
        combat.AttackStarted -= OnAttack;
        motor.Jumped -= OnJump;
        motor.Landed -= OnLand;
        motor.DashStarted -= OnDash;
        vitals.Damaged -= OnDamaged;
        vitals.Died -= OnDied;
        if (skills) { skills.Cast -= OnCast; skills.Punched -= OnPunch; }
        if (parry) { parry.Raised -= OnParry; parry.Succeeded -= OnParryHit; }
    }

    void Update()
    {
        Vector3 v = motor.Velocity;
        float speed = new Vector2(v.x, v.z).magnitude;
        animator.SetFloat(SpeedId, speed, 0.05f, Time.deltaTime);
        Footsteps(speed);
        pushLean = Mathf.MoveTowards(pushLean, current == "Push" ? 1f : 0f, Time.deltaTime * 6f);
        animator.transform.localPosition = modelBase + Vector3.back * (pushBackOffset * pushLean);
        if (current == "Death" && vitals.Health > 0f) lockUntil = 0f; // respawned
        if (Time.time < lockUntil || combat.IsAttacking) return;
        Play(motor.LooksGrounded ? (motor.IsPushing ? "Push" : "Move") : "Air", 1f, 0f);
    }

    void Play(string state, float speed, float lockTime)
    {
        lockUntil = Time.time + lockTime;
        animator.SetFloat(PlaySpeedId, speed);
        if (state == current && lockTime <= 0f) return;
        current = state;
        animator.CrossFadeInFixedTime(state, fade, 0, 0f);
    }

    // Louder when running; the first step comes soon after starting or landing.
    void Footsteps(float speed)
    {
        if (!motor.LooksGrounded || speed < 0.5f) { stepDistance = StepLength * 0.7f; return; }
        stepDistance += speed * Time.deltaTime;
        if (stepDistance < StepLength) return;
        stepDistance = 0f;
        Sfx.Play("step", 0.3f + 0.4f * Mathf.Clamp01(speed / 7f));
    }

    // Stretch the clip over the attack's whole length (swing + recovery) so the next press blends in cleanly.
    void OnAttack(string key, float swing, float recovery)
    {
        Sfx.Play(key == "Heavy" || key == "Slam" ? "swing_heavy" : "swing", 0.8f);
        string state = FrenzyVariant(key);
        Play(state, Mathf.Clamp(ClipLength(state) / (swing + recovery), 0.6f, 3f), swing + recovery);
    }

    void OnJump(PlayerMotor.JumpKind kind)
    {
        Sfx.Play("jump", 0.7f, kind == PlayerMotor.JumpKind.Air ? 1.25f : 1f); // air jump a bit higher
        Play(kind == PlayerMotor.JumpKind.Ground ? "Jump" : "AirJump", 1.4f, 0.3f);
    }

    void OnLand() { Sfx.Play("land", 0.8f); if (!combat.IsAttacking) Play("Land", 2.2f, 0.15f); }
    void OnDash() { Sfx.Play("dash", 0.8f); if (motor.IsGrounded) Play("Roll", 3.5f, 0.3f); }
    void OnCast(SpiritSkills.Skill s) { if (s != SpiritSkills.Skill.Barrage) Play("Cast", 1.3f, 0.35f); }

    void OnPunch(bool left)
    {
        string state = left ? "PunchL" : "PunchR";
        Play(state, Mathf.Clamp(ClipLength(state) / 0.18f, 1f, 6f), 0.2f);
    }

    static readonly string[] FrenzyMoves = { "Light1", "Light2", "Light3", "FrenzyDash", "FrenzyChop", "FrenzyHook" };
    string lastFrenzy;

    string FrenzyVariant(string key)
    {
        if (!skills || !skills.IsActive(SpiritSkills.Skill.Frenzy) || !key.StartsWith("Light")) return key;
        string pick;
        do pick = FrenzyMoves[Random.Range(0, FrenzyMoves.Length)]; while (pick == lastFrenzy || pick == current);
        lastFrenzy = pick;
        return pick;
    }
    void OnParry() { Sfx.Play("swing", 0.5f, 1.3f); Play("Parry", 2.2f, 0.4f); }
    void OnParryHit() => Play("ParryHit", 1.6f, 0.3f);

    void OnDamaged(float amount, bool shieldHit)
    {
        Sfx.Play(shieldHit ? "hurt_shield" : "hurt", 0.8f, 0.92f);
        Sfx.Play(shieldHit ? "impact" : "hit_heavy", shieldHit ? 0.45f : 0.6f, shieldHit ? 1.15f : 0.85f);
        if (combat.IsAttacking || vitals.Health <= 0f) return;
        if (shieldHit) Play("Hit", 1.8f, 0.12f);
        else Play("Hit", 1f, 0.25f);
    }
    void OnDied() => Play("Death", 1f, float.PositiveInfinity);

    float ClipLength(string state)
    {
        foreach (var c in animator.runtimeAnimatorController.animationClips)
            if (c.name.EndsWith(StateClip(state))) return c.length;
        return 1f;
    }

    // Keep in step with AnimationSetup (editor) which builds the controller.
    public static string StateClip(string state) => state switch
    {
        "Light1" => "Sword_Regular_A",
        "Light2" => "Sword_Regular_B",
        "Light3" => "Sword_Regular_C",
        "Light4" => "Sword_Regular_A",
        "Heavy" => "Sword_Attack",
        "Air1" => "Sword_Regular_A",
        "Air2" => "Sword_Regular_B",
        "Slam" => "Sword_Attack",
        "Parry" => "Sword_Block",
        "ParryHit" => "Sword_Regular_B",
        "FrenzyDash" => "Sword_Dash",
        "FrenzyChop" => "Sword_Attack",
        "FrenzyHook" => "Melee_Hook",
        "PunchL" => "Punch_Jab",
        "PunchR" => "Punch_Cross",
        _ => state,
    };
}
