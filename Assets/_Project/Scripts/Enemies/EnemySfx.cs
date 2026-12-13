using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Damageable))]
public class EnemySfx : MonoBehaviour
{
    [SerializeField] string voice = "robot";
    [SerializeField] float pitch = 1f;
    [SerializeField] float stepLength = 1.4f;
    [SerializeField] float stepVolume = 0.35f;
    [SerializeField] float hearDistance = 14f;

    Damageable damageable;
    NavMeshAgent agent;
    IEnemyAttack attack;
    EnemyMeleeAttack melee;
    float stepDistance;
    float lastHurt;
    bool wasBusy;

    void Awake()
    {
        damageable = GetComponent<Damageable>();
        agent = GetComponent<NavMeshAgent>();
        attack = GetComponent<IEnemyAttack>();
        melee = attack as EnemyMeleeAttack;
    }

    void OnEnable()
    {
        damageable.Damaged += OnDamaged;
        if (melee) { melee.MoveStarted += OnMove; melee.Struck += OnStruck; melee.ParryCue += OnCue; }
    }

    void OnDisable()
    {
        damageable.Damaged -= OnDamaged;
        if (melee) { melee.MoveStarted -= OnMove; melee.Struck -= OnStruck; melee.ParryCue -= OnCue; }
    }

    void Update()
    {
        if (damageable.IsDead) return;
        bool busy = attack != null && attack.IsBusy;
        if (!melee && busy && !wasBusy) Play(voice + "_charge", 0.5f, 1.15f);
        wasBusy = busy;

        float speed = agent ? agent.velocity.magnitude : 0f;
        if (speed < 0.3f) { stepDistance = stepLength * 0.6f; return; }
        stepDistance += speed * Time.deltaTime;
        if (stepDistance < stepLength) return;
        stepDistance = 0f;
        Play(voice + "_step", stepVolume, 1f, 0.08f);
    }

    void OnMove(EnemyMeleeAttack.Swing m) => Play(voice + "_charge", 0.45f, Mathf.Clamp(0.4f / m.windup, 0.7f, 1.4f));

    void OnCue() => Play("parry_cue", 0.9f, 1f, 0.02f);

    void OnStruck() => Play(voice + "_swing", 0.7f, 1f);

    void OnDamaged(HitInfo hit)
    {
        if (Time.time - lastHurt < 0.05f) return;
        lastHurt = Time.time;
        Play(voice + "_hurt", 0.5f, 1f, 0.1f);
    }

    void Play(string clip, float volume, float pitchScale, float jitter = 0.05f)
    {
        var cam = Camera.main;
        float d = cam ? Vector3.Distance(cam.transform.position, transform.position) : 0f;
        float fall = 1f - Mathf.Clamp01((d - 4f) / (hearDistance - 4f));
        if (fall <= 0.02f) return;
        Sfx.Play(clip, volume * fall, pitch * pitchScale, jitter);
    }
}
