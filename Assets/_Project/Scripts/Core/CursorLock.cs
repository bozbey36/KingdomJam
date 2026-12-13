using UnityEngine;
using UnityEngine.InputSystem;

// Locks the cursor for mouse camera control. Escape opens the pause menu (which frees it), a click locks it again.
public class CursorLock : MonoBehaviour
{
    void Start() => Lock(true);

    void Update()
    {
        var mouse = Mouse.current;
        // Menus (shop, level-up) pause time and need the free cursor for clicks.
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && !HitStop.Paused) Lock(true);
    }

    static void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
