using Unity.Cinemachine;
using UnityEngine;

// Air combo flow, after the Lift skill throws an enemy up:
// 1. The player leaps up with it automatically, landing next to it at body height.
// 2. In the air, light attacks use the air set (PlayerCombat asks InAir); each hit keeps both floating.
// 3. After hitsBeforeSlam air attacks, the next one (or heavy) is the slam: both drop, the enemy's
//    impact hurts everything around it.
[DefaultExecutionOrder(50)] // after PlayerMotor
[RequireComponent(typeof(PlayerMotor))]
public class AirCombo : MonoBehaviour
{
    [SerializeField] CinemachineImpulseSource impulse;

    [Header("Follow leap")]
    [Tooltip("Lands the player this much above the enemy's float height.")]
    [SerializeField] float heightOffset = 0.2f;
    [SerializeField] float maxPlanarSpeed = 12f;
    [Tooltip("Horizontal distance the leap closes to.")]
    [SerializeField] float stopDistance = 1.3f;

    [Header("Juggle")]
    [SerializeField] float hitHang = 0.4f;
    [SerializeField] int hitsBeforeSlam = 3;

    [Header("Slam")]
    [SerializeField] float playerSlamSpeed = 26f;
    [SerializeField] float enemySlamSpeed = 30f;
    [SerializeField] float slamDamage = 15f;
    [SerializeField] float slamRadius = 3f;

    enum State { None, Rising, Juggling, Slamming }

    // Player is up in an air combo: PlayerCombat switches to the air attacks.
    public bool InAir => state == State.Rising || state == State.Juggling;
    public bool NextIsSlam => airAttacks >= hitsBeforeSlam;

    PlayerMotor motor;
    Airborne target;
    State state;
    float stateTime;
    int airAttacks;

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
    }

    void OnEnable() => motor.Landed += OnLanded;
    void OnDisable() => motor.Landed -= OnLanded;

    public void OnLaunched(Airborne a)
    {
        target = a;
        Leap();
    }

    // PlayerCombat: an air attack started. Keeps the player up through the swing.
    public void OnAirAttack(float swingTime)
    {
        airAttacks++;
        motor.Hover(swingTime + 0.1f);
        if (state == State.Rising) Enter(State.Juggling);
    }

    // PlayerCombat: an air attack connected with this enemy.
    public void OnAirHit(Airborne a)
    {
        a.Juggle(hitHang);
        motor.Hover(hitHang);
    }

    // PlayerCombat: the slam attack's swing lands.
    public void Slam(Airborne a)
    {
        if (a) a.Slam(enemySlamSpeed, slamDamage, slamRadius);
        if (state == State.Slamming) return;
        motor.Slam(playerSlamSpeed);
        Enter(State.Slamming);
        CameraFeel.Kick(-2f);
    }

    void Update()
    {
        stateTime += Time.deltaTime;

        switch (state)
        {
            case State.Rising:
                MoveTowardTarget();
                if (target == null || transform.position.y >= target.TargetCenterY - 0.3f || motor.VerticalVelocity <= 0f)
                {
                    motor.Hover(hitHang);
                    if (target) target.Juggle(hitHang);
                    Enter(State.Juggling);
                }
                break;
            case State.Juggling:
                // Fell back down (combo dropped) without a slam.
                if (motor.IsGrounded && stateTime > 0.1f) Enter(State.None);
                break;
        }
    }

    void Leap()
    {
        float g = Mathf.Abs(motor.Profile.gravity);
        float h = Mathf.Max(1f, target.TargetCenterY + heightOffset - transform.position.y);
        motor.LaunchUp(Mathf.Sqrt(2f * g * h));
        airAttacks = 0;
        Enter(State.Rising);
        CameraFeel.Kick(1.5f);
    }

    void MoveTowardTarget()
    {
        if (target == null) return;
        Vector3 to = target.transform.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        if (dist > 0.01f) transform.rotation = Quaternion.LookRotation(to);
        if (dist <= stopDistance) return;
        float step = Mathf.Min(dist - stopDistance, maxPlanarSpeed * Time.deltaTime);
        motor.Nudge(to / dist * step);
    }

    void OnLanded()
    {
        if (state == State.Slamming)
        {
            // Heavy landing: freeze, shake, dust.
            HitStop.Do(0.08f);
            CameraFeel.Kick(-2.5f);
            if (impulse) impulse.GenerateImpulseWithVelocity(Vector3.down * 1.4f);
            HitFX.Spawn(transform.position + Vector3.up * 0.1f, Vector3.up, true);
        }
        if (state != State.Rising) Enter(State.None);
    }

    void Enter(State s)
    {
        state = s;
        stateTime = 0f;
        if (s == State.None) { airAttacks = 0; target = null; }
    }
}
