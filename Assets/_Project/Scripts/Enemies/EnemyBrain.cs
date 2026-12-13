using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Enemy AI for both archetypes, tuned by fields:
// - Melee: chase to attack range, circle the player while waiting for an attack slot, swing.
// - Ranged: keep between keepAwayDistance and attackRange, back off when the player closes in, shoot.
// Only a few melee enemies attack at once (attack slots), so groups feel fair and readable.
// Hits make it flinch and slide back; death has a heavier freeze and a pop.
[RequireComponent(typeof(Damageable), typeof(NavMeshAgent))]
public class EnemyBrain : MonoBehaviour
{
    const int MaxMeleeAttackers = 2;
    static readonly HashSet<EnemyBrain> meleeAttackers = new HashSet<EnemyBrain>();
    static readonly HashSet<EnemyBrain> engaged = new HashSet<EnemyBrain>();
    public static int Engaged => engaged.Count;
    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

    [SerializeField] float dissolveTime = 0.7f;

    [SerializeField] Transform body;
    [SerializeField] bool usesAttackSlot = true;

    [Header("Senses")]
    [SerializeField] float aggroRange = 14f;
    [SerializeField] bool heavyNotice;
    [SerializeField] Light noticeGlow;
    [SerializeField] float giveUpRange = 25f;

    [Header("Spacing")]
    [SerializeField] float attackRange = 2f;
    [Tooltip("Ranged: back away when the player is closer than this. Melee: 0.")]
    [SerializeField] float keepAwayDistance = 0f;
    [Tooltip("Distance kept while circling and waiting to attack.")]
    [SerializeField] float circleDistance = 3.2f;
    [SerializeField] float circleSpeedDegrees = 35f;

    [Header("Rhythm")]
    [SerializeField] Vector2 attackCooldown = new Vector2(1.2f, 2.2f);
    [SerializeField] float turnSharpness = 10f;

    [Header("Hit reaction")]
    [SerializeField] float lightStagger = 0.25f;
    [SerializeField] float heavyStagger = 0.6f;
    [SerializeField] float knockbackScale = 1f;

    [Header("Death")]
    [SerializeField] float deathFreeze = 0.1f;

    NavMeshAgent agent;
    Damageable damageable;
    IEnemyAttack attack;
    Airborne airborne;
    Transform player;
    bool aggro;
    Vector3 knockback;
    float staggerUntil;
    float nextAttackTime;
    float circleSign = 1f;
    Vector3 bodyBasePos;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        damageable = GetComponent<Damageable>();
        attack = GetComponent<IEnemyAttack>();
        airborne = GetComponent<Airborne>();
        agent.updateRotation = false;
        if (body) bodyBasePos = body.localPosition;
        circleSign = Random.value < 0.5f ? -1f : 1f;
    }

    void OnEnable()
    {
        damageable.Damaged += OnDamaged;
        damageable.Died += OnDied;
    }

    void OnDisable()
    {
        damageable.Damaged -= OnDamaged;
        damageable.Died -= OnDied;
        meleeAttackers.Remove(this);
        engaged.Remove(this);
    }

    void Update()
    {
        if (damageable.IsDead) return;
        if (IntroCinematic.Cutscene)
        {
            if (agent.isOnNavMesh) agent.ResetPath();
            return;
        }
        if (player == null)
        {
            var go = GameObject.FindWithTag("Player");
            if (go == null) return;
            player = go.transform;
        }

        // In the air (air combo): no moving, no attacking; the agent is off until it lands.
        if (airborne && airborne.IsAirborne)
        {
            knockback = Vector3.zero;
            meleeAttackers.Remove(this);
            return;
        }

        ApplyKnockback();

        Vector3 to = Flat(player.position - transform.position);
        float dist = to.magnitude;

        if (!aggro)
        {
            if (dist <= aggroRange) Aggro();
            return;
        }
        if (dist > giveUpRange) { aggro = false; engaged.Remove(this); agent.ResetPath(); return; }

        bool attacking = attack != null && attack.IsBusy;
        if (!attacking) meleeAttackers.Remove(this);
        if (attacking || Time.time < staggerUntil)
        {
            agent.isStopped = true;
            return;
        }
        agent.isStopped = false;
        Face(to);

        if (keepAwayDistance > 0f && dist < keepAwayDistance)
        {
            agent.SetDestination(transform.position - to.normalized * 4f); // back off
            return;
        }
        if (dist > attackRange)
        {
            agent.SetDestination(player.position);
            return;
        }

        if (Time.time >= nextAttackTime && TakeAttackSlot() && attack != null && attack.TryAttack(player))
        {
            nextAttackTime = Time.time + Random.Range(attackCooldown.x, attackCooldown.y);
            agent.ResetPath();
            return;
        }
        Circle(to);
    }

    // Waiting for a turn: strafe around the player at circleDistance instead of standing still.
    void Circle(Vector3 to)
    {
        Vector3 fromPlayer = Quaternion.AngleAxis(circleSign * circleSpeedDegrees * 0.5f, Vector3.up) * -to.normalized;
        float ring = Mathf.Max(circleDistance, keepAwayDistance);
        agent.SetDestination(player.position + fromPlayer * ring);
        if (Random.value < 0.15f * Time.deltaTime) circleSign = -circleSign; // occasionally change direction
    }

    bool TakeAttackSlot()
    {
        if (!usesAttackSlot) return true;
        if (meleeAttackers.Contains(this)) return true;
        if (meleeAttackers.Count >= MaxMeleeAttackers) return false;
        meleeAttackers.Add(this);
        return true;
    }

    void Aggro()
    {
        aggro = true;
        engaged.Add(this);
        nextAttackTime = Time.time + Random.Range(0.4f, 1f);
        if (heavyNotice) { StartCoroutine(Brace()); return; }
        if (body) StartCoroutine(Hop(0.35f, 0.25f)); // a little "!" hop when it notices you
    }

    void OnDamaged(HitInfo hit)
    {
        knockback += hit.direction * (hit.knockback * knockbackScale);
        if (!aggro) Aggro();
        bool attacking = attack != null && attack.IsBusy;
        // Light hits don't stop a committed attack; heavy ones are handled by the attack itself (interrupt).
        if (!attacking || hit.heavy) staggerUntil = Mathf.Max(staggerUntil, Time.time + (hit.heavy ? heavyStagger : lightStagger));
    }

    void ApplyKnockback()
    {
        if (knockback.sqrMagnitude < 0.0001f) return;
        if (agent.isOnNavMesh) agent.Move(knockback * Time.deltaTime);
        knockback = Vector3.Lerp(knockback, Vector3.zero, 1f - Mathf.Exp(-HitInfo.KnockbackDrag * Time.deltaTime));
    }

    void OnDied()
    {
        meleeAttackers.Remove(this);
        engaged.Remove(this);
        if (agent.isOnNavMesh) agent.isStopped = true;
        HitStop.Do(deathFreeze);
        Sfx.Play("enemy_death", 0.8f);
        CameraFeel.Kick(-1.5f);
        HitFX.Spawn(transform.position + Vector3.up, Vector3.up, true);
        StartCoroutine(DeathPop());
    }

    IEnumerator DeathPop()
    {
        Vector3 start = transform.localScale;
        // Swell for a moment, then collapse.
        for (float t = 0f; t < 0.08f; t += Time.deltaTime)
        {
            transform.localScale = start * (1f + 0.25f * t / 0.08f);
            yield return null;
        }
        var mats = new List<Material>();
        foreach (var r in GetComponentsInChildren<Renderer>())
            foreach (var m in r.materials)
                if (m.HasProperty(DissolveId)) mats.Add(m);
        if (mats.Count == 0)
        {
            for (float t = 0f; t < 0.18f; t += Time.deltaTime)
            {
                transform.localScale = start * 1.25f * (1f - t / 0.18f);
                yield return null;
            }
            Destroy(gameObject);
            yield break;
        }
        for (float t = 0f; t < dissolveTime; t += Time.deltaTime)
        {
            float k = t / dissolveTime;
            transform.localScale = start * Mathf.Lerp(1.25f, 1f, Mathf.Min(k * 4f, 1f));
            foreach (var m in mats) m.SetFloat(DissolveId, k);
            yield return null;
        }
        Destroy(gameObject);
    }

    IEnumerator Brace()
    {
        const float dip = 0.35f, hold = 0.35f, rise = 0.45f;
        const float total = dip + hold + rise;
        staggerUntil = Mathf.Max(staggerUntil, Time.time + total);
        nextAttackTime = Mathf.Max(nextAttackTime, Time.time + total + 0.3f);
        float glow = noticeGlow ? noticeGlow.intensity : 0f;
        bool stomped = false;
        Sfx.Play("land", 0.7f, 0.6f);
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            float down = t < dip ? Mathf.SmoothStep(0f, 1f, t / dip)
                       : t < dip + hold ? 1f
                       : 1f - Mathf.SmoothStep(0f, 1f, (t - dip - hold) / rise);
            if (body) body.localPosition = bodyBasePos + Vector3.down * (0.12f * down);
            if (noticeGlow) noticeGlow.intensity = glow * (1f + 2.5f * Mathf.Clamp01(t / (dip + hold)));
            if (player) Face(Flat(player.position - transform.position));
            if (!stomped && t >= dip + hold)
            {
                stomped = true;
                Sfx.Play("hit_heavy", 0.6f, 0.55f);
                CameraFeel.Kick(-0.8f);
            }
            yield return null;
        }
        if (body) body.localPosition = bodyBasePos;
        for (float t = 0f; noticeGlow && t < 0.4f; t += Time.deltaTime)
        {
            noticeGlow.intensity = Mathf.Lerp(glow * 3.5f, glow, t / 0.4f);
            yield return null;
        }
        if (noticeGlow) noticeGlow.intensity = glow;
    }

    IEnumerator Hop(float height, float time)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            body.localPosition = bodyBasePos + Vector3.up * (Mathf.Sin(t / time * Mathf.PI) * height);
            yield return null;
        }
        body.localPosition = bodyBasePos;
    }

    void Face(Vector3 to)
    {
        if (to.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-turnSharpness * Time.deltaTime));
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
