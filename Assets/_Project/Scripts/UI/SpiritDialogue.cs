using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Placeholder spirit portrait + speech box, built in code (Ahmet's art replaces the drawn face later).
// - Portrait (bottom right, above the skills): the spirit's face follows the shield.
//   Calm (> 66%) -> worried (> 33%) -> scared and trembling (> 0) -> gone (spiritless: grey, eyes closed, faded).
// - Speech: a box slides in from the right edge, the line types out letter by letter with a blip per letter
//   (longer pauses after punctuation), the face's mouth flaps while it talks, then the box slides back out.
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
    [SerializeField] float holdTime = 1.8f;

    static readonly Color Teal = new Color(0.31f, 0.89f, 0.82f);
    static readonly Color Warm = new Color(1f, 0.72f, 0.35f);
    static readonly Color Grey = new Color(0.45f, 0.47f, 0.52f);
    static readonly Color Panel = new Color(0.04f, 0.06f, 0.08f, 1f); // opaque: the teal border behind must not tint it
    const float SlideTime = 0.28f;
    const float BoxWidth = 620f;
    static SpiritDialogue instance;

    // Portrait
    RectTransform face;
    Image frame, body, halo, eyeL, eyeR, mouth, browL, browR;
    float calm = 1f, scared, gone, mouthOpen;
    // Speech box
    RectTransform box;
    Text nameText, lineText;
    Image border;
    bool heroSpeaking;
    string line = "";
    float shown, holdUntil, slide, nextBlip;
    bool speaking;
    readonly Dictionary<string[], int> lastPick = new Dictionary<string[], int>();
    int breaks, restores;
    string[] allBreakLines, allRestoreLines;

    public static void Say(string text)
    {
        if (instance) instance.Speak(text);
    }

    public static void SayAs(string speaker, string text)
    {
        if (!instance) return;
        instance.Speak(text);
        instance.heroSpeaking = true;
        instance.nameText.text = speaker;
        instance.nameText.color = instance.border.color = Warm;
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

    void OnBondBroken() => Speak(Pick(++breaks > 1 ? allBreakLines ??= bondBreakLines.Concat(repeatBreakLines).ToArray() : bondBreakLines));

    void OnBondRestored() => Speak(Pick(++restores > 1 ? allRestoreLines ??= bondRestoreLines.Concat(repeatRestoreLines).ToArray() : bondRestoreLines));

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
        nameText.color = border.color = Teal;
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
                if (!heroSpeaking) mouthOpen = 1f;
                nextBlip = Time.unscaledTime + 0.055f; // fast typing: not a blip per letter
            }
            if (now >= line.Length) holdUntil = Time.unscaledTime + holdTime + line.Length * 0.03f;
        }
        if (speaking && Time.unscaledTime >= holdUntil) speaking = false;

        // Ease out with a little overshoot coming in, ease in going out.
        slide = Mathf.MoveTowards(slide, speaking ? 1f : 0f, dt / SlideTime);
        float e = speaking ? 1f + 1.6f * Mathf.Pow(slide - 1f, 3f) + 0.6f * Mathf.Pow(slide - 1f, 2f) : slide * slide;
        box.anchoredPosition = new Vector2(Mathf.LerpUnclamped(BoxWidth + 40f, -175f, e), 200f);
        box.gameObject.SetActive(slide > 0f);

        // Unshown letters stay in the string but transparent, so words don't jump lines while typing.
        int n = (int)shown;
        lineText.text = n >= line.Length ? line : line.Substring(0, n) + "<color=#00000000>" + line.Substring(n) + "</color>";
    }

    void UpdateFace(float dt)
    {
        float shield = vitals && vitals.MaxShield > 0f ? vitals.Shield / vitals.MaxShield : 0f;
        bool bonded = vitals && vitals.HasSpirit;
        float k = 1f - Mathf.Exp(-8f * dt);
        calm = Mathf.Lerp(calm, bonded ? Mathf.InverseLerp(0.33f, 0.66f, shield) : 0f, k);
        scared = Mathf.Lerp(scared, bonded && shield < 0.33f ? 1f : 0f, k);
        gone = Mathf.Lerp(gone, bonded ? 0f : 1f, 1f - Mathf.Exp(-3f * dt));
        mouthOpen = Mathf.Lerp(mouthOpen, 0f, 1f - Mathf.Exp(-14f * dt));

        float t = Time.unscaledTime;
        Color c = Color.Lerp(Teal, Grey, gone);
        body.color = c;
        halo.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.5f, 0.08f, gone) * (0.85f + 0.15f * Mathf.Sin(t * 3f)));
        frame.color = Color.Lerp(new Color(Teal.r, Teal.g, Teal.b, 0.7f), new Color(0.3f, 0.3f, 0.33f, 0.5f), gone);

        // Breathing bob; trembling when scared; sinks and shrinks a little when gone.
        Vector2 shake = scared > 0.1f ? Random.insideUnitCircle * 3f * scared : Vector2.zero;
        face.anchoredPosition = new Vector2(0f, Mathf.Sin(t * 2f) * 3f - 8f * gone) + shake;
        face.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, gone);

        // Eyes: tall when calm, wide and round when scared, closed lines when gone.
        float eyeH = Mathf.Lerp(Mathf.Lerp(20f, 26f, calm), 30f, scared);
        eyeH = Mathf.Lerp(eyeH, 4f, gone);
        float eyeW = Mathf.Lerp(14f, 20f, scared);
        if (Mathf.Repeat(t, 3.7f) < 0.12f && gone < 0.5f) eyeH = 3f; // blink
        eyeL.rectTransform.sizeDelta = eyeR.rectTransform.sizeDelta = new Vector2(eyeW, eyeH);
        eyeL.color = eyeR.color = Color.Lerp(new Color(0.05f, 0.12f, 0.14f), new Color(0.2f, 0.2f, 0.22f), gone);

        // Brows: hidden when calm, tilt up in the middle when worried, more when scared.
        float worry = Mathf.Clamp01(1f - calm + scared) * (1f - gone);
        float tilt = Mathf.Lerp(0f, 28f, worry);
        browL.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt); // inner ends up = worried, not angry
        browR.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -tilt);
        browL.color = browR.color = new Color(0.05f, 0.12f, 0.14f, worry);

        // Mouth: a wide slit when calm, small when worried, an "o" when scared; flaps open while talking.
        float mw = Mathf.Lerp(Mathf.Lerp(16f, 30f, calm), 14f, scared);
        float mh = Mathf.Lerp(5f, 14f, scared) + 12f * mouthOpen;
        mouth.rectTransform.sizeDelta = new Vector2(mw, mh);
        mouth.color = eyeL.color;
    }

    void BuildPortrait()
    {
        var root = UiKit.MakeRect("Portrait", transform);
        root.anchorMin = root.anchorMax = new Vector2(1f, 0f);
        root.anchoredPosition = new Vector2(-95f, 200f);
        root.sizeDelta = new Vector2(170f, 170f);
        root.localScale = Vector3.one * 0.7f;

        frame = UiKit.MakeImage("Frame", root, Teal);
        UiKit.Stretch(frame.rectTransform);
        UiKit.Stretch(UiKit.MakeImage("Inner", root, Panel).rectTransform, 4f);

        face = UiKit.MakeRect("Face", root);
        UiKit.Place(face, Vector2.zero, new Vector2(170f, 170f));
        halo = UiKit.MakeDisc("Halo", face, Teal, 170f, true);
        body = UiKit.MakeDisc("Body", face, Teal, 100f);
        eyeL = UiKit.MakeDisc("EyeL", face, Color.black, 20f);
        eyeR = UiKit.MakeDisc("EyeR", face, Color.black, 20f);
        eyeL.rectTransform.anchoredPosition = new Vector2(-18f, 8f);
        eyeR.rectTransform.anchoredPosition = new Vector2(18f, 8f);
        browL = UiKit.MakeImage("BrowL", face, Color.black);
        browR = UiKit.MakeImage("BrowR", face, Color.black);
        UiKit.Place(browL.rectTransform, new Vector2(-18f, 28f), new Vector2(20f, 4f));
        UiKit.Place(browR.rectTransform, new Vector2(18f, 28f), new Vector2(20f, 4f));
        mouth = UiKit.MakeDisc("Mouth", face, Color.black, 20f);
        mouth.rectTransform.anchoredPosition = new Vector2(0f, -20f);
    }

    void BuildBox()
    {
        box = UiKit.MakeRect("SpeechBox", transform);
        box.anchorMin = box.anchorMax = new Vector2(1f, 0f);
        box.pivot = new Vector2(1f, 0.5f);
        box.sizeDelta = new Vector2(BoxWidth, 150f);

        border = UiKit.MakeImage("Border", box, Teal);
        UiKit.Stretch(border.rectTransform);
        UiKit.Stretch(UiKit.MakeImage("Inner", box, Panel).rectTransform, 4f);

        nameText = UiKit.MakeText("Name", box, 24, TextAnchor.UpperLeft);
        nameText.color = Teal;
        var nr = nameText.rectTransform;
        UiKit.Stretch(nr);
        nr.offsetMin = new Vector2(24f, 14f);
        nr.offsetMax = new Vector2(-24f, -12f);

        lineText = UiKit.MakeText("Line", box, 30, TextAnchor.UpperLeft);
        lineText.supportRichText = true;
        var lr = lineText.rectTransform;
        UiKit.Stretch(lr);
        lr.offsetMin = new Vector2(24f, 14f);
        lr.offsetMax = new Vector2(-24f, -46f);
        box.gameObject.SetActive(false);
    }
}
