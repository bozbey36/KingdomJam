using System;
using UnityEngine.AI;
using UnityEngine;

// One telegraphed melee attack: windup (glows and leans back, tracks the target), strike (lunges, hits),
// recovery (open to punishment). Reused by enemy AI; TrainingDummy calls TryAttack for testing.
// A heavy hit during windup interrupts it. Perfect dodge reads Threatens() to see an incoming hit.
[RequireComponent(typeof(Damageable))]
public class EnemyMeleeAttack : MonoBehaviour, IThreat, IEnemyAttack
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [Serializable]
    public class Swing
    {
        public string state = "Attack";
        public AnimationClip clip;
        [Range(0f, 1f)] public float impact = 0.5f;
        [Range(0f, 1f)] public float windback = 0.3f;
        public float windup = 0.7f;
        public float active = 0.1f;
        public float recovery = 0.6f;
        public float damage = 20f;
        public float reach = 1.8f;
        public float radius = 1f;
        public float lunge = 1f;
        public float lean = 1f;
        public int followUp = -1;
        public float weight = 1f;
    }

    [Header("Timing (s)")]
    [SerializeField] float windup = 0.7f;
    [SerializeField] float active = 0.1f;
    [SerializeField] float recovery = 0.6f;
    [Tooltip("Stops turning toward the target this far into the windup, so a late sidestep works.")]
    [SerializeField, Range(0f, 1f)] float trackUntil = 0.7f;

    [Header("Hit")]
    [SerializeField] float damage = 20f;
    [SerializeField] float reach = 1.8f;
    [SerializeField] float radius = 1f;
    [SerializeField] float lunge = 1f;

    [Header("Moves")]
    [SerializeField] Swing[] moves;
    [SerializeField] float parriedStun = 1.1f;

    [Header("Telegraph")]
    [SerializeField] Renderer[] renderers;
    [SerializeField] Transform body;
    [SerializeField] Color tellColor = new Color(1f, 0.55f, 0.1f);
    [SerializeField] Color cueColor = new Color(1f, 0.95f, 0.7f);
    [SerializeField] float leanBack = 20f;
    [SerializeField] float leanForward = 25f;

    enum Phase { None, Windup, Active, Recovery }

    public bool IsBusy => phase != Phase.None;
    public float Duration => move.windup + move.active + move.recovery;
    public float TimeToImpact => phase == Phase.Windup ? move.windup - phaseTime : float.PositiveInfinity;
    public Swing Current => move;

    public event Action<Swing> MoveStarted;
    public event Action Struck;
    public event Action Parried;
    public event Action ParryCue;

    Damageable damageable;
    MaterialPropertyBlock block;
    Color baseColor = Color.white;
    Phase phase;
    float phaseTime;
    Transform target;
    bool hitLanded;
    float lean;
    NavMeshAgent agent;
    Swing move;
    Swing legacy;
    int lastPick = -1;
    bool cued;
    Transform hand;
    Renderer arm;
    readonly Collider[] overlap = new Collider[8];
    readonly RaycastHit[] rayHits = new RaycastHit[8];

    void Awake()
    {
        damageable = GetComponent<Damageable>();
        agent = GetComponent<NavMeshAgent>();
        block = new MaterialPropertyBlock();
        if (renderers.Length > 0 && renderers[0] && renderers[0].sharedMaterial.HasProperty(BaseColorId))
            baseColor = renderers[0].sharedMaterial.GetColor(BaseColorId);
        foreach (var a in GetComponentsInChildren<Animator>(true)) if (a.isHuman) { hand = a.GetBoneTransform(HumanBodyBones.RightHand); break; }
        if (!hand) foreach (var r in renderers) if (r && r.name.EndsWith("Arm.R")) arm = r;
        legacy = new Swing { windup = windup, active = active, recovery = recovery, damage = damage, reach = reach, radius = radius, lunge = lunge };
        move = legacy;
    }

    void OnEnable()
    {
        Threats.All.Add(this);
        damageable.Damaged += OnDamaged;
        damageable.Died += Cancel;
    }

    void OnDisable()
    {
        Threats.All.Remove(this);
        damageable.Damaged -= OnDamaged;
        damageable.Died -= Cancel;
    }

    public bool TryAttack(Transform newTarget)
    {
        if (IsBusy || damageable.IsDead) return false;
        target = newTarget;
        Begin(PickMove());
        return true;
    }

    Swing PickMove()
    {
        if (moves == null || moves.Length == 0) return legacy;
        float total = 0f;
        for (int i = 0; i < moves.Length; i++) if (i != lastPick || moves.Length == 1) total += moves[i].weight;
        float roll = UnityEngine.Random.value * total;
        for (int i = 0; i < moves.Length; i++)
        {
            if (i == lastPick && moves.Length > 1) continue;
            roll -= moves[i].weight;
            if (roll <= 0f) { lastPick = i; return moves[i]; }
        }
        lastPick = moves.Length - 1;
        return moves[lastPick];
    }

    void Begin(Swing m)
    {
        move = m;
        phase = Phase.Windup;
        phaseTime = 0f;
        cued = false;
        hitLanded = false;
        MoveStarted?.Invoke(m);
    }

    // True if this attack lands within `window` seconds and `position` is inside (or near) its hit zone.
    public bool Threatens(Vector3 position, float window)
    {
        if (phase != Phase.Windup || TimeToImpact > window) return false;
        return Vector3.Distance(StrikeCenter(), position) <= move.radius + 1f;
    }

    // Perfect dodge: this swing can no longer hit, even if the dash ends before the strike.
    public void MarkDodged() => hitLanded = true;

    void OnDamaged(HitInfo hit)
    {
        if (hit.heavy && phase == Phase.Windup) Interrupt();
    }

    void Interrupt()
    {
        phase = Phase.Recovery;
        phaseTime = 0f;
        SetTell(0f);
    }

    void Cancel()
    {
        phase = Phase.None;
        SetTell(0f);
    }

    void GetParried()
    {
        hitLanded = true;
        move = new Swing { state = move.state, windup = move.windup, active = 0f, recovery = parriedStun, followUp = -1, lean = move.lean };
        phase = Phase.Recovery;
        phaseTime = 0f;
        lean = -leanBack * 1.4f * Mathf.Max(move.lean, 0.5f);
        SetTell(0f);
        Parried?.Invoke();
    }

    void Update()
    {
        if (IntroCinematic.Cutscene) return;
        if (phase == Phase.None) { lean = Mathf.Lerp(lean, 0f, 1f - Mathf.Exp(-10f * Time.deltaTime)); ApplyLean(); return; }
        phaseTime += Time.deltaTime;

        switch (phase)
        {
            case Phase.Windup:
                float t = phaseTime / move.windup;
                if (target && t < trackUntil) FaceTarget(12f);
                float left = move.windup - phaseTime;
                bool cue = left <= PlayerParry.Window;
                if (cue && !cued) { cued = true; HitFX.Glint(GlintPoint(), transform.localScale.y); ParryCue?.Invoke(); }
                SetTell(cue ? -1f : phaseTime < 0.12f ? 1f : Mathf.Lerp(0.35f, 0.9f, t));
                lean = -leanBack * move.lean * EaseOut(t);
                if (phaseTime >= move.windup) { phase = Phase.Active; phaseTime = 0f; SetTell(0f); Struck?.Invoke(); }
                break;
            case Phase.Active:
                if (move.active > 0f) Move(transform.forward * (move.lunge / move.active * Time.deltaTime));
                lean = leanForward * move.lean;
                if (!hitLanded) TryHit();
                if (phase != Phase.Active) break;
                if (phaseTime >= move.active)
                {
                    if (move.followUp >= 0 && moves != null && move.followUp < moves.Length) Begin(moves[move.followUp]);
                    else { phase = Phase.Recovery; phaseTime = 0f; }
                }
                break;
            case Phase.Recovery:
                SetTell(0f);
                lean = Mathf.Lerp(lean, 0f, 1f - Mathf.Exp(-6f * Time.deltaTime));
                if (phaseTime >= move.recovery) phase = Phase.None;
                break;
        }
        ApplyLean();
    }

    void TryHit()
    {
        int n = Physics.OverlapSphereNonAlloc(StrikeCenter(), move.radius, overlap, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var vitals = overlap[i].GetComponentInParent<PlayerVitals>();
            if (vitals == null) continue;
            if (Blocked(vitals.transform.position)) return;
            if (PlayerParry.TryParry(transform.position + Vector3.up * 1.2f)) { GetParried(); return; }
            vitals.TakeDamage(move.damage);
            hitLanded = true;
            return;
        }
    }

    bool Blocked(Vector3 target)
    {
        Vector3 from = transform.position + Vector3.up;
        Vector3 to = target - from;
        int n = Physics.RaycastNonAlloc(from, to.normalized, rayHits, to.magnitude, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            if (rayHits[i].collider.GetComponentInParent<PlayerVitals>()) continue;
            var other = rayHits[i].collider.GetComponentInParent<Damageable>();
            if (other && other != damageable && !other.IsDead) return true;
        }
        return false;
    }

    // NavMesh enemies move through the agent (stays on the mesh); the training dummy moves its transform.
    void Move(Vector3 delta)
    {
        if (agent && agent.enabled && agent.isOnNavMesh) agent.Move(delta);
        else transform.position += delta;
    }

    Vector3 StrikeCenter() => transform.position + transform.forward * ((move != null ? move.reach : reach) * 0.6f);

    void FaceTarget(float sharpness)
    {
        Vector3 to = target.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-sharpness * Time.deltaTime));
    }

    void ApplyLean()
    {
        if (body) body.localRotation = Quaternion.Euler(lean, 0f, 0f);
    }

    void SetTell(float amount)
    {
        foreach (var r in renderers)
        {
            if (!r) continue;
            if (amount == 0f) { r.SetPropertyBlock(null); continue; }
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, amount < 0f ? cueColor : Color.Lerp(baseColor, tellColor, amount));
            block.SetColor(EmissionId, amount < 0f ? cueColor * 1.6f : tellColor * (amount * 0.35f));
            r.SetPropertyBlock(block);
        }
    }

    Vector3 GlintPoint()
    {
        if (hand) return hand.position;
        if (arm) return arm.bounds.center + transform.forward * 0.3f * transform.localScale.y;
        return transform.position + (Vector3.up * 1.3f + transform.forward * 0.6f) * transform.localScale.y;
    }

    static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(StrikeCenter(), move != null ? move.radius : radius);
    }
}
