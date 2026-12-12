using UnityEngine;

// Enemy shot: flies straight, hurts the player, bursts on walls.
// Passes through a dashing player (i-frames); a perfect dodge makes it ignore the player for good.
public class Projectile : MonoBehaviour, IThreat
{
    [SerializeField] float radius = 0.3f;
    [SerializeField] float lifetime = 3f;
    [Tooltip("Layers the shot bursts on (level geometry).")]
    [SerializeField] LayerMask wallMask = 1;

    Vector3 velocity;
    float damage;
    Transform owner;
    bool reflected;
    float age;
    bool dodged;
    readonly Collider[] overlap = new Collider[4];

    public void Launch(Vector3 v, float dmg, Transform from = null)
    {
        velocity = v;
        damage = dmg;
        owner = from;
    }

    void OnEnable() => Threats.All.Add(this);
    void OnDisable() => Threats.All.Remove(this);

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age > lifetime) { Destroy(gameObject); return; }

        Vector3 step = velocity * dt;
        if (Physics.SphereCast(transform.position, radius * 0.5f, velocity.normalized, out RaycastHit wall, step.magnitude, wallMask, QueryTriggerInteraction.Ignore))
        {
            if (reflected && wall.collider.GetComponentInParent<Damageable>())
            {
                transform.position = wall.point;
                if (HitEnemies()) return;
            }
            Burst(wall.point, wall.normal);
            return;
        }
        transform.position += step;

        if (reflected) { HitEnemies(); return; }
        if (dodged) return;
        int n = Physics.OverlapSphereNonAlloc(transform.position, radius, overlap, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var vitals = overlap[i].GetComponentInParent<PlayerVitals>();
            if (vitals == null || vitals.IsInvulnerable) continue;
            if (PlayerParry.TryParry(transform.position)) { Reflect(); return; }
            vitals.TakeDamage(damage);
            Burst(transform.position, -velocity.normalized);
            return;
        }
    }

    public bool Threatens(Vector3 position, float window)
    {
        if (dodged) return false;
        Vector3 to = position + Vector3.up * 0.3f - transform.position;
        float speed = velocity.magnitude;
        if (speed < 0.01f) return false;
        Vector3 dir = velocity / speed;
        float along = Vector3.Dot(to, dir);
        if (along < 0f || along / speed > window) return false; // behind us, or too far out
        float miss = (to - dir * along).magnitude;
        return miss <= radius + 0.8f;
    }

    public void MarkDodged() => dodged = true;

    void Reflect()
    {
        reflected = true;
        dodged = true;
        float speed = velocity.magnitude * 1.4f;
        Vector3 dir = owner ? (owner.position + Vector3.up - transform.position).normalized : -velocity.normalized;
        velocity = dir * speed;
        transform.rotation = Quaternion.LookRotation(dir);
        age = 0f;
    }

    bool HitEnemies()
    {
        int n = Physics.OverlapSphereNonAlloc(transform.position, radius * 1.5f, overlap, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            if (overlap[i].GetComponentInParent<PlayerVitals>()) continue;
            var target = overlap[i].GetComponentInParent<Damageable>();
            if (target == null || target.IsDead) continue;
            target.TakeHit(new HitInfo { damage = damage * 2f, point = transform.position, direction = velocity.normalized, knockback = 6f, heavy = true });
            Burst(transform.position, -velocity.normalized);
            return true;
        }
        return false;
    }

    void Burst(Vector3 point, Vector3 normal)
    {
        HitFX.Spawn(point, normal, false);
        Destroy(gameObject);
    }
}
