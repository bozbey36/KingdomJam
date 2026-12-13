using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    public const string MainMenuScene = "MainMenu";

    public static bool IsOpen => instance && instance.open;

    static PauseMenu instance;

    Canvas canvas;
    Image overlay;
    Text title;
    MenuPanel main, settings;
    bool open;
    int openedFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded += (s, m) => Spawn(s);
        Spawn(SceneManager.GetActiveScene());
    }

    static void Spawn(Scene scene)
    {
        if (scene.name == MainMenuScene || instance) return;
        instance = new GameObject("PauseMenu").AddComponent<PauseMenu>();
    }

    void Awake()
    {
        canvas = UiKit.MakeCanvas(gameObject, 30);
        overlay = UiKit.MakeImage("Overlay", transform, new Color(0.03f, 0.02f, 0.01f, 0.72f));
        UiKit.Stretch(overlay.rectTransform);
        title = UiKit.MakeText("Title", transform, 72, TextAnchor.MiddleCenter);
        title.font = UiKit.TitleFont;
        UiKit.Place(title.rectTransform, new Vector2(0f, 330f), new Vector2(900f, 110f));
        title.color = MenuPanel.Brass;

        main = MenuPanel.Create("Main", transform, new[]
        {
            new MenuPanel.Item { label = "Resume", press = Close },
            new MenuPanel.Item { label = "Settings", press = () => Show(true) },
            new MenuPanel.Item { label = "Restart", press = Restart },
            new MenuPanel.Item { label = "Main Menu", press = ToMainMenu },
            new MenuPanel.Item { label = "Quit", press = MainMenu.Quit },
        }, 170f);
        settings = MenuPanel.Create("Settings", transform, MenuPanel.SettingsItems(() => Show(false)), 230f);
        canvas.enabled = false;
        main.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
    }

    void Update()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        bool toggle = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);

        if (!open)
        {
            if (toggle && !HitStop.Paused && UiKit.LastMenuCloseFrame != Time.frameCount) Open();
            return;
        }
        if (Time.frameCount == openedFrame) return;

        var input = UiKit.ReadMenuInput();
        bool inSettings = settings.gameObject.activeSelf;
        if (inSettings && ControlBindings.Busy) { settings.Tick(input); return; }
        if (input.back || (pad != null && pad.startButton.wasPressedThisFrame))
        {
            if (!inSettings) Close();
            else if (!settings.Back()) Show(false);
            return;
        }
        (inSettings ? settings : main).Tick(input);
    }

    void Open()
    {
        open = true;
        openedFrame = Time.frameCount;
        UiKit.SetMenuOpen(true);
        AudioListener.pause = true;
        canvas.enabled = true;
        Show(false);
    }

    void Show(bool showSettings)
    {
        title.text = showSettings ? "Settings" : "Paused";
        main.gameObject.SetActive(!showSettings);
        settings.gameObject.SetActive(showSettings);
    }

    void Close()
    {
        open = false;
        canvas.enabled = false;
        main.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
        AudioListener.pause = false;
        UiKit.SetMenuOpen(false);
    }

    void Restart()
    {
        Close();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void ToMainMenu()
    {
        Close();
        SceneManager.LoadScene(MainMenuScene);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        if (open) { AudioListener.pause = false; HitStop.Paused = false; }
    }
}
