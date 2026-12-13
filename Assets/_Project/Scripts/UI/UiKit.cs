using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Shared bits for the code-built placeholder menus (shop, level-up).
public static class UiKit
{
    static Font font, titleFont;
    static Behaviour[] controls;
    static Sprite circle, glow;
    static System.Collections.Generic.Dictionary<string, Sprite> art;

    public static Sprite Art(string name)
    {
        if (art == null)
        {
            art = new System.Collections.Generic.Dictionary<string, Sprite>();
            foreach (var s in Resources.LoadAll<Sprite>("Menu")) art[s.name] = s;
        }
        art.TryGetValue(name, out var sprite);
        return sprite;
    }

    public static Font Font => font ? font : font = Resources.Load<Font>("Fonts/Kenney Mini Square");
    public static Font TitleFont => titleFont ? titleFont : titleFont = Resources.Load<Font>("Fonts/Kenney Blocks");

    // Hard-edged disc and a soft radial glow, made once at runtime (no art yet).
    public static Sprite Circle => circle ? circle : circle = MakeRadial(64, r => Mathf.Clamp01((1f - r) * 24f));
    public static Sprite Glow => glow ? glow : glow = MakeRadial(64, r => Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f));

    static Sprite MakeRadial(int size, System.Func<float, float> alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude / half;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(r)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    public static Image MakeDisc(string name, Transform parent, Color color, float size, bool soft = false)
    {
        var img = MakeImage(name, parent, color);
        img.sprite = soft ? Glow : Circle;
        img.raycastTarget = false;
        Place(img.rectTransform, Vector2.zero, new Vector2(size, size));
        return img;
    }

    // A straight line from a to b (local positions in the parent). Its scale.x grows it from a.
    public static Image MakeLine(string name, Transform parent, Vector2 a, Vector2 b, float width, Color color)
    {
        var img = MakeImage(name, parent, color);
        img.raycastTarget = false;
        var r = img.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0f, 0.5f);
        r.anchoredPosition = a;
        r.sizeDelta = new Vector2((b - a).magnitude, width);
        r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        return img;
    }

    // Mouse within radius (the element's own units) of a UI element's centre. Overlay canvases: world units are pixels.
    public static bool MouseNear(RectTransform r, float radius)
    {
        var mouse = Mouse.current;
        return mouse != null && (mouse.position.ReadValue() - (Vector2)r.position).magnitude <= radius * r.lossyScale.x;
    }

    public static bool MouseInside(RectTransform r) =>
        Mouse.current != null && RectTransformUtility.RectangleContainsScreenPoint(r, Mouse.current.position.ReadValue(), null);

    public static bool MouseMoved => Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 1f;
    public static bool MouseClicked => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

    public static Canvas MakeCanvas(GameObject go, int sortingOrder)
    {
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    public static void AddOutline(GameObject go)
    {
        var o = go.AddComponent<UnityEngine.UI.Outline>();
        o.effectColor = Color.black;
        o.effectDistance = new Vector2(2f, -2f);
    }

    public static Text MakeText(string name, Transform parent, int size, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = Font;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        AddOutline(go);
        return t;
    }

    public static Image MakeImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static RectTransform MakeRect(string name, Transform parent)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        return r;
    }

    public static void Stretch(RectTransform r, float inset = 0f)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);
    }

    public static void Place(RectTransform r, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    // Menu open: time stops and the player can't act. Closed: both come back, mouse re-locked.
    public static int LastMenuCloseFrame { get; private set; } = -1;

    public static void SetMenuOpen(bool open)
    {
        if (!open) LastMenuCloseFrame = Time.frameCount;
        var wallet = PlayerWallet.Instance;
        if (wallet && (controls == null || !controls[0]))
            controls = new Behaviour[]
            {
                wallet.GetComponent<PlayerMotor>(), wallet.GetComponent<PlayerCombat>(),
                wallet.GetComponent<SpiritSkills>(), wallet.GetComponent<PlayerInteractor>(),
            };
        if (controls != null) foreach (var c in controls) if (c) c.enabled = !open;
        HitStop.Paused = open;
        if (open)
        {
            Cursor.lockState = CursorLockMode.None; // menus take the mouse too
            Cursor.visible = true;
            return;
        }
        // Esc unlocks the mouse (CursorLock); the game wants it back.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Menu keys, keyboard + gamepad: left/right move, up/down moveY (down = +1), confirm, extra (X / R), back.
    public struct MenuInput
    {
        public int move, moveY;
        public bool confirm, extra, back;
    }

    static float stickReady, stickReadyY;

    public static MenuInput ReadMenuInput()
    {
        var input = new MenuInput();
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        if (kb != null)
        {
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) input.move--;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) input.move++;
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) input.moveY--;
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) input.moveY++;
            input.confirm |= kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            input.extra |= kb.rKey.wasPressedThisFrame;
            input.back |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
        }
        if (pad != null)
        {
            if (pad.dpad.left.wasPressedThisFrame) input.move--;
            if (pad.dpad.right.wasPressedThisFrame) input.move++;
            float x = pad.leftStick.ReadValue().x;
            if (Mathf.Abs(x) < 0.3f) stickReady = 0f;
            else if (Time.unscaledTime >= stickReady)
            {
                input.move += x > 0f ? 1 : -1;
                stickReady = Time.unscaledTime + 0.25f; // a held stick repeats slowly
            }
            if (pad.dpad.up.wasPressedThisFrame) input.moveY--;
            if (pad.dpad.down.wasPressedThisFrame) input.moveY++;
            float y = pad.leftStick.ReadValue().y;
            if (Mathf.Abs(y) < 0.3f) stickReadyY = 0f;
            else if (Time.unscaledTime >= stickReadyY)
            {
                input.moveY += y > 0f ? -1 : 1;
                stickReadyY = Time.unscaledTime + 0.25f;
            }
            input.confirm |= pad.buttonSouth.wasPressedThisFrame;
            input.extra |= pad.buttonWest.wasPressedThisFrame;
            input.back |= pad.buttonEast.wasPressedThisFrame;
        }
        return input;
    }
}
