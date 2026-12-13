using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// Camera feel in one place:
// - look sensitivity, separate for mouse and gamepad (tweak live in play mode),
// - speed-based FOV: the view widens when the player moves fast (spiritless run, dash),
// - FOV kicks: short punches on events (hit = zoom in, dash = widen, perfect dodge = dramatic zoom),
// - strafe tilt: the camera rolls slightly against sideways movement.
public class CameraFeel : MonoBehaviour
{
    [SerializeField] CinemachineCamera cam;
    [SerializeField] CinemachineInputAxisController lookInput;
    [SerializeField] PlayerMotor player;

    [Header("Look")]
    [Tooltip("Degrees per 10 pixels of mouse movement.")]
    [SerializeField] float mouseSensitivity = 1.2f;
    [Tooltip("Hundreds of degrees per second at full stick.")]
    [SerializeField] float gamepadSensitivity = 1.8f;
    [SerializeField] bool invertY;

    [Header("Speed FOV")]
    [SerializeField] float baseFov = 60f;
    [SerializeField] float maxExtraFov = 7f;
    [SerializeField] float speedForNoExtra = 6.5f;
    [SerializeField] float speedForMaxExtra = 16f;
    [SerializeField] float sharpness = 6f;

    [Header("FOV kicks")]
    [SerializeField] float dashKick = 2.5f;
    [Tooltip("How fast a kick fades (per second).")]
    [SerializeField] float kickDecay = 10f;

    [Header("Air combo")]
    [Tooltip("Extra FOV while juggling in the air: the view pulls back to show the ground below.")]
    [SerializeField] float airFov = 4f;
    [SerializeField] float airSharpness = 3f;

    [Header("Strafe tilt")]
    [SerializeField] float maxDutch = 0.8f;
    [SerializeField] float speedForMaxDutch = 8f;
    [SerializeField] float dutchSharpness = 5f;

    static CameraFeel instance;
    bool usingGamepad;
    float speedFov;
    float kick;
    float dutch;
    float air;
    AirCombo airCombo;

    // Positive widens, negative zooms in. Stacks and fades.
    public static void Kick(float degrees)
    {
        if (instance) instance.kick += degrees;
    }

    void Awake()
    {
        instance = this;
        speedFov = baseFov;
        airCombo = player.GetComponent<AirCombo>();
    }

    void OnEnable() => player.DashStarted += OnDash;
    void OnDisable() => player.DashStarted -= OnDash;
    void OnDash() => Kick(dashKick);

    void Update()
    {
        var pad = Gamepad.current;
        var mouse = Mouse.current;
        if (pad != null && pad.rightStick.ReadValue().sqrMagnitude > 0.01f) usingGamepad = true;
        else if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0f) usingGamepad = false;

        float s = (usingGamepad ? gamepadSensitivity : mouseSensitivity) * GameSettings.Sensitivity;
        bool invert = invertY != GameSettings.InvertY;
        foreach (var c in lookInput.Controllers)
        {
            if (c.Name == "Look Orbit X") c.Input.Gain = s;
            else if (c.Name == "Look Orbit Y") c.Input.Gain = invert ? s : -s;
        }
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        Vector3 v = player.Velocity;
        v.y = 0f;

        float speedTarget = baseFov + maxExtraFov * Mathf.InverseLerp(speedForNoExtra, speedForMaxExtra, v.magnitude);
        speedFov = Mathf.Lerp(speedFov, speedTarget, 1f - Mathf.Exp(-sharpness * dt));
        // Scaled time: a kick holds through hitstop freezes, then fades.
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-kickDecay * dt));

        float lateral = Vector3.Dot(v, cam.transform.right);
        float dutchTarget = -maxDutch * Mathf.Clamp(lateral / speedForMaxDutch, -1f, 1f);
        dutch = Mathf.Lerp(dutch, dutchTarget, 1f - Mathf.Exp(-dutchSharpness * dt));

        // Slow ease in and out, so the air pull-back never reads as a zoom effect.
        air = Mathf.Lerp(air, airCombo && airCombo.InAir ? 1f : 0f, 1f - Mathf.Exp(-airSharpness * dt));

        var lens = cam.Lens;
        lens.FieldOfView = Mathf.Clamp(speedFov + kick + air * airFov, 30f, 100f);
        lens.Dutch = dutch;
        cam.Lens = lens;
    }
}
