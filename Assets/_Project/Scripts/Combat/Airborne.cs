using System;
using UnityEngine;
using UnityEngine.AI;

// Lets an enemy be launched and juggled for air combos. Only the height changes; horizontal movement
// stays with the enemy's own mover. NavMesh enemies leave the mesh while airborne and snap back on landing.
// States: rise (eased) -> hang (each air hit extends it) -> fall, or slam (fast drop + area damage on impact).
[RequireComponent(typeof(Damageable))]
public class Airborne : MonoBehaviour
{
    [Tooltip("Heavy enemies (elite, boss) only stagger.")]
    [SerializeField] bool canLaunch = true;
    [SerializeField] float riseTime = 0.25f;
    [Tooltip("Hang time after a launch before it starts falling.")]
    [SerializeField] float launchHang = 1f;
    [SerializeField] float fallGravity = -14f;

    public bool IsAirborne { get; private set; }
    public bool CanLaunch => canLaunch;
    // World height the enemy is rising to or hanging at (air combo aims the player here).
    public float TargetY => groundY + (rising ? riseTo : height);
    // Same, at the middle of the body (pivots differ: enemies at the feet, dummies at the center).
    public float TargetCenterY => TargetY + centerOffset;
    public event Action<bool> Landed; // true = slammed

    NavMeshAgent agent;
    Damageable damageable;
    float groundY, height, velocity, hangUntil;
    bool rising, slamming;
    float riseFrom, riseTo, riseT;
    float slamDamage, slamRadius;
    float centerOffset;
    readonly Collider[] overlap = new Collider[16];

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        damageable = GetComponent<Damageable>();
        var col = GetComponentInChildren<Collider>();
        if (col) centerOffset = col.bounds.center.y - transform.position.y;
    }

    public bool Launch(float toHeight, float extraHang = 0f)
    {
        if (!canLaunch || damageable.IsDead) return false;
        if (!IsAirborne)
        {
            groundY = transform.position.y;
            height = 0f;
            if (agent) agent.enabled = false;
        }
        IsAirborne = true;
        rising = true;
        slamming = false;
        riseFrom = height;
        riseTo = toHeight;
        riseT = 0f;
        velocity = 0f;
        hangUntil = Time.time + riseTime + launchHang + extraHang;
        return true;
    }

    // An air hit: a small bump up and more hang time.
    public void Juggle(float hang)
    {
        if (!IsAirborne || slamming) return;
        hangUntil = Mathf.Max(hangUntil, Time.time + hang + (rising ? riseTime : 0f));
        if (!rising) velocity = Mathf.Max(velocity, 1.2f);
    }

    public void Slam(float speed, float damage, float radius)
    {
        if (!IsAirborne) return;
        slamming = true;
        rising = false;
        velocity = -speed;
        slamDamage = damage;
        slamRadius = radius;
    }

    void Update()
    {
        if (!IsAirborne) return;
        float dt = Time.deltaTime;
        if (rising)
        {
            riseT = Mathf.Min(1f, riseT + dt / riseTime);
            height = Mathf.Lerp(riseFrom, riseTo, 1f - (1f - riseT) * (1f - riseT));
            if (riseT >= 1f) rising = false;
        }
        else if (!slamming && Time.time < hangUntil && !damageable.IsDead)
        {
            height += velocity * dt;
            velocity = Mathf.MoveTowards(velocity, 0f, 8f * dt); // the bump settles into a float
        }
        else
        {
            if (!slamming) velocity += fallGravity * dt;
            height += velocity * dt;
        }

        Vector3 p = transform.position;
        p.y = groundY + Mathf.Max(0f, height);
        transform.position = p;
        if (height <= 0f) Land();
    }

    void Land()
    {
        bool slammed = slamming;
        IsAirborne = false;
        rising = slamming = false;
        height = velocity = 0f;
        if (agent) agent.enabled = true; // re-enabling warps it back onto the mesh

        if (slammed)
        {
            // Impact: everything around takes the shock, thrown outward.
            Vector3 c = transform.position;
            int n = Physics.OverlapSphereNonAlloc(c, slamRadius, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var d = overlap[i].GetComponentInParent<Damageable>();
                if (d == null || d == damageable || d.IsDead) continue;
                Vector3 dir = d.transform.position - c;
                dir.y = 0f;
                dir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
                d.TakeHit(new HitInfo { damage = slamDamage, point = d.transform.position + Vector3.up * 0.5f, direction = dir, knockback = 10f, heavy = true });
            }
            HitFX.Spawn(c + Vector3.up * 0.2f, Vector3.up, true);
        }
        Landed?.Invoke(slammed);
    }
}
