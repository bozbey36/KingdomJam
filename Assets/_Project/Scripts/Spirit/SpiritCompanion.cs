using UnityEngine;

// The spirit: stays with the player while bonded, flees to a sanctuary when the bond breaks,
// waits there, and flies back when the bond is restored.
// While bonded it reacts to what the player does instead of circling blindly:
// - Idle: hovers at the right shoulder, drifting; after a few calm seconds it wanders lazily around the player.
// - Moving: trails behind, further back the faster the player goes, weaving a little.
// - Dash: shoots ahead along the dash, the player rushes after it.
// - Fighting (attacking, or locked on): guards the left shoulder facing the enemy and darts forward with each swing.
// - Shield hit: flinches in behind the player's back. Low shield: stays close and trembles.
// It stretches along its flight and squashes back when it stops, so its motion reads as alive.
public class SpiritCompanion : MonoBehaviour
{
    [SerializeField] PlayerVitals player;
    [SerializeField] Vector3 orbitCenterOffset = new Vector3(0f, 1.2f, 0f);
    [SerializeField] float orbitRadiusFull = 1.3f;
    [SerializeField] float orbitRadiusLow = 0.6f;
    [Tooltip("Seconds to catch up with where it wants to be; smaller = snappier.")]
    [SerializeField] float followTime = 0.22f;
    [SerializeField] float lowShieldJitter = 0.08f;
    [Tooltip("Calm seconds before it starts wandering around the player.")]
    [SerializeField] float wanderAfter = 4f;
    [Tooltip("Seconds after the last swing that still count as fighting.")]
    [SerializeField] float combatLinger = 2f;

    [Header("Glow")]
    [SerializeField] Light glow;
    [SerializeField] float glowFull = 3f;
    [SerializeField] float glowLow = 0.5f;

    [Header("Flight")]
    [SerializeField] float flightSpeed = 25f;
    [SerializeField] float fleeArcHeight = 8f;
    [SerializeField] TrailRenderer trail;
    [SerializeField] float trailFadeTime = 0.5f;
    [SerializeField] float fleeTrailHold = 3f;

    [Header("Walking")]
    [SerializeField] float walkHalfHeight = 0.35f;
    [SerializeField] float walkSideDistance = 1.1f;
    [SerializeField] float airGrace = 0.6f;

    public bool Walking { get; private set; }

    enum State { Orbiting, Fleeing, Waiting, Returning, Acting }

    State state;
    float glowBoost;
    float denyUntil = float.NegativeInfinity;
    Vector3 actPoint;
    float actT, actDuration;
    Sanctuary sanctuary;
    Vector3 fleeStart, fleeEnd;
    float fleeT, fleeDuration;

    PlayerMotor motor;
    PlayerCombat combat;
    LockOn lockOn;
    Vector3 followVelocity, lastPosition, baseScale, attackDir;
    float lastAttackTime = float.NegativeInfinity, flinchUntil, calmTime, wanderAngle;
    CharacterController body;
    Camera cam;
    Vector3 faceDir;
    float groundY, lastGroundedTime;
    bool wantWalk;
    float trailBaseTime, trailFadeFrom;
    bool trailWasOn;

    void Awake()
    {
        body = player.GetComponent<CharacterController>();
        if (trail) trailBaseTime = trail.time;
        cam = Camera.main;
        motor = player.GetComponent<PlayerMotor>();
        combat = player.GetComponent<PlayerCombat>();
        lockOn = player.GetComponent<LockOn>();
        baseScale = transform.localScale;
        lastPosition = transform.position;
    }

    void OnEnable()
    {
        trailWasOn = true;
        player.BondBroken += Flee;
        player.BondRestored += Return;
        player.Damaged += OnPlayerDamaged;
        combat.AttackStarted += OnPlayerAttack;
    }

    void OnDisable()
    {
        player.BondBroken -= Flee;
        player.BondRestored -= Return;
        player.Damaged -= OnPlayerDamaged;
        combat.AttackStarted -= OnPlayerAttack;
    }

    void OnPlayerDamaged(float amount, bool shieldHit)
    {
        if (shieldHit) flinchUntil = Time.time + 0.35f;
    }

    void OnPlayerAttack(string key, float swing, float recovery)
    {
        lastAttackTime = Time.time;
        attackDir = Flat(player.transform.forward);
    }

    // Stretch along the flight direction, squash back at rest (volume kept roughly the same).
    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt < 0.0001f) return; // hitstop: hold the pose
        Vector3 v = (transform.position - lastPosition) / dt;
        lastPosition = transform.position;
        Vector3 look = new Vector3(v.x, Walking ? 0f : v.y * 0.3f, v.z);
        float stretch = Walking ? 1f : 1f + Mathf.Min(v.magnitude * 0.04f, 0.6f);
        if (look.sqrMagnitude > 0.25f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-12f * dt));
        else if (state == State.Orbiting && faceDir.sqrMagnitude > 0f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(faceDir), 1f - Mathf.Exp(-5f * dt));
        float side = 1f / Mathf.Sqrt(stretch);
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.Scale(baseScale, new Vector3(side, side, stretch)), 1f - Mathf.Exp(-15f * dt));
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

    void Start() => SetTrail(false);

    void Update()
    {
        if (state != State.Orbiting) Walking = false;
        switch (state)
        {
            case State.Orbiting: Orbit(); break;
            case State.Fleeing: FlyToSanctuary(); break;
            case State.Waiting: Hover(fleeEnd); break;
            case State.Returning: FlyBack(); break;
            case State.Acting: Act(); break;
        }
        glowBoost = Mathf.Lerp(glowBoost, 0f, 1f - Mathf.Exp(-6f * Time.deltaTime));
        FadeTrail();
    }

    // Skill visuals. The spirit is the one doing the skills, so it should be seen doing them.

    // Dart out to a point and back (pull: grab the enemy).
    public void Perform(Vector3 point, float duration)
    {
        if (state != State.Orbiting) return;
        actPoint = point;
        actT = 0f;
        actDuration = Mathf.Max(0.05f, duration);
        state = State.Acting;
        SetTrail(true);
        Flare(3f);
    }

    // Short glow burst.
    public void Flare(float amount) => glowBoost = Mathf.Max(glowBoost, amount);

    // Not enough energy / on cooldown: the spirit shakes "no".
    public void Deny() => denyUntil = Time.time + 0.25f;

    void Act()
    {
        actT += Time.deltaTime / actDuration;
        Vector3 home = player.transform.position + orbitCenterOffset;
        // Out fast in the first 40%, back over the rest.
        float t = actT < 0.4f ? Mathf.Sin(actT / 0.4f * Mathf.PI * 0.5f) : 1f - Mathf.SmoothStep(0f, 1f, (actT - 0.4f) / 0.6f);
        transform.position = Vector3.Lerp(home, actPoint, t);
        if (glow) glow.intensity = glowFull + glowBoost;
        if (actT < 1f) return;
        state = State.Orbiting;
        followVelocity = Vector3.zero;
        SetTrail(false);
    }

    void Orbit()
    {
        float shieldRatio = player.MaxShield > 0f ? player.Shield / player.MaxShield : 0f;
        float smoothTime = followTime;
        Vector3 desired = Desired(shieldRatio, ref smoothTime);
        desired = player.transform.position + (desired - player.transform.position) * player.transform.localScale.y;
        Walking = wantWalk && Ground(ref desired);

        float jitter = Mathf.InverseLerp(0.3f, 0f, shieldRatio) * lowShieldJitter;
        if (Time.time < denyUntil) jitter += 0.12f;
        desired += Random.insideUnitSphere * jitter;

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref followVelocity, smoothTime);
        if (glow) glow.intensity = Mathf.Lerp(glowLow, glowFull, shieldRatio) + glowBoost;
    }

    bool Ground(ref Vector3 desired)
    {
        Vector3 root = player.transform.position;
        Vector3 side = desired - root;
        side.y = 0f;
        float scale = player.transform.localScale.y;
        float min = walkSideDistance * scale;
        side = side.sqrMagnitude < 0.01f ? player.transform.right * min : side.normalized * Mathf.Max(side.magnitude * 1.4f, min);
        float feet = body ? body.bounds.min.y : root.y;
        Vector3 probe = root + side;
        probe.y = feet + 1.2f * scale;
        if (!Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 2.6f * scale, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (Mathf.Abs(hit.point.y - feet) > 1.2f * scale) return false;
        groundY = hit.point.y;
        desired = new Vector3(probe.x, groundY + walkHalfHeight * scale, probe.z);
        return true;
    }

    // Where the spirit wants to be this frame, from what the player is doing (see the header).
    Vector3 Desired(float shieldRatio, ref float smoothTime)
    {
        Transform p = player.transform;
        Vector3 root = p.position;
        Vector3 vel = motor.Velocity;
        vel.y = 0f;
        float speed = vel.magnitude;
        float reach = Mathf.Lerp(orbitRadiusLow / orbitRadiusFull, 1f, shieldRatio); // low shield: hugs the player
        float bob = Mathf.Sin(Time.time * 2f) * 0.12f;

        var target = lockOn ? lockOn.Target : null;
        bool lockedOn = target && !target.IsDead;
        bool fighting = lockedOn || combat.IsAttacking || Time.time - lastAttackTime < combatLinger;
        bool calm = !fighting && speed < 0.5f && motor.IsGrounded;
        calmTime = calm ? calmTime + Time.deltaTime : 0f;
        if (motor.IsGrounded) lastGroundedTime = Time.time;
        wantWalk = !fighting && !motor.IsDashing && Time.time >= flinchUntil && Time.time - lastGroundedTime < airGrace;
        Vector3 toCam = cam ? Flat(cam.transform.position - transform.position) : -Flat(p.forward);
        faceDir = fighting ? (lockedOn ? Flat(target.transform.position - root) : Flat(p.forward)) : Flat(Vector3.Slerp(Flat(p.forward), toCam, 0.55f));

        if (Time.time < flinchUntil)
        {
            smoothTime = 0.06f;
            return root + Vector3.up * 1.3f - Flat(p.forward) * 0.45f;
        }

        if (motor.IsDashing && speed > 0.5f)
        {
            smoothTime = 0.05f;
            return root + Vector3.up * 1f + vel / speed * 2.2f;
        }

        if (fighting)
        {
            Vector3 toward = lockedOn ? Flat(target.transform.position - root) : attackDir.sqrMagnitude > 0f ? attackDir : Flat(p.forward);
            Vector3 right = Vector3.Cross(Vector3.up, toward);
            // A quick dart toward the enemy with each swing, back over a quarter second.
            float dart = Mathf.Clamp01(1f - (Time.time - lastAttackTime) / 0.25f);
            if (dart > 0f) smoothTime = 0.07f;
            return root + Vector3.up * (1.5f + bob) - right * 0.8f * reach + toward * (0.3f + 0.9f * dart);
        }

        if (speed > 0.5f)
        {
            Vector3 back = -vel / speed;
            Vector3 side = Vector3.Cross(Vector3.up, back);
            float trailDistance = (0.8f + Mathf.Min(speed, 10f) * 0.12f) * reach;
            return root + Vector3.up * (1.5f + bob) + back * trailDistance + side * Mathf.Sin(Time.time * 2.5f) * 0.35f;
        }

        // Idle: the right shoulder, drifting. Calm long enough: a lazy circle around the player.
        Vector3 shoulder = root + Vector3.up * (1.65f + bob) + (p.right * 0.6f - p.forward * 0.2f) * reach
                           + new Vector3(Mathf.PerlinNoise(Time.time * 0.4f, 0f) - 0.5f, 0f, Mathf.PerlinNoise(0f, Time.time * 0.4f) - 0.5f) * 0.3f;
        float wander = Mathf.SmoothStep(0f, 1f, (calmTime - wanderAfter) / 1.5f);
        if (wander <= 0f)
        {
            Vector3 fromRoot = transform.position - root;
            wanderAngle = Mathf.Atan2(fromRoot.z, fromRoot.x) * Mathf.Rad2Deg; // the circle starts where it is
            return shoulder;
        }
        wanderAngle += 45f * Time.deltaTime;
        float rad = wanderAngle * Mathf.Deg2Rad;
        Vector3 circle = root + Vector3.up * (1.4f + Mathf.Sin(Time.time * 0.9f) * 0.3f)
                         + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * orbitRadiusFull * 0.9f * reach;
        return Vector3.Lerp(shoulder, circle, wander);
    }

    void Flee()
    {
        sanctuary = Sanctuary.FindFor(transform.position);
        fleeStart = transform.position;
        fleeEnd = sanctuary ? sanctuary.SpiritAnchor.position : transform.position + Vector3.up * 4f;
        fleeDuration = Mathf.Max(0.5f, Vector3.Distance(fleeStart, fleeEnd) / flightSpeed);
        fleeT = 0f;
        state = State.Fleeing;
        SetTrail(true);
        if (glow) glow.intensity = glowFull;
    }

    void FlyToSanctuary()
    {
        fleeT += Time.deltaTime / fleeDuration;
        float t = Mathf.Clamp01(fleeT);
        transform.position = Vector3.Lerp(fleeStart, fleeEnd, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * fleeArcHeight);
        if (t < 1f) return;

        state = State.Waiting;
        // The trail stays visible a while so the player can follow it; TrailRenderer.time sets how long.
        SetTrail(false);
        if (sanctuary) sanctuary.Occupy(this);
    }

    void Hover(Vector3 anchor)
    {
        transform.position = anchor + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.2f);
    }

    void Return()
    {
        if (sanctuary) sanctuary.Occupy(null);
        sanctuary = null;
        state = State.Returning;
        SetTrail(true);
    }

    void FlyBack()
    {
        Vector3 target = player.transform.position + orbitCenterOffset;
        transform.position = Vector3.MoveTowards(transform.position, target, flightSpeed * Time.deltaTime);
        if (Vector3.Distance(transform.position, target) > orbitRadiusFull) return;
        state = State.Orbiting;
        followVelocity = Vector3.zero;
        SetTrail(false);
    }

    void SetTrail(bool emitting)
    {
        if (trail) trail.emitting = emitting;
    }

    void FadeTrail()
    {
        if (!trail) return;
        if (trail.emitting)
        {
            trailWasOn = true;
            trail.time = trailBaseTime;
            return;
        }
        if (trailWasOn)
        {
            trailWasOn = false;
            trailFadeFrom = Time.time + (state == State.Waiting ? fleeTrailHold : 0f);
        }
        if (Time.time < trailFadeFrom || trail.time <= 0f) return;
        trail.time = Mathf.MoveTowards(trail.time, 0f, trailBaseTime * Time.deltaTime / trailFadeTime);
        if (trail.time <= 0f) trail.Clear();
    }
}
