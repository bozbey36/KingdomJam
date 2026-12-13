using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Collider))]
public class Ambush : MonoBehaviour
{
    [SerializeField] GameObject meleePrefab;
    [SerializeField] GameObject rangedPrefab;
    [SerializeField] GameObject elitePrefab;
    [Range(0f, 1f)] [SerializeField] float eliteChance = 0.1f;
    [SerializeField] int maxRanged = 2;
    [SerializeField] int minCount = 4;
    [SerializeField] int maxCount = 5;
    [SerializeField] float radius = 5.5f;
    [SerializeField] float spawnInterval = 0.18f;
    [SerializeField] float riseTime = 0.35f;
    [Tooltip("Seconds after any ambush before another one can spring.")]
    [SerializeField] float globalCooldown = 45f;
    [SerializeField] bool scriptOnly;
    [SerializeField] bool forceElite;
    [Min(1)] [SerializeField] int waves = 1;
    [SerializeField] string tipText;
    [SerializeField] string tipAction;
    [TextArea] [SerializeField] string spiritLine;

    static float nextAllowed;
    static int springing;
    public static bool Springing => springing > 0;
    static readonly List<Ambush> all = new List<Ambush>();
    public static bool Active => springing > 0 || all.Exists(a => a.busy);

    bool armed = true;
    int run;
    bool finished;
    bool busy;
    PlayerVitals player;
    IntroCinematic intro;
    readonly List<GameObject> spawned = new List<GameObject>();

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        all.Add(this);
        armed = !scriptOnly;
        nextAllowed = 0f;
        springing = 0;
    }

    void Start()
    {
        player = FindAnyObjectByType<PlayerVitals>();
        intro = FindAnyObjectByType<IntroCinematic>();
        if (player) player.Died += OnPlayerDied;
    }

    void OnDestroy()
    {
        all.Remove(this);
        if (player) player.Died -= OnPlayerDied;
    }

    public void Trigger()
    {
        if (player && player.Health > 0f) StartCoroutine(Spring());
    }

    void OnTriggerStay(Collider other)
    {
        if (scriptOnly || !armed || springing > 0 || Time.time < nextAllowed || !player || other.gameObject != player.gameObject) return;
        if (!player.HasSpirit || player.Health <= 0f || EnemyBrain.Engaged > 0 || IntroCinematic.Cutscene || (intro && intro.Playing)) return;
        var cc = player.GetComponent<CharacterController>();
        if (cc && !cc.isGrounded) return;
        StartCoroutine(Spring());
    }

    IEnumerator Spring()
    {
        armed = false;
        while (!player.HasSpirit || EnemyBrain.Engaged > 0) yield return null;
        busy = true;
        springing++;
        nextAllowed = Time.time + globalCooldown;
        PlayerHUD.ShowBanner("Ambush!", 1.2f);
        Sfx.Play("elite_charge", 0.9f, 0.8f);
        CameraFeel.Kick(-2.5f);
        HitStop.Slow(0.35f, 0.4f);

        int myRun = ++run;
        for (int w = 0; w < waves; w++)
        {
            if (w > 0)
            {
                while (run == myRun && spawned.Exists(e => e && !e.GetComponent<Damageable>().IsDead)) yield return null;
                if (run != myRun) yield break;
                yield return new WaitForSeconds(1.2f);
                if (run != myRun) yield break;
                while (run == myRun && !player.HasSpirit) yield return null;
                if (run != myRun) yield break;
                springing++;
                PlayerHUD.ShowBanner("Wave " + (w + 1) + " / " + waves, 1.5f);
                Sfx.Play("elite_charge", 0.8f, 0.9f + 0.1f * w);
                CameraFeel.Kick(-2f);
            }
            yield return SpawnWave(Random.Range(minCount, maxCount + 1) + w, w == waves - 1);
            springing--;
            if (w > 0) continue;
            if (!string.IsNullOrEmpty(spiritLine)) SpiritDialogue.Say(spiritLine, true);
            if (!string.IsNullOrEmpty(tipText))
                PlayerHUD.ShowBanner(tipText.Replace("{key}", string.IsNullOrEmpty(tipAction) ? "" : ControlBindings.KeyboardKey(tipAction)), 4f);
        }
        while (run == myRun && spawned.Exists(e => e && !e.GetComponent<Damageable>().IsDead)) yield return null;
        if (run != myRun) yield break;
        busy = false;
        finished = true;
        if (waves < 2) yield break;
        PlayerHUD.ShowBanner("Ambush cleared!", 2f);
        Sfx.Play("bond", 0.7f);
    }

    IEnumerator SpawnWave(int count, bool last)
    {
        var wave = Compose(count, last);
        float start = Random.Range(0f, 360f);
        Vector3 center = scriptOnly ? transform.position + Vector3.up : player.transform.position;
        if (Physics.Raycast(center, Vector3.down, out RaycastHit floor, 4f, ~0, QueryTriggerInteraction.Ignore)) center = floor.point;
        float scale = player.transform.localScale.y;
        for (int i = 0; i < count && player.Health > 0f; i++)
        {
            var prefab = wave[i];
            float angle = start + i * 360f / count + Random.Range(-12f, 12f);
            if (prefab && FindSpot(center, angle, radius * scale, out Vector3 spot))
            {
                var e = Instantiate(prefab, spot, Quaternion.LookRotation(Flat(center - spot)));
                spawned.Add(e);
                StartCoroutine(Rise(e.transform));
            }
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    List<GameObject> Compose(int count, bool last)
    {
        var wave = new List<GameObject>();
        if (elitePrefab && ((forceElite && last) || Random.value < eliteChance)) wave.Add(elitePrefab);
        int ranged = Mathf.Min(Random.Range(1, maxRanged + 1), count - wave.Count - 1);
        for (int i = 0; i < ranged; i++) wave.Add(rangedPrefab);
        while (wave.Count < count) wave.Add(meleePrefab);
        for (int i = wave.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (wave[i], wave[j]) = (wave[j], wave[i]);
        }
        return wave;
    }

    bool FindSpot(Vector3 center, float angle, float dist, out Vector3 spot)
    {
        for (float d = dist; d >= dist * 0.5f; d -= dist * 0.25f)
        {
            Vector3 want = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * d;
            if (!NavMesh.SamplePosition(want, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) continue;
            if (Mathf.Abs(hit.position.y - center.y) > 1.5f) continue;
            if (Physics.Linecast(center + Vector3.up * 1.2f, hit.position + Vector3.up * 1.2f, ~0, QueryTriggerInteraction.Ignore)) continue;
            spot = hit.position;
            return true;
        }
        spot = default;
        return false;
    }

    IEnumerator Rise(Transform e)
    {
        Vector3 full = e.localScale;
        HitFX.Spawn(e.position + Vector3.up * 0.5f, Vector3.up, true);
        Sfx.Play("robot_charge", 0.6f, Random.Range(0.9f, 1.15f));
        for (float t = 0f; t < riseTime && e; t += Time.deltaTime)
        {
            float k = t / riseTime;
            e.localScale = full * (k < 0.7f ? Mathf.Lerp(0.2f, 1.12f, k / 0.7f) : Mathf.Lerp(1.12f, 1f, (k - 0.7f) / 0.3f));
            yield return null;
        }
        if (e) e.localScale = full;
    }

    void OnPlayerDied()
    {
        if (armed) return;
        bool waiting = run > 0 && waves > 1 && !finished;
        if (!waiting && !spawned.Exists(e => e && !e.GetComponent<Damageable>().IsDead)) return;
        run++;
        foreach (var e in spawned) if (e) Destroy(e);
        busy = false;
        spawned.Clear();
        armed = true;
        nextAllowed = 0f;
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.001f ? v.normalized : Vector3.forward;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
