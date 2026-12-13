using UnityEngine;
using UnityEngine.InputSystem;

// Third-person movement. Switches between two MovementProfiles depending on whether the spirit is bonded.
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [SerializeField] MovementProfile spiritProfile;
    [SerializeField] MovementProfile spiritlessProfile;
    [SerializeField] Transform cameraTransform;

    const float WallJumpWindow = 0.2f;

    public bool HasSpirit { get; private set; } = true;
    public bool IsDashing => dashTimer > 0f;
    public MovementProfile Profile => HasSpirit ? spiritProfile : spiritlessProfile;
    public Vector3 Velocity => moveVelocity;
    Vector3 moveVelocity;
    // Camera-relative stick/WASD direction, recorded even while movement is locked (combat aims with it).
    public Vector3 MoveInput { get; private set; }
    // Set by combat during attacks: no walking, turning or jumping; dash still works (dash-cancel).
    public bool MovementLocked { get; set; }
    // Run speed multiplier (spin skill walks slower).
    public float SpeedScale { get; set; } = 1f;
    // Shop upgrades.
    public float DashRechargeScale { get; set; } = 1f;
    public float SpiritlessSpeedBonus { get; set; }
    // Set by lock-on: the player keeps facing this while moving.
    public Transform FaceTarget { get; set; }
    public event System.Action DashStarted;
    public bool Scripted { get; set; }
    public Vector3 ScriptedMove { get; set; }

    public void Nudge(Vector3 delta)
    {
        controller.Move(delta);
        moveVelocity = controller.velocity;
    }
    public bool IsGrounded => controller.isGrounded;
    public bool IsPushing => Time.time - lastPushTime < 0.15f;
    float lastPushTime = float.NegativeInfinity;
    public bool LooksGrounded => controller.isGrounded || (verticalVelocity <= 0f && (Time.time - lastGroundedTime < 0.15f || GroundWithin(1.2f)));
    public float VerticalVelocity => verticalVelocity;
    public event System.Action Landed;
    public enum JumpKind { Ground, Wall, Air }
    // Animation / feel: a jump just happened.
    public event System.Action<JumpKind> Jumped;

    // Air combo hooks.
    public void LaunchUp(float velocity)
    {
        verticalVelocity = velocity;
        hoverUntil = 0f;
        lastGroundedTime = float.NegativeInfinity;
    }
    // No gravity for a moment (air hits keep the player up next to the juggled enemy).
    public void Hover(float seconds) => hoverUntil = Mathf.Max(hoverUntil, Time.time + seconds);
    public void Slam(float speed)
    {
        hoverUntil = 0f;
        verticalVelocity = -speed;
    }

    CharacterController controller;
    InputAction move, jump, dash;
    Vector3 planarVelocity;
    float verticalVelocity;
    int airJumpsLeft;
    int dashCharges;
    float dashRechargeTimer, dashTimer;
    Vector3 dashDirection;
    Vector3 wallNormal;
    Vector3 lastWallJumpNormal;
    float wallContactTime = float.NegativeInfinity;
    float lastGroundedTime = float.NegativeInfinity;
    float lastJumpPressedTime = float.NegativeInfinity;
    float hoverUntil;
    bool wasGrounded = true;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        move = InputSystem.actions.FindAction("Player/Move", true);
        jump = InputSystem.actions.FindAction("Player/Jump", true);
        dash = InputSystem.actions.FindAction("Player/Sprint", true);
        dashCharges = Profile.dashCharges;
    }

    public void SetSpirit(bool hasSpirit)
    {
        HasSpirit = hasSpirit;
        dashCharges = Profile.dashCharges;
    }

    void Update()
    {
        var p = Profile;
        float s = transform.localScale.y;
        bool grounded = controller.isGrounded;
        if (grounded && !wasGrounded) Landed?.Invoke();
        wasGrounded = grounded;
        if (grounded)
        {
            lastGroundedTime = Time.time;
            airJumpsLeft = p.airJumps;
            lastWallJumpNormal = Vector3.zero;
            if (verticalVelocity < 0f) verticalVelocity = -2f;
        }
        if (jump.WasPressedThisFrame() && !MovementLocked && !Scripted) lastJumpPressedTime = Time.time;

        RechargeDash(p);
        Vector3 input = Scripted ? ScriptedMove : CameraRelative(move.ReadValue<Vector2>());
        MoveInput = input;

        if (!Scripted && dash.WasPressedThisFrame() && dashCharges > 0 && !IsDashing) StartDash(p, input);

        if (IsDashing)
        {
            dashTimer -= Time.deltaTime;
            controller.Move(dashDirection * (p.dashDistance * s / p.dashDuration * Time.deltaTime));
            moveVelocity = controller.velocity;
            return;
        }

        if (MovementLocked) input = Vector3.zero;
        planarVelocity = Vector3.MoveTowards(planarVelocity, input * (p.runSpeed * s * SpeedScale * (HasSpirit ? 1f : 1f + SpiritlessSpeedBonus)), p.acceleration * s * Time.deltaTime);
        // Locked on: strafe while facing the target. Otherwise face the move direction.
        Vector3 face = input;
        if (FaceTarget != null && !MovementLocked)
        {
            face = FaceTarget.position - transform.position;
            face.y = 0f;
        }
        if (face.sqrMagnitude > 0.01f)
        {
            var goal = Quaternion.LookRotation(face);
            float step = Mathf.Min(Quaternion.Angle(transform.rotation, goal) * (1f - Mathf.Exp(-p.turnSharpness * Time.deltaTime)), p.turnSpeed * Time.deltaTime);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, step);
        }

        // Jump buffer: a press shortly before landing still counts.
        if (Time.time - lastJumpPressedTime <= p.jumpBuffer && TryJump(p))
            lastJumpPressedTime = float.NegativeInfinity;

        // Variable jump height: releasing early cuts the rise.
        if (jump.WasReleasedThisFrame() && verticalVelocity > 0f) verticalVelocity *= p.jumpCutMultiplier;

        float gravity = (verticalVelocity < 0f ? p.gravity * p.fallGravityMultiplier : p.gravity) * s;
        if (Time.time < hoverUntil && !grounded)
            verticalVelocity = Mathf.MoveTowards(verticalVelocity, 0f, 30f * Time.deltaTime); // brake into a float
        else
            verticalVelocity += gravity * Time.deltaTime;
        controller.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        moveVelocity = controller.velocity;
        if (Time.time - lastGroundedTime < 0.1f && verticalVelocity <= 0f && !controller.isGrounded) SnapToGround(s);
    }

    bool GroundWithin(float distance)
    {
        float s = transform.localScale.y;
        float r = controller.radius * s;
        float half = Mathf.Max(0f, controller.height * 0.5f * s - r);
        Vector3 center = transform.TransformPoint(controller.center);
        return Physics.SphereCast(center, r * 0.95f, Vector3.down, out RaycastHit hit, half + distance * s, ~(1 << 2), QueryTriggerInteraction.Ignore)
            && hit.normal.y >= 0.3f;
    }

    void SnapToGround(float s)
    {
        float r = controller.radius * s;
        float half = Mathf.Max(0f, controller.height * 0.5f * s - r);
        Vector3 center = transform.TransformPoint(controller.center);
        float reach = planarVelocity.magnitude * Time.deltaTime * 1.5f + controller.stepOffset * s + 0.3f * s;
        if (!Physics.SphereCast(center, r * 0.95f, Vector3.down, out RaycastHit hit, half + reach, ~(1 << 2), QueryTriggerInteraction.Ignore)) return;
        if (hit.normal.y < Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad)) return;
        controller.Move(Vector3.down * (hit.distance - half + controller.skinWidth));
    }

    bool TryJump(MovementProfile p)
    {
        float jumpVelocity = Mathf.Sqrt(2f * p.jumpHeight * -p.gravity) * transform.localScale.y;
        // Coyote time: the ground jump stays available briefly after leaving a ledge.
        if (Time.time - lastGroundedTime <= p.coyoteTime)
        {
            verticalVelocity = jumpVelocity;
            lastGroundedTime = float.NegativeInfinity;
            Jumped?.Invoke(JumpKind.Ground);
            return true;
        }
        if (p.wallJump && Time.time - wallContactTime < WallJumpWindow && Vector3.Dot(wallNormal, lastWallJumpNormal) < 0.7f)
        {
            verticalVelocity = jumpVelocity;
            planarVelocity = wallNormal * p.wallJumpPush * transform.localScale.y;
            lastWallJumpNormal = wallNormal;
            wallContactTime = float.NegativeInfinity;
            Jumped?.Invoke(JumpKind.Wall);
            return true;
        }
        if (airJumpsLeft > 0)
        {
            airJumpsLeft--;
            verticalVelocity = jumpVelocity;
            Jumped?.Invoke(JumpKind.Air);
            return true;
        }
        return false;
    }

    void StartDash(MovementProfile p, Vector3 input)
    {
        dashCharges--;
        dashTimer = p.dashDuration;
        dashDirection = input.sqrMagnitude > 0.01f ? input.normalized : transform.forward;
        transform.rotation = Quaternion.LookRotation(dashDirection);
        verticalVelocity = 0f;
        DashStarted?.Invoke();
    }

    // Respawn: move without carrying any speed over.
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;
        planarVelocity = Vector3.zero;
        verticalVelocity = 0f;
        dashTimer = 0f;
    }

    // Perfect dodge reward: the dash comes back immediately.
    public void RefundDash() => dashCharges = Mathf.Min(dashCharges + 1, Profile.dashCharges);

    void RechargeDash(MovementProfile p)
    {
        if (dashCharges >= p.dashCharges)
        {
            dashRechargeTimer = 0f;
            return;
        }
        dashRechargeTimer += Time.deltaTime;
        if (dashRechargeTimer >= p.dashRecharge * DashRechargeScale)
        {
            dashRechargeTimer = 0f;
            dashCharges++;
        }
    }

    Vector3 CameraRelative(Vector2 v)
    {
        if (cameraTransform == null) return new Vector3(v.x, 0f, v.y);
        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        return Vector3.ClampMagnitude(forward * v.y + right * v.x, 1f);
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Walking into a pushable block pushes it (only while actually moving toward it).
        var pushable = hit.collider.GetComponentInParent<Pushable>();
        if (pushable && MoveInput.sqrMagnitude > 0.1f && Vector3.Dot(MoveInput, -hit.normal) > 0.5f)
        {
            pushable.Push(MoveInput);
            lastPushTime = Time.time;
        }

        if (controller.isGrounded || Mathf.Abs(hit.normal.y) > 0.3f) return;
        wallNormal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
        wallContactTime = Time.time;
    }
}
