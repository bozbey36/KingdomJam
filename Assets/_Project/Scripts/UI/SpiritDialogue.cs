using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Placeholder spirit portrait + speech box, built in code (Ahmet's art replaces the drawn face later).
// - Portrait (bottom right, above the skills): the 3D spirit model (SpiritPortrait) follows the shield.
//   Calm -> trembling when the shield is low -> gone (spiritless: it flees upward and the frame greys out).
// - Speech: a box slides in from the right edge, the line types out letter by letter with a blip per letter
//   (longer pauses after punctuation), the spirit bobs with each blip while it talks, then the box slides back out.
// Lines are set in the Inspector (one is picked at random, never the same twice in a row).
// Other code can make the spirit talk with SpiritDialogue.Say("...").
public class SpiritDialogue : MonoBehaviour
{
    [SerializeField] PlayerVitals vitals;
    [SerializeField] string speakerName = "Spirit";
    [Tooltip("Shield break, any time.")]
    [TextArea] [SerializeField] string[] bondBreakLines =
    {
        "I'm exhausted! Come find me!",
        "Well you should ponder to find me.",
        "Ughh... You SHOULD be careful!",
    };
    [Tooltip("Shield break, only from the second break on (mixed with the lines above).")]
    [TextArea] [SerializeField] string[] repeatBreakLines =
    {
        "Do you ever take lessons from your mistakes?",
        "Well, this isn't my first rodeo.",
    };
    [TextArea] [SerializeField] string[] bondRestoreLines =
    {
        "Took you long enough! I was about to start a new life here.",
        "Oh, it's you. And I was just getting comfy...",
        "Missed me? Don't answer, I know you did.",
        "Fine, fine. I'll carry you again. You're welcome!",
    };
    [Tooltip("Bond restored, only from the second time on (mixed with the lines above).")]
    [TextArea] [SerializeField] string[] repeatRestoreLines =
    {
        "We have to stop meeting like this.",
        "Back again? Try not to break me this time. Deal?",
        "I'm starting to think you break me on purpose.",
    };
    [Tooltip("Letters per second while typing.")]
    [SerializeField] float typeSpeed = 32f;
    [Tooltip("Seconds the full line stays up: this plus a little per letter.")]
    [SerializeField] float holdTime = 3.2f;
    [SerializeField] float perLetter = 0.045f;
    [Tooltip("Quiet seconds between two lines.")]
    [SerializeField] float lineGap = 2.5f;
    [Header("Art (Ahmet)")]
    [SerializeField] Sprite spiritFrame;
    [SerializeField] Sprite spiritBox;
    [SerializeField] Sprite spiritBack;
    [SerializeField] Sprite heroFrame;
    [SerializeField] Sprite heroBox;
    [SerializeField] Sprite heroBack;

    static readonly Color Teal = new Color(0.31f, 0.89f, 0.82f);
    static readonly Color Warm = new Color(1f, 0.72f, 0.35f);
    static readonly Color Grey = new Color(0.45f, 0.47f, 0.52f);
    static readonly Color Panel = new Color(0.04f, 0.06f, 0.08f, 1f); // opaque: the teal border behind must not tint it
    const float SlideTime = 0.28f;
    const float BoxWidth = 560f;
    const float BoxHeight = 229f;
    const float PortraitScale = 0.42f;
    const float PortraitRight = 20f;
    const float BoxGap = 8f;
    const float DialogueY = 225f;
    static SpiritDialogue instance;

    // Portrait
    Image frame, portraitBack;
    RectTransform portraitView;
    SpiritPortrait portrait;
    HeroPortrait heroPortrait;
    RectTransform portraitRoot;
    float gone, swap;

    public static event System.Action Blip;
    // Speech box
    RectTransform box;
    Text nameText, lineText;
    Image border, boxBack;
    bool heroSpeaking;
    string line = "";
    float shown, holdUntil, slide, nextBlip;
    bool speaking;
    readonly Dictionary<string[], int> lastPick = new Dictionary<string[], int>();
    int breaks, restores;
    string[] allBreakLines, allRestoreLines;

    struct Pending { public string text, hero; public float at; }
    readonly List<Pending> pending = new List<Pending>();
    float quietUntil;

    static bool InCombat => EnemyBrain.Engaged > 0;

    public static void Say(string text, bool force = false)
    {
        if (instance) instance.Request(text, null, force);
    }

    public static void SayAs(string speaker, string text, bool force = false)
    {
        if (instance) instance.Request(text, speaker, force);
    }

    void Request(string text, string hero, bool force)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (!force && (speaking || InCombat || Time.unscaledTime < quietUntil))
        {
            if (pending.Count < 3 && text != line && !pending.Exists(p => p.text == text)) pending.Add(new Pending { text = text, hero = hero, at = Time.unscaledTime });
            return;
        }
        Speak(text);
        if (hero == null) return;
        heroSpeaking = true;
        nameText.text = hero;
        SkinBox(true);
    }

    public static bool Speaking => instance && instance.speaking;
    public static void Hush() { if (instance) instance.speaking = false; }

    void Awake()
    {
        instance = this;
        if (!vitals) vitals = FindAnyObjectByType<PlayerVitals>();
        UiKit.MakeCanvas(gameObject, 5); // over the HUD, under the menus
        BuildPortrait();
        BuildBox();
    }

    void OnEnable()
    {
        if (!vitals) return;
        vitals.BondBroken += OnBondBroken;
        vitals.BondRestored += OnBondRestored;
    }

    void OnDisable()
    {
        if (!vitals) return;
        vitals.BondBroken -= OnBondBroken;
        vitals.BondRestored -= OnBondRestored;
    }

    void OnBondBroken() => Request(++breaks > 2 ? null : Pick(breaks > 1 ? allBreakLines ??= bondBreakLines.Concat(repeatBreakLines).ToArray() : bondBreakLines), null, false);

    void OnBondRestored() => Request(++restores > 2 ? null : Pick(restores > 1 ? allRestoreLines ??= bondRestoreLines.Concat(repeatRestoreLines).ToArray() : bondRestoreLines), null, false);

    string Pick(string[] lines)
    {
        if (lines == null || lines.Length == 0) return null;
        lastPick.TryGetValue(lines, out int last);
        int i = Random.Range(0, lines.Length);
        if (lines.Length > 1 && i == last) i = (i + 1) % lines.Length;
        lastPick[lines] = i;
        return lines[i];
    }

    void Speak(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        line = text;
        shown = 0f;
        speaking = true;
        holdUntil = float.PositiveInfinity;
        nameText.text = speakerName;
        heroSpeaking = false;
        SkinBox(false);
    }

    // Unscaled: it talks through the bond-break slow motion, hitstop and menus.
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        UpdateSpeech(dt);
        UpdateFace(dt);
    }

    void UpdateSpeech(float dt)
    {
        if (speaking && shown < line.Length)
        {
            int before = (int)shown;
            // Slower right after punctuation, so sentences breathe.
            char prev = before > 0 ? line[before - 1] : ' ';
            float speed = ".!?".IndexOf(prev) >= 0 ? typeSpeed * 0.12f : prev == ',' ? typeSpeed * 0.3f : typeSpeed;
            shown = Mathf.Min(line.Length, shown + speed * dt);
            int now = (int)shown;
            if (now > before && !char.IsWhiteSpace(line[now - 1]) && Time.unscaledTime >= nextBlip)
            {
                Sfx.Play("blip", 0.35f, heroSpeaking ? 0.7f : 1f, 0.08f);
                if (!heroSpeaking && portrait) portrait.Talk();
                if (heroSpeaking && heroPortrait) heroPortrait.Talk();
                if (!heroSpeaking) Blip?.Invoke();
                nextBlip = Time.unscaledTime + 0.055f; // fast typing: not a blip per letter
            }
            if (now >= line.Length) holdUntil = Time.unscaledTime + holdTime + line.Length * perLetter;
        }
        if (speaking && Time.unscaledTime >= holdUntil)
        {
            speaking = false;
            quietUntil = Time.unscaledTime + lineGap;
        }
        pending.RemoveAll(p => Time.unscaledTime - p.at > 30f);
        if (!speaking && pending.Count > 0 && !InCombat && Time.unscaledTime >= quietUntil)
        {
            var next = pending[0];
            pending.RemoveAt(0);
            Request(next.text, next.hero, true);
        }

        // Ease out with a little overshoot coming in, ease in going out.
        slide = Mathf.MoveTowards(slide, speaking ? 1f : 0f, dt / SlideTime);
        float e = speaking ? 1f + 1.6f * Mathf.Pow(slide - 1f, 3f) + 0.6f * Mathf.Pow(slide - 1f, 2f) : slide * slide;
        box.anchoredPosition = new Vector2(Mathf.LerpUnclamped(BoxWidth + 40f, -(PortraitRight + portraitRoot.sizeDelta.x + BoxGap), e), DialogueY);
        box.gameObject.SetActive(slide > 0f);

        // Unshown letters stay in the string but transparent, so words don't jump lines while typing.
        int n = (int)shown;
        lineText.text = n >= line.Length ? line : line.Substring(0, n) + "<color=#00000000>" + line.Substring(n) + "</color>";
    }

    void UpdateFace(float dt)
    {
        bool bonded = vitals && vitals.HasSpirit;
        gone = Mathf.Lerp(gone, bonded ? 0f : 1f, 1f - Mathf.Exp(-3f * dt));
        swap = Mathf.MoveTowards(swap, heroSpeaking && speaking && heroPortrait ? 1f : 0f, dt * 4f);
        bool hero = swap > 0.5f;
        portraitRoot.localScale = new Vector3(Mathf.Abs(Mathf.Cos(swap * Mathf.PI)), 1f, 1f);
        if (portrait) portrait.Hidden = hero;
        if (heroPortrait) heroPortrait.Shown = hero;
        SkinPortrait(hero);
    }

    void SkinPortrait(bool hero)
    {
        Sprite f = hero ? heroFrame : spiritFrame;
        portraitRoot.sizeDelta = f ? f.rect.size * PortraitScale : new Vector2(150f, 150f);
        Vector2 min = f ? (hero ? new Vector2(0.05f, 0.06f) : new Vector2(0.06f, 0.05f)) : Vector2.zero;
        Vector2 max = f ? (hero ? new Vector2(0.8f, 0.94f) : new Vector2(0.94f, 0.83f)) : Vector2.one;
        Place(portraitBack.rectTransform, min, max);
        Place(portraitView, min, max);
        Color tint = hero ? Color.white : Color.Lerp(Color.white, new Color(0.55f, 0.55f, 0.6f), gone);
        Skin(frame, f, hero ? Warm : Teal, tint);
        Skin(portraitBack, hero ? heroBack : spiritBack, Panel, Color.white);
    }

    void SkinBox(bool hero)
    {
        heroSpeaking = hero;
        nameText.color = hero ? Warm : Teal;
        Skin(border, hero ? heroBox : spiritBox, hero ? Warm : Teal, Color.white);
        Skin(boxBack, hero ? heroBack : spiritBack, Panel, Color.white);
    }

    static void Skin(Image img, Sprite sprite, Color fallback, Color tint)
    {
        img.sprite = sprite;
        img.color = sprite ? tint : fallback;
    }

    static void Place(RectTransform r, Vector2 min, Vector2 max)
    {
        r.anchorMin = min;
        r.anchorMax = max;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    void BuildPortrait()
    {
        var root = UiKit.MakeRect("Portrait", transform);
        root.anchorMin = root.anchorMax = new Vector2(1f, 0f);
        root.pivot = new Vector2(1f, 0.5f);
        root.anchoredPosition = new Vector2(-PortraitRight, DialogueY);

        portraitBack = UiKit.MakeImage("Back", root, Panel);
        portraitView = UiKit.MakeRect("View", root);
        portrait = SpiritPortrait.Create(portraitView, vitals);
        heroPortrait = HeroPortrait.Create(portraitView, vitals);
        frame = UiKit.MakeImage("Frame", root, Teal);
        frame.raycastTarget = false;
        UiKit.Stretch(frame.rectTransform);
        portraitRoot = root;
        SkinPortrait(false);
    }

    void BuildBox()
    {
        box = UiKit.MakeRect("SpeechBox", transform);
        box.anchorMin = box.anchorMax = new Vector2(1f, 0f);
        box.pivot = new Vector2(1f, 0.5f);
        box.sizeDelta = new Vector2(BoxWidth, BoxHeight);

        boxBack = UiKit.MakeImage("Back", box, Panel);
        Place(boxBack.rectTransform, new Vector2(0.03f, 0.06f), new Vector2(0.9f, 0.93f));
        border = UiKit.MakeImage("Border", box, Teal);
        UiKit.Stretch(border.rectTransform);

        nameText = UiKit.MakeText("Name", box, 24, TextAnchor.UpperLeft);
        nameText.color = Teal;
        var nr = nameText.rectTransform;
        UiKit.Stretch(nr);
        nr.offsetMin = new Vector2(32f, 22f);
        nr.offsetMax = new Vector2(-70f, -24f);

        lineText = UiKit.MakeText("Line", box, 30, TextAnchor.UpperLeft);
        lineText.supportRichText = true;
        var lr = lineText.rectTransform;
        UiKit.Stretch(lr);
        lr.offsetMin = new Vector2(32f, 22f);
        lr.offsetMax = new Vector2(-70f, -58f);
        SkinBox(false);
        box.gameObject.SetActive(false);
    }
}
