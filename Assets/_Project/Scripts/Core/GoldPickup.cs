using UnityEngine;

// One coin. Bursts out, bounces, then flies to the player when close and pays into the wallet.
// Feel: arcs with a spin, small bounces, a beat of rest, then an accelerating "zip" into the player.
public class GoldPickup : MonoBehaviour
{
    const float Gravity = -22f;
    const float Radius = 0.12f;
    static readonly int GroundMask = ~(1 << 8); // ignore the Enemy layer (the coin starts inside the enemy)

    [SerializeField] Transform visual;
    [Tooltip("Seconds after spawning before it can be collected (let the burst read).")]
    [SerializeField] float restTime = 0.35f;
    [SerializeField] float flySpeed = 22f;

    static int coinStreak;
    static float lastCoinTime;

    int value;
    Vector3 velocity;
    float age;
    bool grounded, flying;
    float flyT;

    // Splits the amount into up to maxCoins coins and throws them out of the point.
    public static void Burst(GoldPickup prefab, Vector3 point, int amount, int maxCoins = 8)
    {
        if (prefab == null || amount <= 0) return;
        int coins = Mathf.Clamp(amount, 1, maxCoins);
        int each = amount / coins, extra = amount % coins;
        for (int i = 0; i < coins; i++)
        {
            var c = Instantiate(prefab, point + Vector3.up * 0.8f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            c.value = each + (i < extra ? 1 : 0);
            Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(1.5f, 3.5f);
            c.velocity = new Vector3(dir.x, Random.Range(5f, 7.5f), dir.y);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        var wallet = PlayerWallet.Instance;

        if (!flying && wallet && age >= restTime &&
            (wallet.transform.position - transform.position).sqrMagnitude < wallet.MagnetRange * wallet.MagnetRange)
            flying = true;

        if (flying) Fly(wallet, dt);
        else Fall(dt);

        if (visual) visual.Rotate(0f, (flying ? 900f : grounded ? 140f : 540f) * dt, 0f, Space.World);
    }

    void Fall(float dt)
    {
        if (grounded)
        {
            // Idle: a slow bob so it reads as a pickup.
            if (visual) visual.localPosition = Vector3.up * (0.15f + Mathf.Sin(age * 3f + value) * 0.05f);
            return;
        }
        velocity.y += Gravity * dt;
        Vector3 step = velocity * dt;
        if (velocity.y < 0f && Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, -step.y + Radius, GroundMask, QueryTriggerInteraction.Ignore))
        {
            transform.position = new Vector3(transform.position.x + step.x, hit.point.y + Radius, transform.position.z + step.z);
            // Bounce, losing most of the energy; settle when the bounce is tiny.
            velocity = new Vector3(velocity.x * 0.5f, -velocity.y * 0.35f, velocity.z * 0.5f);
            if (velocity.y < 1f) grounded = true;
            return;
        }
        transform.position += step;
        if (transform.position.y < -50f) Destroy(gameObject); // fell out of the world
    }

    void Fly(PlayerWallet wallet, float dt)
    {
        if (!wallet) return;
        // Ease in: starts slow, then zips (reads as being pulled).
        flyT = Mathf.Min(1f, flyT + dt * 2.5f);
        Vector3 target = wallet.transform.position + Vector3.up * 0.3f;
        Vector3 to = target - transform.position;
        float step = flySpeed * flyT * flyT * dt + 1.5f * dt;
        if (to.magnitude <= step + 0.3f)
        {
            wallet.Add(value);
            // Coins collected in a row climb in pitch.
            coinStreak = Time.time - lastCoinTime < 0.4f ? coinStreak + 1 : 0;
            lastCoinTime = Time.time;
            Sfx.Play("coin", 0.5f, 1f + 0.05f * Mathf.Min(coinStreak, 12), 0f);
            Destroy(gameObject);
            return;
        }
        transform.position += to.normalized * step;
    }
}
