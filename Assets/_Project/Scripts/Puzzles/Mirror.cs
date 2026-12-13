using UnityEngine;

// Press Interact to turn the mirror 45 degrees. Its colliders reflect LightEmitter beams.
// Feel: quick eased turn with a small overshoot.
public class Mirror : Interactable
{
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] Transform pivot;
    [SerializeField] float step = 45f;
    [SerializeField] float turnTime = 0.25f;
    [SerializeField] bool carryable;
    [SerializeField] MirrorSocket startSocket;
    [SerializeField] Renderer glass;
    [SerializeField] float takeHold = 0.45f;
    [SerializeField] Vector3 carryOffset = new Vector3(0f, 0.1f, 0.95f);

    public static Mirror Holding { get; private set; }

    enum Mode { Loose, Carried, Socketed }

    float targetYaw, fromYaw, t = 1f;
    Mode mode;
    MirrorSocket socket;
    Transform carrier;
    Collider[] cols;
    float holdStart = -1f, lastHeld, nextSpark;
    int pickedFrame = -1;
    Vector3 moveFrom, carryVel;
    Quaternion rotFrom;
    float moveT = 1f;
    MaterialPropertyBlock block;

    public override string Prompt
    {
        get
        {
            if (!carryable) return "Turn: E";
            if (mode == Mode.Loose) return "Pick up: E";
            if (mode == Mode.Carried) return MirrorSocket.Nearest(transform.position, 3.5f) ? "Place: E" : "Drop: E";
            return "Turn: E    Hold E: Take";
        }
    }

    public override bool CanInteract => !Solved && (mode != Mode.Loose || !Holding);
    LightTarget[] targets;
    bool solved;
    bool Solved
    {
        get
        {
            if (solved || targets == null || mode == Mode.Carried) return solved;
            foreach (var t in targets) if (t && t.IsActive) solved = true;
            return solved;
        }
    }
    public override string Hint => carryable && mode == Mode.Loose ? "PICK UP" : "TURN";

    void Awake()
    {
        if (!pivot) pivot = transform;
        targetYaw = fromYaw = pivot.localEulerAngles.y;
        cols = GetComponentsInChildren<Collider>();
        block = new MaterialPropertyBlock();
        targets = transform.parent ? transform.parent.GetComponentsInChildren<LightTarget>() : null;
    }

    void Start()
    {
        if (!carryable) return;
        var player = FindAnyObjectByType<PlayerVitals>();
        if (player) carrier = player.transform;
        if (startSocket) Seat(startSocket, true);
    }

    void OnDisable()
    {
        if (Holding == this) Holding = null;
    }

    public override void Interact(bool pressed, bool held)
    {
        if (!carryable)
        {
            if (pressed) Turn();
            return;
        }
        switch (mode)
        {
            case Mode.Loose:
                if (pressed) PickUp();
                break;
            case Mode.Carried:
                if (!pressed || Time.frameCount == pickedFrame) break;
                var s = MirrorSocket.Nearest(transform.position, 3.5f);
                if (s) Seat(s, false);
                else Drop();
                break;
            case Mode.Socketed:
                if (pressed) holdStart = Time.time;
                if (held) lastHeld = Time.time;
                if (held && holdStart >= 0f && Time.time - holdStart >= takeHold)
                {
                    holdStart = -1f;
                    PickUp();
                }
                break;
        }
    }

    void Turn()
    {
        fromYaw = pivot.localEulerAngles.y;
        targetYaw += step;
        t = 0f;
        Sfx.Play("blip", 0.6f, 0.75f, 0.05f);
    }

    void PickUp()
    {
        if (!carrier || Holding) return;
        if (socket) socket.Occupant = null;
        socket = null;
        mode = Mode.Carried;
        Holding = this;
        pickedFrame = Time.frameCount;
        foreach (var c in cols) c.isTrigger = true;
        carryVel = Vector3.zero;
        Sfx.Play("swing_1", 0.5f, 1.3f, 0.05f);
    }

    void Seat(MirrorSocket s, bool instant)
    {
        socket = s;
        s.Occupant = this;
        if (Holding == this) Holding = null;
        mode = Mode.Socketed;
        foreach (var c in cols) c.isTrigger = false;
        targetYaw = fromYaw = 0f;
        t = 1f;
        pivot.localRotation = Quaternion.identity;
        BeginMove(instant);
        if (instant) return;
        s.Flash();
        Sfx.Play("land", 0.8f, 1.2f, 0.03f);
        Sfx.Play("impact_1", 0.5f, 1.4f, 0.03f);
    }

    void Drop()
    {
        mode = Mode.Loose;
        Holding = null;
        foreach (var c in cols) c.isTrigger = false;
        BeginMove(false);
        Sfx.Play("land", 0.6f, 1f, 0.05f);
    }

    void BeginMove(bool instant)
    {
        moveFrom = transform.position;
        rotFrom = transform.rotation;
        moveT = instant ? 1f : 0f;
        if (instant) Pose(1f);
    }

    void Pose(float e)
    {
        Vector3 to;
        Quaternion rot;
        if (mode == Mode.Socketed)
        {
            to = socket.transform.position;
            rot = socket.transform.rotation;
        }
        else
        {
            Vector3 fwd = carrier ? carrier.forward : transform.forward;
            fwd.y = 0f;
            fwd.Normalize();
            Vector3 probe = (carrier ? carrier.position : transform.position) + fwd * 1.3f + Vector3.up;
            to = Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : probe;
            rot = Quaternion.Euler(-14f, Quaternion.LookRotation(fwd).eulerAngles.y, 0f);
        }
        transform.SetPositionAndRotation(Vector3.LerpUnclamped(moveFrom, to, e), Quaternion.SlerpUnclamped(rotFrom, rot, e));
    }

    void Update()
    {
        if (carryable && mode == Mode.Socketed && holdStart >= 0f && Time.time - lastHeld > 0.06f)
        {
            if (Time.time - holdStart < takeHold) Turn();
            holdStart = -1f;
        }

        if (mode == Mode.Carried && carrier)
        {
            float bob = Mathf.Sin(Time.time * 6f) * 0.05f;
            Vector3 want = carrier.TransformPoint(carryOffset) + Vector3.up * bob;
            transform.position = Vector3.SmoothDamp(transform.position, want, ref carryVel, 0.07f);
            Quaternion face = Quaternion.LookRotation(carrier.forward) * Quaternion.Euler(-8f, 0f, Mathf.Sin(Time.time * 3f) * 3f);
            transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }
        else if (moveT < 1f)
        {
            moveT = Mathf.Min(1f, moveT + Time.deltaTime / 0.28f);
            float b = 1.6f;
            Pose(1f + (b + 1f) * Mathf.Pow(moveT - 1f, 3f) + b * Mathf.Pow(moveT - 1f, 2f));
        }

        if (glass)
        {
            float near = carrier ? Mathf.InverseLerp(10f, 3f, Vector3.Distance(carrier.position, transform.position)) : 0f;
            float glint = mode == Mode.Loose ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 2.2f)), 16f) * (1.5f + 2f * near) + 0.25f : 0.15f;
            glass.GetPropertyBlock(block);
            block.SetColor(EmissionId, new Color(0.7f, 0.95f, 1f) * glint);
            glass.SetPropertyBlock(block);
            if (mode == Mode.Loose && Time.time >= nextSpark)
            {
                nextSpark = Time.time + Random.Range(1.6f, 2.6f);
                HitFX.Glint(glass.bounds.center + Vector3.up * glass.bounds.extents.y * 0.5f, 1.4f);
            }
        }

        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.deltaTime / turnTime);
        // Back-out ease: overshoots ~8% then settles.
        float s = 1.7f;
        float e = 1f + (s + 1f) * Mathf.Pow(t - 1f, 3f) + s * Mathf.Pow(t - 1f, 2f);
        Vector3 euler = pivot.localEulerAngles;
        euler.y = Mathf.LerpUnclamped(fromYaw, fromYaw + Mathf.DeltaAngle(fromYaw, targetYaw), e);
        pivot.localEulerAngles = euler;
    }
}
