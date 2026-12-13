using System;
using UnityEngine;

// Telegraphed ranged shot: windup (glows, aims at the player), fire a projectile, recovery.
// Aim stops tracking late in the windup and does not lead the target, so moving sideways dodges it.
// A heavy hit during windup interrupts it.
[RequireComponent(typeof(Damageable))]
public class EnemyRangedAttack : MonoBehaviour, IEnemyAttack
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [Serializable]
    public class Volley
    {
        public float windup = 0.6f;
        public float recovery = 0.5f;
        public int count = 1;
        public float spread = 0f;
        public float interval = 0f;
        public float damage = 12f;
        public float speed = 16f;
        public float weight = 1f;
    }

    [SerializeField] Projectile projectilePrefab;
    [SerializeField] Transform muzzle;
    [SerializeField] float windup = 0.6f;
    [SerializeField] float recovery = 0.5f;
    [SerializeField, Range(0f, 1f)] float trackUntil = 0.8f;
    [SerializeField] float damage = 12f;
    [SerializeField] float projectileSpeed = 16f;
    [SerializeField] Volley[] volleys;

    [Header("Telegraph")]
    [SerializeField] Renderer[] renderers;
    [SerializeField] Color tellColor = new Color(1f, 0.55f, 0.1f);
    [SerializeField] Color cueColor = new Color(1f, 0.95f, 0.7f);
    [SerializeField] float cueTime = 0.2f;

    enum Phase { None, Windup, Firing, Recovery }

    public bool IsBusy => phase != Phase.None;
    public float Duration => volley.windup + volley.interval * (volley.count - 1) + volley.recovery;

    Damageable damageable;
    MaterialPropertyBlock block;
    Color baseColor = Color.white;
    Phase phase;
    float phaseTime;
    Transform target;
    Vector3 aimPoint;
    Volley volley;
    Volley legacy;
    int shotsFired;
    int lastPick = -1;

    void Awake()
    {
        damageable = GetComponent<Damageable>();
        block = new MaterialPropertyBlock();
        if (renderers.Length > 0 && renderers[0] && renderers[0].sharedMaterial.HasProperty(BaseColorId))
            baseColor = renderers[0].sharedMaterial.GetColor(BaseColorId);
        legacy = new Volley { windup = windup, recovery = recovery, damage = damage, speed = projectileSpeed };
        volley = legacy;
    }

    void OnEnable()
    {
        damageable.Damaged += OnDamaged;
        damageable.Died += Cancel;
    }

    void OnDisable()
    {
        damageable.Damaged -= OnDamaged;
        damageable.Died -= Cancel;
    }

    public bool TryAttack(Transform newTarget)
    {
        if (IsBusy || damageable.IsDead) return false;
        target = newTarget;
        volley = Pick();
        phase = Phase.Windup;
        phaseTime = 0f;
        return true;
    }

    Volley Pick()
    {
        if (volleys == null || volleys.Length == 0) return legacy;
        float total = 0f;
        for (int i = 0; i < volleys.Length; i++) if (i != lastPick || volleys.Length == 1) total += volleys[i].weight;
        float roll = UnityEngine.Random.value * total;
        for (int i = 0; i < volleys.Length; i++)
        {
            if (i == lastPick && volleys.Length > 1) continue;
            roll -= volleys[i].weight;
            if (roll <= 0f) { lastPick = i; return volleys[i]; }
        }
        lastPick = volleys.Length - 1;
        return volleys[lastPick];
    }

    void OnDamaged(HitInfo hit)
    {
        if (hit.heavy && phase == Phase.Windup) { phase = Phase.Recovery; phaseTime = 0f; SetTell(0f); }
    }

    void Cancel()
    {
        phase = Phase.None;
        SetTell(0f);
    }

    void Update()
    {
        if (IntroCinematic.Cutscene) return;
        if (phase == Phase.None) return;
        phaseTime += Time.deltaTime;

        if (phase == Phase.Windup)
        {
            float t = phaseTime / volley.windup;
            if (target && t < trackUntil)
            {
                aimPoint = target.position + Vector3.up * 0.3f;
                Vector3 to = aimPoint - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
            SetTell(phaseTime < 0.12f ? 1f : volley.windup - phaseTime <= cueTime ? -1f : Mathf.Lerp(0.35f, 0.95f, t));
            if (phaseTime < volley.windup) return;
            phase = Phase.Firing;
            phaseTime = 0f;
            shotsFired = 0;
            SetTell(0f);
        }
        if (phase == Phase.Firing)
        {
            while (shotsFired < volley.count && phaseTime >= volley.interval * shotsFired) Fire(shotsFired++);
            if (shotsFired < volley.count) return;
            phase = Phase.Recovery;
            phaseTime = 0f;
            return;
        }
        if (phase == Phase.Recovery && phaseTime >= volley.recovery) phase = Phase.None;
    }

    void Fire(int index)
    {
        if (!projectilePrefab) return;
        Vector3 from = muzzle ? muzzle.position : transform.position + Vector3.up;
        Vector3 dir = (aimPoint - from).normalized;
        if (volley.count > 1 && volley.spread > 0f)
            dir = Quaternion.AngleAxis(Mathf.Lerp(-volley.spread * 0.5f, volley.spread * 0.5f, index / (volley.count - 1f)), Vector3.up) * dir;
        var p = Instantiate(projectilePrefab, from, Quaternion.LookRotation(dir));
        p.Launch(dir * volley.speed, volley.damage, transform);
    }

    void SetTell(float amount)
    {
        foreach (var r in renderers)
        {
            if (!r) continue;
            if (amount == 0f) { r.SetPropertyBlock(null); continue; }
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, amount < 0f ? cueColor : Color.Lerp(baseColor, tellColor, amount));
            r.SetPropertyBlock(block);
        }
    }
}
