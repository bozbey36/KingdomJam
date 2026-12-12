using UnityEngine;
using UnityEngine.AI;

public class SpiderMotion : MonoBehaviour
{
    [SerializeField] Transform visual;
    [SerializeField] float stepRate = 10f;
    [SerializeField] float bobHeight = 0.08f;
    [SerializeField] float rearAngle = 28f;
    [SerializeField, Range(0.1f, 0.9f)] float windupShare = 0.55f;

    NavMeshAgent agent;
    IEnemyAttack attack;
    Damageable damageable;
    Vector3 basePos;
    Quaternion baseRot;
    float phase, busyTime;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        attack = GetComponent<IEnemyAttack>();
        damageable = GetComponent<Damageable>();
        basePos = visual.localPosition;
        baseRot = visual.localRotation;
    }

    void Update()
    {
        if (damageable.IsDead) return;
        float move = Mathf.Clamp01(agent.velocity.magnitude / 2f);
        phase += Time.deltaTime * stepRate * (0.25f + move);

        bool busy = attack != null && attack.IsBusy;
        busyTime = busy ? busyTime + Time.deltaTime : 0f;
        float k = busy ? busyTime / Mathf.Max(0.01f, attack.Duration) : 1f;
        float rear = 0f, recoil = 0f, shake = 0f;
        if (busy && k < windupShare)
        {
            float w = k / windupShare;
            rear = Mathf.SmoothStep(0f, 1f, w);
            shake = w * w;
        }
        else if (busy)
        {
            float r = (k - windupShare) / (1f - windupShare);
            recoil = Mathf.Exp(-r * 6f);
            rear = (1f - r) * 0.4f;
        }

        float bob = Mathf.Abs(Mathf.Sin(phase)) * bobHeight * (0.3f + move);
        Vector3 jitter = Random.insideUnitSphere * 0.02f * shake;
        visual.localPosition = basePos + Vector3.up * bob + Vector3.back * (0.25f * recoil) + jitter;
        visual.localRotation = baseRot * Quaternion.Euler(
            -rearAngle * rear + 12f * recoil + Mathf.Sin(phase * 2f) * 3f * move,
            Mathf.Sin(phase) * 6f * move,
            Mathf.Cos(phase) * 4f * move);
    }
}
