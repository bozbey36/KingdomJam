using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "Main_Room";
    [SerializeField] string gameTitle = "VERSATIL";
    [SerializeField] string subtitle = "A tiny alchemist and his spirit";
    [Header("Lever")]
    [SerializeField] float maxAngle = 55f;
    [Tooltip("Released past this angle, the lever latches to that side.")]
    [SerializeField] float latchAngle = 35f;
    [SerializeField] float springSharpness = 14f;

    class Button
    {
        public RectTransform rect;
        public Image image;
        public Text label;
        public float open;
        public bool alwaysOpen;
    }

    Text title, sub;
    MenuPanel settings;
    MenuGears gears;
    RectTransform leverRoot, handle;
    Image handleImage;
    Button play, options, quit;
    float time, angle, target, lastTick, pressedUntil;
    bool usingKeys, inSettings;

    void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        UiKit.MakeCanvas(gameObject, 0);
        gears = gameObject.AddComponent<MenuGears>();
        gears.Build(transform, new Color(0.07f, 0.05f, 0.04f));
        var glow = UiKit.MakeDisc("Glow", transform, new Color(1f, 0.55f, 0.2f, 0.22f), 1500f, true);
        glow.rectTransform.anchoredPosition = new Vector2(0f, 60f);

        title = UiKit.MakeText("Title", transform, 110, TextAnchor.MiddleCenter);
        title.font = UiKit.TitleFont;
        UiKit.Place(title.rectTransform, new Vector2(0f, 400f), new Vector2(1400f, 150f));
        title.color = MenuPanel.Brass;
        title.text = gameTitle;
        sub = UiKit.MakeText("Subtitle", transform, 32, TextAnchor.MiddleCenter);
        UiKit.Place(sub.rectTransform, new Vector2(0f, 312f), new Vector2(1400f, 60f));
        sub.color = new Color(MenuPanel.Light.r, MenuPanel.Light.g, MenuPanel.Light.b, 0.75f);
        sub.text = subtitle;

        BuildLever();
        leverRoot.localScale = new Vector3(1.3f, 1.3f, 1f);
        play = MakeButton("Play", new Vector2(560f, 0f), new Vector2(380f, 148f), 54);
        options = MakeButton("Settings", new Vector2(-560f, 0f), new Vector2(380f, 148f), 48);
        quit = MakeButton("Quit", new Vector2(0f, -420f), new Vector2(260f, 88f), 38);
        quit.alwaysOpen = true;

        settings = MenuPanel.Create("Settings", transform, MenuPanel.SettingsItems(() => ShowSettings(false)), 200f);
        ShowSettings(false);
    }

    void BuildLever()
    {
        leverRoot = UiKit.MakeRect("Lever", transform);
        UiKit.Place(leverRoot, new Vector2(0f, -110f), new Vector2(300f, 460f));

        var arc = UiKit.MakeRect("Arc", leverRoot);
        UiKit.Place(arc, Vector2.zero, Vector2.zero);
        for (int i = -2; i <= 2; i++)
        {
            float a = i / 2f * maxAngle * Mathf.Deg2Rad;
            var notch = UiKit.MakeImage("Notch", arc, new Color(MenuPanel.Brass.r, MenuPanel.Brass.g, MenuPanel.Brass.b, i == 0 ? 0.35f : 0.7f));
            UiKit.Place(notch.rectTransform, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 250f, new Vector2(10f, 25f));
            notch.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -i / 2f * maxAngle);
        }

        var handleImg = UiKit.MakeImage("Handle", leverRoot, Color.white);
        handle = handleImg.rectTransform;
        handle.anchorMin = handle.anchorMax = new Vector2(0.5f, 0.5f);
        handle.pivot = new Vector2(0.5f, 0f);
        handle.anchoredPosition = Vector2.zero;
        handleImage = handleImg;
        handleImg.sprite = UiKit.Art("LeverHandleAlt");
        handleImg.SetNativeSize();

        var baseImg = UiKit.MakeImage("Base", leverRoot, Color.white);
        baseImg.sprite = UiKit.Art("LeverBase");
        baseImg.SetNativeSize();
        baseImg.rectTransform.pivot = new Vector2(0.5f, 0.75f);
        baseImg.rectTransform.anchoredPosition = Vector2.zero;

        var hint = UiKit.MakeText("Hint", leverRoot, 26, TextAnchor.MiddleCenter);
        UiKit.Place(hint.rectTransform, new Vector2(0f, -110f), new Vector2(1000f, 40f));
        hint.color = new Color(MenuPanel.Light.r, MenuPanel.Light.g, MenuPanel.Light.b, 0.5f);
        hint.text = "<  Settings          move the lever          Play  >";
    }

    Button MakeButton(string label, Vector2 pos, Vector2 size, int fontSize)
    {
        var img = UiKit.MakeImage(label, transform, Color.white);
        img.sprite = UiKit.Art("Button");
        img.type = Image.Type.Sliced;
        UiKit.Place(img.rectTransform, pos, size);
        var text = UiKit.MakeText("Label", img.rectTransform, fontSize, TextAnchor.MiddleCenter);
        UiKit.Stretch(text.rectTransform);
        text.text = label;
        return new Button { rect = img.rectTransform, image = img, label = text };
    }

    void ShowSettings(bool show)
    {
        inSettings = show;
        settings.gameObject.SetActive(show);
        leverRoot.gameObject.SetActive(!show);
        play.rect.gameObject.SetActive(!show);
        options.rect.gameObject.SetActive(!show);
        quit.rect.gameObject.SetActive(!show);
        sub.gameObject.SetActive(!show);
        title.text = show ? "Settings" : gameTitle;
        title.fontSize = show ? 72 : 110;
        if (!show) target = 0f;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        time += dt;
        gears.Spin(time * 10f + angle * 1.5f);

        var input = UiKit.ReadMenuInput();
        if (inSettings)
        {
            if (ControlBindings.Busy) settings.Tick(input);
            else if (input.back) { if (!settings.Back()) ShowSettings(false); }
            else settings.Tick(input);
            return;
        }

        UpdateLever(input, dt);

        int side = angle > latchAngle ? 1 : angle < -latchAngle ? -1 : 0;
        Animate(play, side == 1, dt);
        Animate(options, side == -1, dt);
        Animate(quit, true, dt);

        bool overQuit = UiKit.MouseInside(quit.rect);
        if (UiKit.MouseClicked && overQuit) Quit();
        else if ((UiKit.MouseClicked || input.confirm) && side != 0)
        {
            if (side == 1) Play();
            else OpenSettings();
        }
    }

    void UpdateLever(UiKit.MenuInput input, float dt)
    {
        var mouse = Mouse.current;
        if (input.move != 0)
        {
            usingKeys = true;
            target = Mathf.Clamp(Mathf.Round(target / maxAngle) * maxAngle + input.move * maxAngle, -maxAngle, maxAngle);
        }
        else if (UiKit.MouseMoved) usingKeys = false;

        if (!usingKeys && mouse != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(leverRoot, mouse.position.ReadValue(), null, out var local);
            target = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(local.y, 20f)) * Mathf.Rad2Deg, -maxAngle, maxAngle);
        }

        float before = angle;
        angle = Mathf.Lerp(angle, target, 1f - Mathf.Exp(-springSharpness * dt));
        handle.localRotation = Quaternion.Euler(0f, 0f, -angle);

        if (Mathf.Abs(angle - before) > 15f * dt) pressedUntil = time + 0.12f;
        var sprite = UiKit.Art(time < pressedUntil ? "LeverHandle" : "LeverHandleAlt");
        if (handleImage.sprite != sprite)
        {
            handleImage.sprite = sprite;
            handleImage.SetNativeSize();
        }

        if (Mathf.Abs(angle - lastTick) >= 12f)
        {
            lastTick = Mathf.Round(angle / 12f) * 12f;
            Sfx.Play("blip", 0.35f, 0.7f + Mathf.Abs(angle) / maxAngle * 0.5f, 0.02f);
        }
        bool reached = Mathf.Abs(before) < maxAngle - 1f && Mathf.Abs(angle) >= maxAngle - 1f;
        if (reached) Sfx.Play("land", 0.8f, 1.3f, 0.02f);
    }

    void Animate(Button b, bool open, float dt)
    {
        b.open = Mathf.Lerp(b.open, open ? 1f : 0f, 1f - Mathf.Exp(-12f * dt));
        bool hover = b.open > 0.9f && UiKit.MouseInside(b.rect);
        float scale = Mathf.Lerp(0.82f, hover ? 1.08f : 1f, b.open);
        b.rect.localScale = new Vector3(scale, scale, 1f);
        b.image.sprite = UiKit.Art(hover ? "ButtonSelected" : "Button");
        b.image.color = Color.Lerp(new Color(0.45f, 0.45f, 0.45f, 1f), Color.white, b.open);
        b.label.color = Color.Lerp(new Color(MenuPanel.Light.r, MenuPanel.Light.g, MenuPanel.Light.b, 0.25f), hover ? MenuPanel.Brass : MenuPanel.Light, b.open);
    }

    void OpenSettings()
    {
        Sfx.Play("blip", 0.5f, 1f, 0f);
        ShowSettings(true);
    }

    void Play()
    {
        Sfx.Play("blip", 0.5f, 1.2f, 0f);
        SceneManager.LoadScene(gameScene);
    }

    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
