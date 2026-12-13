using UnityEngine;

public class SignalToggle : MonoBehaviour
{
    [SerializeField] PuzzleSignal input;
    [SerializeField] GameObject[] showWhenOn;
    [SerializeField] GameObject[] hideWhenOn;

    bool last;

    void Start() => Apply(input && input.IsActive);

    void Update()
    {
        bool on = input && input.IsActive;
        if (on != last) Apply(on);
    }

    void Apply(bool on)
    {
        last = on;
        foreach (var g in showWhenOn) if (g) g.SetActive(on);
        foreach (var g in hideWhenOn) if (g) g.SetActive(!on);
    }
}
