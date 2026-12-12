using UnityEngine;
using UnityEngine.AI;

// Drives an enemy's Animator from its brain, attack and Airborne state. Same idea as PlayerAnimator:
// gameplay owns the timing, clips are stretched to fit, states are cross-faded by name.
// Each enemy type has its own controller (built by AnimationSetup) with the same state names.
public class EnemyAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] float fade = 0.1f;
    [Tooltip("The clip in the Attack state; its length over the attack's duration sets the play speed.")]
    [SerializeField] AnimationClip attackClip;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int PlaySpeedId = Animator.StringToHash("PlaySpeed");

    NavMeshAgent agent;
    IEnemyAttack attack;
    Damageable damageable;
    Airborne airborne;
    string current;
    float lockUntil;
    bool wasBusy;

    EnemyMeleeAttack melee;
    readonly float[] cueAt = new float[3];
    readonly float[] cueSpeed = new float[3];
    int cue = 3;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        attack = GetComponent<IEnemyAttack>();
        melee = attack as EnemyMeleeAttack;
        damageable = GetComponent<Damageable>();
        airborne = GetComponent<Airborne>();
    }

    void OnEnable()
    {
        damageable.Damaged += OnDamaged;
        if (airborne) airborne.Landed += OnLanded;
        if (melee) { melee.MoveStarted += OnMove; melee.Parried += OnParried; }
    }

    void OnDisable()
    {
        damageable.Damaged -= OnDamaged;
        if (airborne) airborne.Landed -= OnLanded;
        if (melee) { melee.MoveStarted -= OnMove; melee.Parried -= OnParried; }
    }

    void OnMove(EnemyMeleeAttack.Swing m)
    {
        var clip = m.clip ? m.clip : attackClip;
        float length = clip ? clip.length : 1f;
        float rest = m.active + m.recovery;
        if (m.clip)
        {
            float back = m.windback < m.impact ? m.windback : m.impact * 0.6f;
            float snap = Mathf.Min(0.14f, m.windup * 0.35f);
            float reach = (m.windup - snap) * 0.65f;
            cueAt[0] = Time.time + reach;
            cueSpeed[0] = 0.04f;
            cueAt[1] = Time.time + m.windup - snap;
            cueSpeed[1] = Mathf.Clamp(length * (m.impact - back) / snap, 0.2f, 6f);
            cueAt[2] = Time.time + m.windup;
            cueSpeed[2] = Mathf.Clamp(length * (1f - m.impact) / rest, 0.2f, 4f);
            cue = 0;
            Play(m.state, Mathf.Clamp(length * back / reach, 0.1f, 4f), m.windup + rest, true);
        }
        else
        {
            cue = 3;
            Play(m.state, Mathf.Clamp(length / (m.windup + rest), 0.4f, 3f), m.windup + rest, true);
        }
    }

    void OnParried()
    {
        cue = 3;
        Play("HitHeavy", 0.8f, melee.Duration, true);
    }

    void Update()
    {
        if (damageable.IsDead) return; // the brain's death pop takes over
        animator.SetFloat(SpeedId, agent.velocity.magnitude, 0.1f, Time.deltaTime);

        bool busy = attack != null && attack.IsBusy;
        if (!melee && busy && !wasBusy) Play("Attack", Mathf.Clamp((attackClip ? attackClip.length : 1f) / attack.Duration, 0.4f, 3f), attack.Duration);
        if (!busy && wasBusy) lockUntil = 0f; // cancelled (stagger, heavy hit)
        wasBusy = busy;
        while (cue < 3 && Time.time >= cueAt[cue]) animator.SetFloat(PlaySpeedId, cueSpeed[cue++]);
        if (cue < 3 && !busy) cue = 3;

        if (airborne && airborne.IsAirborne) { Play("Air", 1f, 0f); return; }
        if (Time.time < lockUntil) return;
        Play("Move", 1f, 0f);
    }

    void Play(string state, float speed, float lockTime, bool restart = false)
    {
        lockUntil = Time.time + lockTime;
        animator.SetFloat(PlaySpeedId, speed);
        if (state == current && lockTime <= 0f) return;
        if (restart && state == current) { animator.Play(state, 0, 0f); return; }
        current = state;
        animator.CrossFadeInFixedTime(state, fade, 0, 0f);
    }

    void OnDamaged(HitInfo hit)
    {
        if (damageable.IsDead || (airborne && airborne.IsAirborne)) return;
        if (!hit.heavy && attack != null && attack.IsBusy) return;
        cue = 3;
        Play(hit.heavy ? "HitHeavy" : "Hit", 1.2f, hit.heavy ? 0.5f : 0.25f);
    }

    void OnLanded(bool slammed) { cue = 3; Play("GetUp", slammed ? 1.6f : 2.4f, slammed ? 0.9f : 0.6f); }
}
