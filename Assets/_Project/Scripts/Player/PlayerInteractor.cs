using UnityEngine;
using UnityEngine.InputSystem;

// Finds the best interactable in front of the player, shows its prompt, and forwards the Interact key.
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] float range = 2.2f;
    [SerializeField] float maxAngle = 75f;

    InputAction interact;
    readonly Collider[] overlap = new Collider[16];

    void Awake() => interact = InputSystem.actions.FindAction("Player/Interact", true);

    void Update()
    {
        Interactable best = null;
        float bestScore = float.MaxValue;
        int n = Physics.OverlapSphereNonAlloc(transform.position, range, overlap, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            var it = overlap[i].GetComponentInParent<Interactable>();
            if (it == null || !it.CanInteract) continue;
            Vector3 to = it.transform.position - transform.position;
            to.y = 0f;
            float angle = Vector3.Angle(transform.forward, to);
            if (angle > maxAngle && to.magnitude > 0.8f) continue;
            float score = to.magnitude + angle * 0.02f;
            if (score < bestScore) { bestScore = score; best = it; }
        }
        if (best == null) return;

        PlayerHUD.ShowPrompt(best.Prompt);
        if (best is Shop) PlayerHUD.ShowGold();
        best.Interact(interact.WasPressedThisFrame(), interact.IsPressed());
    }
}
