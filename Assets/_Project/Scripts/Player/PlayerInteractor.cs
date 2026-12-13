using UnityEngine;
using UnityEngine.InputSystem;

// Finds the best interactable in front of the player, shows its prompt, and forwards the Interact key.
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] float range = 2.2f;
    [SerializeField] float maxAngle = 75f;
    [SerializeField] float hintRadius = 6f;

    InputAction interact;
    readonly Collider[] overlap = new Collider[64];
    Interactable current;
    Transform cam;

    void Awake() => interact = InputSystem.actions.FindAction("Player/Interact", true);

    void Update()
    {
        if (!cam && Camera.main) cam = Camera.main.transform;
        Vector3 look = cam ? Vector3.ProjectOnPlane(cam.forward, Vector3.up) : transform.forward;
        if (look.sqrMagnitude < 0.01f) look = transform.forward;
        Interactable best = Mirror.Holding;
        float bestScore = float.MaxValue;
        float currentScore = float.MaxValue;
        int n = Physics.OverlapSphereNonAlloc(transform.position, range, overlap, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            var it = overlap[i].GetComponentInParent<Interactable>();
            if (it == null || !it.CanInteract || Mirror.Holding) continue;
            Vector3 to = overlap[i].bounds.ClosestPoint(transform.position) - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            float angle = dist < 0.05f ? 0f : Mathf.Min(Vector3.Angle(look, to), Vector3.Angle(transform.forward, to));
            if (angle > maxAngle && dist > 0.8f) continue;
            float score = dist * (1f + angle / 60f);
            if (it == current) currentScore = Mathf.Min(currentScore, score);
            if (score < bestScore) { bestScore = score; best = it; }
        }
        ShowHints();
        if (current && best != current && !Mirror.Holding && currentScore < float.MaxValue && bestScore > currentScore * 0.8f) best = current;
        current = best;
        if (best == null) return;

        if (Ambush.Active && !Mirror.Holding && (best is Lever || best is Valve || best is Mirror))
        {
            PlayerHUD.ShowPrompt("Clear the ambush first!");
            return;
        }
        PlayerHUD.ShowPrompt(best.Prompt);
        if (best is Shop) PlayerHUD.ShowGold();
        bool pressed = interact.WasPressedThisFrame();
        if (pressed) best.Used = true;
        best.Interact(pressed, interact.IsPressed());
    }

    void ShowHints()
    {
        if (Mirror.Holding) return;
        int n = Physics.OverlapSphereNonAlloc(transform.position, hintRadius * transform.localScale.y, overlap, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            var it = overlap[i].GetComponentInParent<Interactable>();
            if (it == null || it.HintDone || !it.CanInteract) continue;
            string label = it.Hint;
            if (label != null) PlayerHUD.ShowHint(it, it.HintPoint, label);
        }
    }
}
