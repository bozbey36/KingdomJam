using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PuzzleReveal : MonoBehaviour
{
    [SerializeField] float radius = 6f;
    [SerializeField] PuzzleSignal startWhen;
    [SerializeField] float delay;
    [SerializeField] Transform[] shots;
    [SerializeField] float holdTime = 2.4f;
    [SerializeField] float moveTime = 1.1f;
    [SerializeField] float returnBlend = 0.35f;
    [TextArea] [SerializeField] string[] lines;

    bool done;
    PlayerVitals player;
    PlayerMotor motor;
    IntroCinematic intro;
    InputAction skip;

    void Start()
    {
        player = FindAnyObjectByType<PlayerVitals>();
        if (player) motor = player.GetComponent<PlayerMotor>();
        intro = FindAnyObjectByType<IntroCinematic>();
        skip = InputSystem.actions.FindAction("Player/Jump", false);
    }

    void Update()
    {
        if (done || !player || shots == null || shots.Length == 0) return;
        if (intro && intro.Playing) return;
        if (startWhen && !startWhen.IsActive) return;
        if (!startWhen && (player.transform.position - transform.position).sqrMagnitude > radius * radius) return;
        done = true;
        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        var go = new GameObject("RevealCam");
        var cam = go.AddComponent<CinemachineCamera>();
        cam.Priority.Value = 60;
        var lens = cam.Lens;
        lens.FieldOfView = 50f;
        cam.Lens = lens;
        go.transform.SetPositionAndRotation(shots[0].position, shots[0].rotation);
        if (motor) motor.MovementLocked = true;
        IntroCinematic.Cutscene = true;

        bool skipped = false;
        for (int i = 0; i < shots.Length && !skipped; i++)
        {
            if (lines != null && i < lines.Length && !string.IsNullOrEmpty(lines[i])) SpiritDialogue.Say(lines[i]);
            Vector3 fromPos = go.transform.position;
            Quaternion fromRot = go.transform.rotation;
            float move = i == 0 ? 0f : moveTime;
            for (float t = 0f; t < move + holdTime; t += Time.deltaTime)
            {
                float e = move > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / move)) : 1f;
                Vector3 drift = shots[i].forward * Mathf.Max(0f, t - move) * 0.15f;
                go.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, shots[i].position, e) + drift, Quaternion.Slerp(fromRot, shots[i].rotation, e));
                if (t > 0.3f && skip != null && skip.WasPressedThisFrame()) { skipped = true; break; }
                yield return null;
            }
        }

        var brain = FindAnyObjectByType<CinemachineBrain>();
        var blend = brain ? brain.DefaultBlend : default;
        if (brain) brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseOut, returnBlend);
        Destroy(go);
        if (motor) motor.MovementLocked = false;
        IntroCinematic.Cutscene = false;
        yield return new WaitForSeconds(returnBlend + 0.05f);
        if (brain) brain.DefaultBlend = blend;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
        if (shots == null) return;
        foreach (var s in shots) if (s) Gizmos.DrawRay(s.position, s.forward * 3f);
    }
}
