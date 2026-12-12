using UnityEngine;

// Walk into it to make it the respawn point. Feel: its flame ignites with a burst when activated.
public class Checkpoint : MonoBehaviour
{
    [SerializeField] float radius = 2f;
    [SerializeField] Transform spawnPoint;
    [SerializeField] Light flame;
    [SerializeField] float litIntensity = 2.5f;

    public Transform SpawnPoint => spawnPoint ? spawnPoint : transform;
    public bool IsCurrent { get; set; }

    float burst;

    void Update()
    {
        var director = GameDirector.Instance;
        if (director && !IsCurrent && director.PlayerAlive
            && (director.Player.transform.position - transform.position).sqrMagnitude < radius * radius)
        {
            director.SetCheckpoint(this);
            burst = 1f;
            HitFX.Spawn(transform.position + Vector3.up * 1.5f, Vector3.up, true);
        }

        burst = Mathf.Lerp(burst, 0f, 1f - Mathf.Exp(-3f * Time.deltaTime));
        if (flame) flame.intensity = (IsCurrent ? litIntensity + Mathf.Sin(Time.time * 9f) * 0.2f : 0.3f) + burst * 8f;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.7f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
