using UnityEngine;

public class SpiritBody : MonoBehaviour
{
    [SerializeField] SpiritCompanion spirit;
    [SerializeField] float hopHeight = 0.16f;
    [SerializeField] float hopLength = 0.9f;
    [SerializeField] float maxHopsPerSecond = 2.6f;
    [SerializeField] float twist = 13f;
    [SerializeField] float lean = 5f;

    Transform[] eyes;
    Vector3[] eyeScale;
    Vector3 basePos, last;
    float phase, walk, fly = 1f, kick, blinkAt, blinkT = 1f;

    public void Init(SpiritCompanion owner) => spirit = owner;

    public void Kick(float amount) => kick = Mathf.Max(kick, amount);

    void Awake()
    {
        basePos = transform.localPosition;
        last = transform.position;
        var found = new System.Collections.Generic.List<Transform>();
        foreach (var t in GetComponentsInChildren<Transform>())
            if (t.name.Contains("Goz")) found.Add(t);
        eyes = found.ToArray();
        eyeScale = new Vector3[eyes.Length];
        for (int i = 0; i < eyes.Length; i++) eyeScale[i] = eyes[i].localScale;
        blinkAt = Time.time + Random.Range(1f, 4f);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt < 0.0001f) return;
        Vector3 anchor = transform.parent ? transform.parent.position : transform.position;
        Vector3 v = (anchor - last) / dt;
        last = anchor;
        v.y = 0f;
        float speed = v.magnitude;
        bool walking = spirit && spirit.Walking;

        walk = Mathf.MoveTowards(walk, walking && speed > 0.3f ? 1f : 0f, dt * 5f);
        fly = Mathf.MoveTowards(fly, walking ? 0f : 1f, dt * 3f);
        if (walking) phase += Mathf.Clamp(speed / hopLength, 1.2f, maxHopsPerSecond) * Mathf.PI * dt;

        float t = Time.time;
        float s = Mathf.Sin(phase);
        float air = Mathf.Abs(s);
        float land = Mathf.Pow(1f - air, 6f) * walk;
        kick = Mathf.MoveTowards(kick, 0f, dt * 2.5f);
        float boing = Mathf.Sin(kick * Mathf.PI * 4f) * kick * 0.25f;

        float squash = 1f - 0.16f * land + 0.08f * air * walk + Mathf.Sin(t * 2.4f) * 0.03f * (1f - walk) + boing;
        float wide = 1f / Mathf.Sqrt(Mathf.Max(0.5f, squash));
        transform.localPosition = basePos + Vector3.up * (air * hopHeight * walk + fly * Mathf.Sin(t * 2f) * 0.05f + kick * 0.1f);
        float yaw = s * twist * walk;
        float roll = s * lean * walk + fly * Mathf.Sin(t * 1.3f) * 6f;
        float pitch = walk * 7f + fly * Mathf.Sin(t * 1.7f) * 4f;
        transform.localRotation = Quaternion.Euler(pitch, yaw, -roll);
        transform.localScale = new Vector3(wide, squash, wide);
        Blink(dt);
    }

    void Blink(float dt)
    {
        if (Time.time >= blinkAt)
        {
            blinkT = 0f;
            blinkAt = Time.time + Random.Range(2f, 5f);
        }
        blinkT = Mathf.Min(1f, blinkT + dt / 0.16f);
        float open = Mathf.Max(0.1f, Mathf.Abs(blinkT * 2f - 1f));
        for (int i = 0; i < eyes.Length; i++)
            eyes[i].localScale = new Vector3(eyeScale[i].x, eyeScale[i].y, eyeScale[i].z * open);
    }
}
