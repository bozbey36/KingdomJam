using System;
using UnityEngine;
using UnityEngine.InputSystem;

public static class ControlBindings
{
    const string Key = "bindings";

    static InputActionRebindingExtensions.RebindingOperation op;
    static InputAction pendingAction;
    static int pendingIndex;
    static Action pendingDone;

    public static bool Busy => op != null || pendingAction != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        if (json.Length > 0 && InputSystem.actions) InputSystem.actions.LoadBindingOverridesFromJson(json);
    }

    public static InputAction Action(string name) => InputSystem.actions.FindAction("Player/" + name, true);

    public static string Display(string action, int index)
    {
        var a = Action(action);
        if (Busy && (pendingAction ?? op?.action) == a && pendingIndex == index) return "Press a key...";
        return a.GetBindingDisplayString(index);
    }

    public static string KeyboardKey(string action)
    {
        var a = Action(action);
        foreach (var device in new[] { "<Keyboard>", "<Mouse>" })
            for (int i = 0; i < a.bindings.Count; i++)
                if (!a.bindings[i].isComposite && a.bindings[i].effectivePath.StartsWith(device)) return a.GetBindingDisplayString(i);
        return a.GetBindingDisplayString();
    }

    public static void Rebind(string action, int index, Action done)
    {
        Cancel();
        pendingAction = Action(action);
        pendingIndex = index;
        pendingDone = done;
    }

    public static void Tick()
    {
        if (pendingAction == null || op != null || AnyHeld()) return;
        var a = pendingAction;
        bool wasEnabled = a.enabled;
        a.Disable();
        op = a.PerformInteractiveRebinding(pendingIndex)
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta")
            .WithControlsExcluding("<Mouse>/scroll")
            .WithControlsExcluding("<Gamepad>")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(_ => Finish(a, wasEnabled))
            .OnCancel(_ => Finish(a, wasEnabled))
            .Start();
    }

    static void Finish(InputAction a, bool wasEnabled)
    {
        op?.Dispose();
        op = null;
        pendingAction = null;
        if (wasEnabled) a.Enable();
        PlayerPrefs.SetString(Key, InputSystem.actions.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
        var done = pendingDone;
        pendingDone = null;
        done?.Invoke();
    }

    public static void Cancel()
    {
        if (op != null) op.Cancel();
        pendingAction = null;
    }

    public static void ResetAll()
    {
        Cancel();
        InputSystem.actions.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    static bool AnyHeld()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        return (kb != null && kb.anyKey.isPressed) || (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed));
    }
}
