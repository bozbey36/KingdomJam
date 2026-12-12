using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// Lock-on. Toggle: middle mouse / Tab / R3.
// Locked: camera swings behind the player facing the target and moves a bit closer, the player strafes
// facing it, attacks go to it. Flick the mouse or right stick sideways to switch target.
// Target dies -> jumps to the next one; none left or too far -> unlocks.
// Toggle with nothing to lock -> camera snaps behind the player instead.
[DefaultExecutionOrder(100)] // after PlayerMotor moves, before Cinemachine reads the axes in LateUpdate
[RequireComponent(typeof(PlayerMotor))]
public class LockOn : MonoBehaviour
{
    [SerializeField] CinemachineOrbitalFollow orbit;
    [SerializeField] CinemachineInputAxisController lookInput;
    [SerializeField] Transform cameraTarget;
    [Tooltip("The camera looks at this. It follows cameraTarget, and slides toward the target while locked.")]
    [SerializeField] Transform lookPoint;
    [SerializeField] Transform marker;

    [Header("Targeting")]
    [SerializeField] float acquireRange = 15f;
    [SerializeField] float breakRange = 22f;
    [SerializeField] LayerMask targetMask = ~0;

    // Over-the-shoulder lock camera (Souls / Sekiro style): the camera sits behind the player but rotated
    // a little to one side, so the player never covers the target. It looks between the two and pulls
    // back far enough that the whole target (tall ones too) and the player fit in the frame.
    [Header("Camera")]
    [Tooltip("Blend speed between free and locked camera.")]
    [SerializeField] float cameraSharpness = 8f;
    [Tooltip("Spring lag (s): the camera trails the action a little instead of being glued to it.")]
    [SerializeField] float yawSmoothTime = 0.1f;
    [Tooltip("Yaw lag when right next to the target (direction swings fast there).")]
    [SerializeField] float closeYawSmoothTime = 0.2f;
    [SerializeField] float pitchSmoothTime = 0.2f;
    [SerializeField] float radiusSmoothTime = 0.3f;
    [Tooltip("Target switch: the focus glides from the old target to the new one over this time (eased).")]
    [SerializeField] float switchDuration = 0.2f;
    [Tooltip("Handheld noise amplitude while free / locked. Locked fights feel more alive.")]
    [SerializeField] CinemachineBasicMultiChannelPerlin noise;
    [SerializeField] float freeNoise = 0.06f;
    [SerializeField] float lockedNoise = 0.18f;
    [Tooltip("Orbit yaw offset that moves the camera off the player-target line (over the shoulder).")]
    [SerializeField] float shoulderAngle = 14f;
    [Tooltip("Pitch when the target is close / far. Close fights look more from above.")]
    [SerializeField] float closePitch = 18f;
    [SerializeField] float farPitch = 12f;
    [SerializeField] float closeDistance = 1.5f;
    [SerializeField] float farDistance = 8f;
    [SerializeField] float lockedRadius = 4.6f;
    [Tooltip("Fraction of the screen height the player + target may fill (lower = more breathing room).")]
    [SerializeField, Range(0.3f, 1f)] float frameFill = 0.7f;
    [Tooltip("How far the look point slides from the player toward the target (0-1).")]
    [SerializeField, Range(0f, 1f)] float lookBias = 0.5f;
    [SerializeField] float recenterTime = 0.6f;

    [Header("Switching")]
    [SerializeField] float mouseFlickPixels = 60f;
    [SerializeField] float stickFlick = 0.7f;
    [SerializeField] float switchCooldown = 0.25f;

    public Damageable Target { get; private set; }

    PlayerMotor motor;
    InputAction toggle, look;
    Camera mainCam;
    float blend; // 0 free, 1 locked, smoothed
    float freeRadius;
    Vector3 lastTargetPoint;
    float lockedRadiusNow;
    Collider targetCollider;
    Collider body;
    float shoulderSide = 1f;
    float yawVelocity, pitchVelocity, radiusVelocity;
    float yawSmooth = 0.1f;
    Vector3 switchFrom;
    float switchT = 1f;
    float recenterUntil = float.NegativeInfinity;
    float flickAccum;
    float lastSwitchTime = float.NegativeInfinity;
    bool stickCentered = true;
    bool lastLookWasMouse = true;
    float markerPop;
    readonly Collider[] overlap = new Collider[32];

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        body = GetComponent<CharacterController>();
        toggle = InputSystem.actions.FindAction("Player/LockOn", true);
        look = InputSystem.actions.FindAction("Player/Look", true);
        mainCam = Camera.main;
        freeRadius = orbit.Radius;
        if (marker) marker.gameObject.SetActive(false);
    }

    void Update()
    {
        if (toggle.WasPressedThisFrame())
        {
            if (Target) Release();
            else
            {
                var best = FindBest(null, 0, 90f);
                if (best) SetTarget(best);
                else recenterUntil = Time.time + recenterTime;
            }
        }

        if (Target)
        {
            bool tooFar = Flat(Target.transform.position - transform.position).magnitude > breakRange;
            if (Target.IsDead || tooFar)
            {
                var next = Target.IsDead ? FindBest(Target, 0, 180f) : null;
                if (next) SetTarget(next);
                else Release();
            }
        }
        if (Target) HandleSwitch();

        UpdateCamera();
        UpdateMarker();
    }

    void HandleSwitch()
    {
        Vector2 v = look.ReadValue<Vector2>();
        if (look.activeControl != null) lastLookWasMouse = look.activeControl.device is Pointer;

        int side = 0;
        if (lastLookWasMouse)
        {
            flickAccum = Mathf.Lerp(flickAccum, 0f, 1f - Mathf.Exp(-10f * Time.deltaTime)) + v.x;
            if (Mathf.Abs(flickAccum) > mouseFlickPixels) side = (int)Mathf.Sign(flickAccum);
        }
        else
        {
            if (stickCentered && Mathf.Abs(v.x) > stickFlick) { side = (int)Mathf.Sign(v.x); stickCentered = false; }
            if (Mathf.Abs(v.x) < 0.3f) stickCentered = true;
        }

        if (side == 0 || Time.time - lastSwitchTime < switchCooldown) return;
        flickAccum = 0f;
        var next = FindBest(Target, side, 180f);
        if (!next) return;
        SetTarget(next);
        lastSwitchTime = Time.time;
    }

    // side 0: closest to the camera's view direction. side +-1: next target to the right / left of the current one.
    Damageable FindBest(Damageable exclude, int side, float maxAngle)
    {
        int n = Physics.OverlapSphereNonAlloc(transform.position, acquireRange, overlap, targetMask, QueryTriggerInteraction.Ignore);
        Vector3 camFwd = Flat(mainCam.transform.forward).normalized;
        float currentAngle = Target ? Vector3.SignedAngle(camFwd, Flat(Target.transform.position - transform.position), Vector3.up) : 0f;

        Damageable best = null;
        float bestScore = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var d = overlap[i].GetComponentInParent<Damageable>();
            if (d == null || d.IsDead || d == exclude) continue;
            Vector3 to = Flat(d.transform.position - transform.position);
            float angle = Vector3.SignedAngle(camFwd, to, Vector3.up);
            float score;
            if (side == 0)
            {
                if (Mathf.Abs(angle) > maxAngle) continue;
                score = Mathf.Abs(angle) * 0.1f + to.magnitude; // centered first, then close
            }
            else
            {
                float delta = (angle - currentAngle) * side;
                if (delta <= 2f) continue;
                score = delta;
            }
            if (score < bestScore) { bestScore = score; best = d; }
        }
        return best;
    }

    void SetTarget(Damageable d)
    {
        // Fresh lock: stay on the shoulder side the camera is already on, so it never swings across.
        // Switching targets keeps the side.
        if (!Target)
        {
            Vector3 to = Flat(d.transform.position - transform.position);
            float targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            shoulderSide = Mathf.DeltaAngle(targetYaw, orbit.HorizontalAxis.Value) >= 0f ? 1f : -1f;
            lockedRadiusNow = orbit.Radius;
            lastTargetPoint = d.transform.position;
            radiusVelocity = 0f;
            switchT = 1f;
        }
        else
        {
            // Switch: glide the focus from where it is now, stored relative to the player so the glide
            // swings around the player instead of cutting through them.
            switchFrom = lastTargetPoint - transform.position;
            switchT = 0f;
        }
        targetCollider = d.GetComponentInChildren<Collider>();
        Target = d;
        motor.FaceTarget = d.transform;
        lookInput.enabled = false;
        markerPop = 1f;
        if (marker) marker.gameObject.SetActive(true);
    }

    void Release()
    {
        Target = null;
        motor.FaceTarget = null;
        lookInput.enabled = true;
        if (marker) marker.gameObject.SetActive(false);
    }

    void UpdateCamera()
    {
        float k = 1f - Mathf.Exp(-cameraSharpness * Time.deltaTime);
        blend = Mathf.Lerp(blend, Target ? 1f : 0f, k);

        if (noise) noise.AmplitudeGain = Mathf.Lerp(freeNoise, lockedNoise, blend);

        float? yaw = null;
        if (Target)
        {
            Bounds t = TargetBounds();
            // Focus point: eases from the previous target to the new one after a switch.
            switchT = Mathf.Min(1f, switchT + Time.deltaTime / Mathf.Max(0.01f, switchDuration));
            lastTargetPoint = switchT < 1f ? GlideAroundPlayer(t.center, Mathf.SmoothStep(0f, 1f, switchT)) : t.center;
            Vector3 to = Flat(lastTargetPoint - transform.position);
            float dist = to.magnitude;

            // Over the shoulder: aim the orbit a few degrees off the line to the target.
            // Up close the direction swings fast, so the camera follows more lazily instead of freezing.
            if (dist > 0.2f)
            {
                yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + shoulderSide * shoulderAngle;
                yawSmooth = Mathf.Lerp(closeYawSmoothTime, yawSmoothTime, Mathf.InverseLerp(0.6f, 2f, dist));
            }

            float pitch = Mathf.Lerp(closePitch, farPitch, Mathf.InverseLerp(closeDistance, farDistance, dist));
            orbit.VerticalAxis.Value = Mathf.SmoothDamp(orbit.VerticalAxis.Value, pitch, ref pitchVelocity, pitchSmoothTime);

            // Pull back until player and target both fit vertically (big enemies push the camera out).
            Bounds p = body.bounds;
            float extent = Mathf.Max(t.max.y, p.max.y) - Mathf.Min(t.min.y, p.min.y);
            float halfFov = mainCam.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float needed = extent * 0.5f / (Mathf.Tan(halfFov) * frameFill) - dist * lookBias;
            lockedRadiusNow = Mathf.SmoothDamp(lockedRadiusNow, Mathf.Max(lockedRadius * transform.localScale.y, needed), ref radiusVelocity, radiusSmoothTime);
        }
        else if (Time.time < recenterUntil) yaw = transform.eulerAngles.y;

        if (yaw.HasValue)
            orbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, Mathf.SmoothDampAngle(orbit.HorizontalAxis.Value, yaw.Value, ref yawVelocity, yawSmooth));
        else yawVelocity = 0f;

        orbit.Radius = Mathf.Lerp(freeRadius * transform.localScale.y, lockedRadiusNow, blend);
        Vector3 biased = Vector3.Lerp(cameraTarget.position, lastTargetPoint, lookBias);
        lookPoint.position = Vector3.Lerp(cameraTarget.position, biased, blend);
    }

    // Polar interpolation around the player: angle and distance blend separately, so the focus point
    // never passes through (or right next to) the player, where the yaw would flip.
    Vector3 GlideAroundPlayer(Vector3 goalPoint, float s)
    {
        Vector3 goal = goalPoint - transform.position;
        Vector3 fromFlat = Flat(switchFrom), goalFlat = Flat(goal);
        if (fromFlat.sqrMagnitude < 0.01f || goalFlat.sqrMagnitude < 0.01f) return goalPoint;
        float angle = Vector3.SignedAngle(fromFlat, goalFlat, Vector3.up) * s;
        Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * fromFlat.normalized;
        float dist = Mathf.Lerp(fromFlat.magnitude, goalFlat.magnitude, s);
        float y = Mathf.Lerp(switchFrom.y, goal.y, s);
        return transform.position + dir * dist + Vector3.up * y;
    }

    Bounds TargetBounds()
    {
        if (targetCollider) return targetCollider.bounds;
        return new Bounds(Target.transform.position, new Vector3(1f, 2f, 1f));
    }

    void UpdateMarker()
    {
        if (!marker || !Target) return;
        markerPop = Mathf.Lerp(markerPop, 0f, 1f - Mathf.Exp(-12f * Time.deltaTime));
        Bounds b = TargetBounds();
        Vector3 top = new Vector3(b.center.x, b.max.y, b.center.z);
        marker.position = top + Vector3.up * (0.5f + Mathf.Sin(Time.time * 4f) * 0.08f);
        marker.rotation = Quaternion.Euler(45f, Time.time * 180f, 45f);
        marker.localScale = Vector3.one * (0.25f * (1f + markerPop * 1.2f));
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
