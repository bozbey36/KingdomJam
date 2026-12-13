using UnityEngine;

// Walk into it to make it the respawn point. Feel: its flame ignites with a burst when activated.
public class Checkpoint : MonoBehaviour
{
    [SerializeField] float radius = 2f;
    [SerializeField] Transform spawnPoint;
    [SerializeField] Light flame;
    [SerializeField] float litIntensity = 2.5f;
    [SerializeField] Color idleGlow = new Color(1f, 0.25f, 0.15f);
    [SerializeField] Color takenGlow = new Color(0.3f, 1f, 0.85f);

    public Transform SpawnPoint => spawnPoint ? spawnPoint : transform;
    public bool IsCurrent { get; set; }

    float burst;
    bool taken;
    Material ball;

    void Start()
    {
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i] || !mats[i].name.StartsWith("PR_ValveRed")) continue;
                ball = new Material(mats[i]);
                ball.EnableKeyword("_EMISSION");
                mats[i] = ball;
                r.sharedMaterials = mats;
                return;
            }
        }
    }

    void OnDestroy()
    {
        if (ball) Destroy(ball);
    }

    void Update()
    {
        var director = GameDirector.Instance;
        if (director && !IsCurrent && director.PlayerAlive
            && (director.Player.transform.position - transform.position).sqrMagnitude < radius * radius)
        {
            director.SetCheckpoint(this);
            burst = 1f;
            taken = true;
            HitFX.Spawn(transform.position + Vector3.up * 1.5f, Vector3.up, true);
        }

        burst = Mathf.Lerp(burst, 0f, 1f - Mathf.Exp(-3f * Time.deltaTime));
        if (flame) flame.intensity = (IsCurrent ? litIntensity + Mathf.Sin(Time.time * 9f) * 0.2f : 0.3f) + burst * 8f;
        if (flame) flame.color = taken ? takenGlow : idleGlow;
        if (ball) ball.SetColor("_EmissionColor", (taken ? takenGlow : idleGlow) * ((taken ? 2.2f + Mathf.Sin(Time.time * 3f) * 0.4f : 1.2f + Mathf.Sin(Time.time * 2f) * 0.3f) + burst * 6f));
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.7f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
