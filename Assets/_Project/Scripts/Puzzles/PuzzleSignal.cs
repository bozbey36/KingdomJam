using System;
using UnityEngine;

// Anything that can be on or off in a puzzle (plate, valve, light target).
// Doors and sanctuary locks listen to one or more of these.
public abstract class PuzzleSignal : MonoBehaviour
{
    public bool IsActive { get; private set; }
    public event Action<bool> Changed;

    protected void SetActive(bool active)
    {
        if (active == IsActive) return;
        IsActive = active;
        Changed?.Invoke(active);
    }

    // True when every input (requireAll) or any input is active. No inputs = false.
    public static bool Evaluate(PuzzleSignal[] inputs, bool requireAll)
    {
        if (inputs == null || inputs.Length == 0) return false;
        foreach (var s in inputs)
        {
            bool on = s && s.IsActive;
            if (requireAll && !on) return false;
            if (!requireAll && on) return true;
        }
        return requireAll;
    }
}

// Something the player uses with the Interact key (E / Y).
public abstract class Interactable : MonoBehaviour
{
    [SerializeField] string prompt = "E";
    public virtual string Prompt => prompt;
    public virtual bool CanInteract => true;
    // pressed: this frame. held: while the key is down.
    public abstract void Interact(bool pressed, bool held);
}
