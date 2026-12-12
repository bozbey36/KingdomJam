using UnityEngine;

// A heavy block the player pushes by walking into it. Moves only along the dominant axis (readable puzzles).
// Feel: weight — it takes a moment of leaning on it before it budges, then slides at a steady pace
// and stops fast when you let go.
[RequireComponent(typeof(Rigidbody))]
public class Pushable : MonoBehaviour
{
    [SerializeField] float pushSpeed = 2.2f;
    [Tooltip("Seconds of continuous pushing before the block starts to move.")]
    [SerializeField] float breakaway = 0.18f;

    Rigidbody rb;
    float pushingSince = float.NegativeInfinity;
    float lastPushTime = float.NegativeInfinity;
    Vector3 pushDir;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearDamping = 6f;
    }

    // Called by PlayerMotor every frame it walks into the block.
    public void Push(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) return;
        Vector3 axis = Mathf.Abs(direction.x) > Mathf.Abs(direction.z) ? new Vector3(Mathf.Sign(direction.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(direction.z));
        if (Time.time - lastPushTime > 0.1f || axis != pushDir) pushingSince = Time.time;
        pushDir = axis;
        lastPushTime = Time.time;
    }

    void FixedUpdate()
    {
        bool pushing = Time.time - lastPushTime < 0.1f && Time.time - pushingSince >= breakaway;
        Vector3 v = rb.linearVelocity;
        Vector3 planar = pushing ? pushDir * pushSpeed : Vector3.zero;
        rb.linearVelocity = new Vector3(planar.x, v.y, planar.z);
    }
}
