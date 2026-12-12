using System.Collections;
using UnityEngine;

// Combat test target: gets knocked back, pops on death and comes back after a delay.
[RequireComponent(typeof(Damageable))]
public class TrainingDummy : MonoBehaviour
{
    [SerializeField] float respawnDelay = 2f;
    [SerializeField] float attackRange = 3f;
    [SerializeField] float attackInterval = 2f;

    Damageable damageable;
    EnemyMeleeAttack attack;
    Airborne airborne;
    Transform player;
    float nextAttackTime;
    Vector3 velocity;
    Vector3 spawnPosition;
    Vector3 baseScale;

    void Awake()
    {
        damageable = GetComponent<Damageable>();
        attack = GetComponent<EnemyMeleeAttack>();
        airborne = GetComponent<Airborne>();
        spawnPosition = transform.position;
        baseScale = transform.localScale;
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
    }

    void OnDamaged(HitInfo hit) => velocity += hit.direction * hit.knockback;

    // Optional: dummies with an EnemyMeleeAttack swing at the player when close (dodge practice).
    void TryAttackPlayer()
    {
        if (attack == null || damageable.IsDead || attack.IsBusy || Time.time < nextAttackTime) return;
        if (airborne && airborne.IsAirborne) return;
        if (player == null)
        {
            var go = GameObject.FindWithTag("Player");
            if (go == null) return;
            player = go.transform;
        }
        if ((player.position - transform.position).sqrMagnitude > attackRange * attackRange) return;
        if (attack.TryAttack(player)) nextAttackTime = Time.time + attackInterval;
    }

    void OnDied() => StartCoroutine(DieAndRespawn());

    void Update()
    {
        TryAttackPlayer();
        if (velocity.sqrMagnitude < 0.0001f) return;
        transform.position += velocity * Time.deltaTime;
        velocity = Vector3.Lerp(velocity, Vector3.zero, 1f - Mathf.Exp(-HitInfo.KnockbackDrag * Time.deltaTime));
    }

    IEnumerator DieAndRespawn()
    {
        for (float t = 0f; t < 0.2f; t += Time.deltaTime)
        {
            transform.localScale = baseScale * (1f - t / 0.2f);
            yield return null;
        }
        transform.localScale = Vector3.zero;
        yield return new WaitForSeconds(respawnDelay);
        transform.position = spawnPosition;
        velocity = Vector3.zero;
        damageable.Revive();
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            transform.localScale = baseScale * Mathf.SmoothStep(0f, 1f, t / 0.25f);
            yield return null;
        }
        transform.localScale = baseScale;
    }
}
