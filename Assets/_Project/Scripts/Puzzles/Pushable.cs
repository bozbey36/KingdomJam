using System.Collections.Generic;
using UnityEngine;

// A heavy block the player pushes by walking into it. With a rail end set, it rides a rail from its start
// through the optional bend points to that end, so it can never get stuck in a tight level.
// Feel: weight — it takes a moment of leaning on it before it budges, then rolls at a steady pace,
// glides a little when you let go and clacks over every rail joint.
[RequireComponent(typeof(Rigidbody))]
public class Pushable : MonoBehaviour
{
    [SerializeField] float pushSpeed = 2.2f;
    [Tooltip("Seconds of continuous pushing before the block starts to move.")]
    [SerializeField] float breakaway = 0.18f;
    [Tooltip("Optional: the block rides the rail from its start through the bends to this point.")]
    [SerializeField] Transform railEnd;
    [Tooltip("Points the rail curves through, in order, between the start and the rail end.")]
    [SerializeField] Transform[] bends;
    [Tooltip("Editor only: straight rail added behind the start when the rail mesh is rebuilt.")]
    [SerializeField] float railStartExtra = 1.5f;
    [Tooltip("Editor only: straight rail added past the rail end when the rail mesh is rebuilt.")]
    [SerializeField] float railEndExtra = 1.5f;
    [Tooltip("Editor only: size of the rail pieces when the rail mesh is rebuilt.")]
    [SerializeField] float railScale = 1f;
    [Tooltip("Editor only: rail height relative to the cart pivot when the rail mesh is rebuilt.")]
    [SerializeField] float railFloorOffset = -0.3f;
    [SerializeField] ParticleSystem dust;
    [SerializeField] float scrapeInterval = 0.3f;
    [SerializeField] float acceleration = 5f;
    [SerializeField] float glideDeceleration = 4f;
    [Tooltip("Child that rocks and bumps while riding the rail (meshes only, no colliders).")]
    [SerializeField] Transform visual;
    [SerializeField] float jointSpacing = 1.5f;
    [SerializeField] float rockAngle = 1.6f;
    [Tooltip("Wheels that spin around their local X axis as the cart rolls.")]
    [SerializeField] Transform[] wheels;
    [SerializeField] float wheelRadius = 0.185f;

    Rigidbody rb;
    float pushingSince = float.NegativeInfinity;
    float lastPushTime = float.NegativeInfinity;
    Vector3 pushDir;
    float pushSign;
    Vector3 home;
    readonly List<Vector3> path = new List<Vector3>();
    readonly List<float> pathDist = new List<float>();
    float railLength, s;
    Quaternion rotOffset;
    float nextScrape;
    bool atEnd;
    float speed;
    float lastJoint;
    float bump, bumpVelocity;
    Vector3 visualBase;
    Quaternion visualRot;
    Quaternion[] wheelRot;
    float rolled;
    Collider body;

    public bool Moving { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints |= RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearDamping = 6f;
        home = rb.position;
        if (railEnd) BuildRail();
        if (visual)
        {
            visualBase = visual.localPosition;
            visualRot = visual.localRotation;
        }
        if (wheels != null)
        {
            wheelRot = new Quaternion[wheels.Length];
            for (int i = 0; i < wheels.Length; i++) wheelRot[i] = wheels[i].localRotation;
        }
        if (dust) dust.Stop();
    }

    void BuildRail()
    {
        var pts = new List<Vector3> { home };
        if (bends != null)
            foreach (var b in bends)
                if (b) pts.Add(new Vector3(b.position.x, home.y, b.position.z));
        pts.Add(new Vector3(railEnd.position.x, home.y, railEnd.position.z));
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.1f));
            for (int k = (i == 0 ? 0 : 1); k <= steps; k++)
            {
                float t = k / (float)steps;
                path.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t));
            }
        }
        pathDist.Add(0f);
        for (int i = 1; i < path.Count; i++) pathDist.Add(pathDist[i - 1] + Vector3.Distance(path[i - 1], path[i]));
        railLength = pathDist[pathDist.Count - 1];
        rb.isKinematic = true;
        rb.constraints = RigidbodyConstraints.None;
        rotOffset = Quaternion.Inverse(Quaternion.LookRotation(Tangent(0f))) * rb.rotation;
    }

    int Segment(float d)
    {
        int i = 1;
        while (i < path.Count - 1 && pathDist[i] < d) i++;
        return i;
    }

    Vector3 PointAt(float d)
    {
        int i = Segment(d);
        float len = pathDist[i] - pathDist[i - 1];
        return Vector3.Lerp(path[i - 1], path[i], len > 0f ? (d - pathDist[i - 1]) / len : 0f);
    }

    Vector3 Tangent(float d)
    {
        int i = Segment(d);
        return (path[i] - path[i - 1]).normalized;
    }

    // Called by PlayerMotor every frame it walks into the block.
    public void Push(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) return;
        direction.Normalize();
        if (railEnd)
        {
            Vector3 tangent = Tangent(s);
            float along = Vector3.Dot(direction, tangent);
            if (Mathf.Abs(along) < 0.4f) return;
            float sign = Mathf.Sign(along);
            if (sign != pushSign) speed = 0f;
            if (Time.time - lastPushTime > 0.1f || sign != pushSign) pushingSince = Time.time;
            pushSign = sign;
            pushDir = tangent * sign;
        }
        else
        {
            if (Time.time - lastPushTime > 0.1f || Vector3.Dot(direction, pushDir) < 0.7f) pushingSince = Time.time;
            pushDir = direction;
        }
        lastPushTime = Time.time;
    }

    void FixedUpdate()
    {
        bool pushing = Time.time - lastPushTime < 0.1f && Time.time - pushingSince >= breakaway;
        speed = pushing
            ? Mathf.MoveTowards(speed, pushSpeed, acceleration * Time.fixedDeltaTime)
            : Mathf.MoveTowards(speed, 0f, (railEnd ? glideDeceleration : 30f) * Time.fixedDeltaTime);
        Moving = speed > 0.1f;
        if (!railEnd)
        {
            if (rb.position.y < home.y - 3f)
            {
                rb.position = home;
                rb.linearVelocity = Vector3.zero;
            }
            Vector3 v = rb.linearVelocity;
            rb.linearVelocity = new Vector3(pushDir.x * speed, v.y, pushDir.z * speed);
            return;
        }
        float next = s + pushSign * speed * Time.fixedDeltaTime;
        if (next >= railLength)
        {
            if (!atEnd) HitEnd();
            next = railLength;
            speed = 0f;
        }
        else if (next <= 0f)
        {
            next = 0f;
            speed = 0f;
        }
        else atEnd = false;
        Vector3 move = PointAt(next) - rb.position;
        if (move.sqrMagnitude > 0.000001f && rb.SweepTest(move.normalized, out RaycastHit _, move.magnitude + 0.03f, QueryTriggerInteraction.Ignore))
        {
            next = s;
            speed = 0f;
        }
        rolled += next - s;
        s = next;
        Vector3 tangent = Tangent(s);
        pushDir = tangent * pushSign;
        rb.MovePosition(PointAt(s));
        rb.MoveRotation(Quaternion.LookRotation(tangent) * rotOffset);
        if (Mathf.Abs(s - lastJoint) >= jointSpacing)
        {
            lastJoint = s;
            Joint();
        }
    }

    void HitEnd()
    {
        atEnd = true;
        Sfx.Play("impact_heavy", 0.6f, 0.8f);
        CameraFeel.Kick(1.2f);
        bumpVelocity = -2.5f;
        if (dust) dust.Emit(20);
    }

    void Joint()
    {
        Sfx.Play("impact_1", 0.18f, 1.5f, 0.1f);
        bumpVelocity = 1.4f;
    }

    void Update()
    {
        UpdateHint();
        if (dust)
        {
            if (Moving && !dust.isEmitting) dust.Play();
            else if (!Moving && dust.isEmitting) dust.Stop();
        }
        if (Moving && Time.time >= nextScrape)
        {
            nextScrape = Time.time + scrapeInterval;
            Sfx.Play("step", 0.3f, 0.55f, 0.1f);
        }
        if (!visual) return;
        bumpVelocity += -bump * 260f * Time.deltaTime;
        bumpVelocity *= Mathf.Exp(-9f * Time.deltaTime);
        bump += bumpVelocity * Time.deltaTime;
        float sway = speed / Mathf.Max(0.01f, pushSpeed);
        float rock = Mathf.Sin(Time.time * 9f) * rockAngle * sway + bump * 12f;
        Vector3 axis = Vector3.Cross(Vector3.up, pushDir.sqrMagnitude > 0.01f ? pushDir : transform.forward);
        Vector3 localAxis = transform.InverseTransformDirection(axis.sqrMagnitude > 0.01f ? axis : Vector3.right);
        visual.localRotation = Quaternion.AngleAxis(rock, localAxis) * visualRot;
        visual.localPosition = visualBase + Vector3.up * Mathf.Max(0f, bump) * 0.6f;
        if (wheelRot == null) return;
        float angle = rolled / (wheelRadius * Mathf.Max(0.01f, visual.lossyScale.x)) * Mathf.Rad2Deg;
        for (int i = 0; i < wheels.Length; i++) wheels[i].localRotation = wheelRot[i] * Quaternion.Euler(angle, 0f, 0f);
    }

    // Editor helper: the same rail curve, sampled from the scene, for laying rail pieces.
    public List<Vector3> SampleRail()
    {
        path.Clear();
        pathDist.Clear();
        home = transform.position;
        rb = GetComponent<Rigidbody>();
        BuildRail();
        return new List<Vector3>(path);
    }

    void UpdateHint()
    {
        if (atEnd || !railEnd || Moving || Time.time - lastPushTime < 1.5f) return;
        if (!body) body = GetComponentInChildren<Collider>();
        Vector3 top = body ? new Vector3(body.bounds.center.x, body.bounds.max.y, body.bounds.center.z) : transform.position;
        PlayerHUD.ShowHint(this, top + Vector3.up * 0.5f, "PUSH");
    }

    public bool HasRail => railEnd;
    public float RailStartExtra => railStartExtra;
    public float RailEndExtra => railEndExtra;
    public float RailScale => railScale;
    public float RailFloorOffset => railFloorOffset;

    public bool UsesRailPoint(Transform t)
    {
        if (!railEnd || !t) return false;
        if (t == transform || t == railEnd) return true;
        if (bends != null) foreach (var b in bends) if (b == t) return true;
        return false;
    }

    void OnDrawGizmosSelected()
    {
        if (!railEnd) return;
        Gizmos.color = Color.cyan;
        Vector3 last = transform.position;
        if (bends != null)
            foreach (var b in bends)
            {
                if (!b) continue;
                Gizmos.DrawLine(last, b.position);
                Gizmos.DrawWireSphere(b.position, 0.3f);
                last = b.position;
            }
        Gizmos.DrawLine(last, railEnd.position);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(railEnd.position, 0.5f);
    }
}
