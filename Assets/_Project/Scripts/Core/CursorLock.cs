using UnityEngine;
using UnityEngine.InputSystem;

// Locks the cursor for mouse camera control. Escape releases it, a click locks it again.
public class CursorLock : MonoBehaviour
{
    void Start() => Lock(true);

    void Update()
    {
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Lock(false);
        // Menus (shop, level-up) pause time and need the free cursor for clicks.
        else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && !HitStop.Paused) Lock(true);
    }

    static void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
