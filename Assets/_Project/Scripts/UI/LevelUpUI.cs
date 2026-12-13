using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Placeholder level-up screen: the spirit's constellation (built in code; SpiritLevel keeps the rules).
// The spirit sits in the middle of a star map. Every level, new stars sprout from the tip of the path;
// the chosen one lights up and stays, so the map grows into a picture of this run's build. Restart = empty sky.
// Time stops while it is open. A star must be chosen; it can't be closed.
// Keys: A/D or W/S (d-pad / stick) or mouse hover select, E/Space/Enter (A) or click choose.
// A new skill with no empty slot asks which slot to replace: A/D or hover pick Q/R/F, choose to confirm, Esc (B) back.
// Feel: the old path lights up star by star, new branches grow out of the tip, the chosen star flashes,
// sends a ring and sparks, its branch turns gold while the others fade.
public class LevelUpUI : MonoBehaviour
{
    const float ChosenTime = 0.9f, Branch = 210f, Spread = 48f;
    static readonly Color Night = new Color(0.015f, 0.025f, 0.06f, 0.92f);
    static readonly Color PathGold = new Color(1f, 0.85f, 0.45f);
    static readonly Color SpiritTeal = new Color(0.5f, 1f, 0.95f);
    static readonly string[] SlotKeys = { "Q", "R" };

    static LevelUpUI instance;
    public static bool IsOpen => instance && instance.open;

    enum Mode { Choose, Slot, Chosen }

    // A star already taken this run.
    class Taken
    {
        public Vector2 pos, from;
        public Color color;
        public string title;
    }

    class StarView
    {
        public RectTransform root;
        public CanvasGroup group;
        public Image core, halo, line;
        public Text title, kind;
        public Vector2 pos;
        public float scale = 1f;
    }

    readonly List<Taken> taken = new List<Taken>();
    readonly List<StarView> takenViews = new List<StarView>();
    readonly List<StarView> options = new List<StarView>();
    readonly List<RectTransform> sparks = new List<RectTransform>();
    readonly List<Vector2> sparkVel = new List<Vector2>();

    List<SpiritLevel.Card> offer;
    SpiritSkills skills;
    Canvas canvas;
    Image overlay, backdrop;
    RectTransform dust, map, lineLayer, starLayer;
    Image[] dustDots;
    float[] dustPhase;
    Text header, levelText, infoKind, infoTitle, infoDesc, hint, slotTitle;
    SlotView[] slots;
    Mode mode;
    bool open;
    int selected, slotSelected, openedFrame;
    float openT, modeT, mapScale = 1f, targetScale = 1f;
    Vector2 mapPos, targetPos, pan, panLimit;
    const float MinMapScale = 0.8f;
    static readonly Vector2 ViewSize = new Vector2(1000f, 562f);
    Image ring;

    public static void Open(List<SpiritLevel.Card> offer, SpiritSkills skills)
    {
        if (instance == null) instance = new GameObject("LevelUpUI").AddComponent<LevelUpUI>();
        instance.Show(offer, skills);
    }

    void Awake()
    {
        canvas = UiKit.MakeCanvas(gameObject, 11);
        overlay = UiKit.MakeImage("Overlay", transform, Color.clear);
        UiKit.Stretch(overlay.rectTransform);

        // Background star dust: tiny dots that twinkle.
        dust = UiKit.MakeRect("Dust", transform);
        UiKit.Stretch(dust);
        dustDots = new Image[90];
        dustPhase = new float[dustDots.Length];
        var rng = new System.Random(7);
        for (int i = 0; i < dustDots.Length; i++)
        {
            dustDots[i] = UiKit.MakeDisc("Dot", dust, Color.white, 2f + (float)rng.NextDouble() * 4f, true);
            dustDots[i].rectTransform.anchoredPosition = new Vector2((float)rng.NextDouble() * 1900f - 950f, (float)rng.NextDouble() * 1060f - 530f);
            dustPhase[i] = (float)rng.NextDouble() * 10f;
        }

        var view = UiKit.MakeRect("MapView", transform);
        UiKit.Place(view, new Vector2(0f, 95f), ViewSize);
        backdrop = view.gameObject.AddComponent<Image>();
        backdrop.sprite = UiKit.Art("LevelUp_Background");
        backdrop.color = backdrop.sprite ? Color.white : new Color(0f, 0f, 0f, 0.3f);
        backdrop.raycastTarget = false;
        view.gameObject.AddComponent<RectMask2D>();
        map = UiKit.MakeRect("Map", view);
        lineLayer = UiKit.MakeRect("Lines", map);
        starLayer = UiKit.MakeRect("Stars", map);

        header = UiKit.MakeText("Header", transform, 54, TextAnchor.MiddleCenter);
        UiKit.Place(header.rectTransform, new Vector2(0f, 455f), new Vector2(1000f, 70f));
        header.text = "Versatil's Constellation";
        levelText = UiKit.MakeText("Level", transform, 28, TextAnchor.MiddleCenter);
        UiKit.Place(levelText.rectTransform, new Vector2(0f, 405f), new Vector2(600f, 40f));
        levelText.color = SpiritTeal;

        infoKind = UiKit.MakeText("InfoKind", transform, 22, TextAnchor.MiddleCenter);
        UiKit.Place(infoKind.rectTransform, new Vector2(0f, -212f), new Vector2(900f, 30f));
        infoTitle = UiKit.MakeText("InfoTitle", transform, 46, TextAnchor.MiddleCenter);
        UiKit.Place(infoTitle.rectTransform, new Vector2(0f, -258f), new Vector2(1000f, 60f));
        infoDesc = UiKit.MakeText("InfoDesc", transform, 27, TextAnchor.UpperCenter);
        UiKit.Place(infoDesc.rectTransform, new Vector2(0f, -330f), new Vector2(900f, 80f));
        infoDesc.color = new Color(1f, 1f, 1f, 0.8f);

        slotTitle = UiKit.MakeText("SlotTitle", transform, 26, TextAnchor.MiddleCenter);
        UiKit.Place(slotTitle.rectTransform, new Vector2(0f, -385f), new Vector2(900f, 40f));
        slots = new SlotView[SlotKeys.Length];
        for (int i = 0; i < slots.Length; i++) slots[i] = new SlotView(transform, SlotKeys[i], new Vector2((i - (slots.Length - 1) * 0.5f) * 160f, -450f));

        hint = UiKit.MakeText("Hint", transform, 22, TextAnchor.MiddleCenter);
        UiKit.Place(hint.rectTransform, new Vector2(0f, -510f), new Vector2(1400f, 36f));
        hint.color = new Color(1f, 1f, 1f, 0.5f);

        canvas.enabled = false;
    }

    void Show(List<SpiritLevel.Card> o, SpiritSkills s)
    {
        offer = o;
        skills = s;
        open = true;
        UiKit.SetMenuOpen(true);
        levelText.text = "Level " + (SpiritLevel.Instance ? SpiritLevel.Instance.Level : 0);
        BuildMap();
        selected = options.Count / 2; // middle branch first
        SetMode(Mode.Choose);
        openT = 0f;
        openedFrame = Time.frameCount;
        mapScale = targetScale * 1.25f;
        mapPos = targetPos;
        canvas.enabled = true;
    }

    void BuildMap()
    {
        foreach (Transform c in lineLayer) Destroy(c.gameObject);
        foreach (Transform c in starLayer) Destroy(c.gameObject);
        takenViews.Clear();
        options.Clear();
        sparks.Clear();
        sparkVel.Clear();

        // The spirit at the centre.
        UiKit.MakeDisc("CoreHalo", starLayer, new Color(SpiritTeal.r, SpiritTeal.g, SpiritTeal.b, 0.35f), 220f, true);
        UiKit.MakeDisc("Core", starLayer, SpiritTeal, 54f);

        foreach (var t in taken)
        {
            var v = MakeStar(t.pos, t.color, 30f, 100f, 20);
            v.title.text = t.title;
            v.line = UiKit.MakeLine("Path", lineLayer, t.from, t.pos, 5f, PathGold);
            takenViews.Add(v);
        }

        // New branches grow from the tip, pointing away from the spirit with a slight curl,
        // so the path spirals outward and never folds back over itself.
        Vector2 tip = taken.Count > 0 ? taken[taken.Count - 1].pos : Vector2.zero;
        float baseAngle = taken.Count > 0 ? Mathf.Atan2(tip.y, tip.x) * Mathf.Rad2Deg + 25f : 90f;
        for (int i = 0; i < offer.Count; i++)
        {
            float a = (baseAngle + (i - (offer.Count - 1) * 0.5f) * Spread) * Mathf.Deg2Rad;
            Vector2 pos = tip + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Branch;
            var v = MakeStar(pos, offer[i].color, 42f, 150f, 26);
            v.title.text = offer[i].title;
            v.kind.text = offer[i].kind.ToUpperInvariant();
            v.kind.color = offer[i].color;
            v.line = UiKit.MakeLine("Branch", lineLayer, tip, pos, 3f, new Color(1f, 1f, 1f, 0.3f));
            v.line.rectTransform.localScale = new Vector3(0f, 1f, 1f);
            v.root.localScale = Vector3.zero;
            options.Add(v);
        }

        ring = UiKit.MakeDisc("Ring", starLayer, Color.clear, 60f, true);

        // Fit everything (centre, path, new stars) into the map area above the info text.
        Vector2 min = Vector2.zero, max = Vector2.zero;
        foreach (var t in taken) { min = Vector2.Min(min, t.pos); max = Vector2.Max(max, t.pos); }
        foreach (var v in options) { min = Vector2.Min(min, v.pos); max = Vector2.Max(max, v.pos); }
        Vector2 size = max - min + new Vector2(320f, 260f);
        float fit = Mathf.Min(1f, (ViewSize.x - 80f) / size.x, (ViewSize.y - 80f) / size.y);
        targetScale = Mathf.Max(MinMapScale, fit);
        Vector2 focus = (min + max) * 0.5f;
        if (fit < MinMapScale)
        {
            Vector2 fMin = tip, fMax = tip;
            foreach (var v in options) { fMin = Vector2.Min(fMin, v.pos); fMax = Vector2.Max(fMax, v.pos); }
            focus = (fMin + fMax) * 0.5f;
        }
        targetPos = -focus * targetScale;
        panLimit = size * 0.5f * targetScale;
        pan = Vector2.zero;
    }

    void UpdatePan(float dt)
    {
        var mouse = Mouse.current;
        var pad = Gamepad.current;
        if (mouse != null && mouse.rightButton.isPressed) pan += mouse.delta.ReadValue() / Mathf.Max(0.01f, canvas.scaleFactor);
        if (pad != null) pan -= pad.rightStick.ReadValue() * 700f * dt;
        pan = Vector2.Max(-panLimit, Vector2.Min(panLimit, pan));
    }

    StarView MakeStar(Vector2 pos, Color color, float coreSize, float haloSize, int fontSize)
    {
        var v = new StarView { pos = pos };
        v.root = UiKit.MakeRect("Star", starLayer);
        UiKit.Place(v.root, pos, new Vector2(coreSize, coreSize));
        v.group = v.root.gameObject.AddComponent<CanvasGroup>();
        v.halo = UiKit.MakeDisc("Halo", v.root, new Color(color.r, color.g, color.b, 0.35f), haloSize, true);
        v.core = UiKit.MakeDisc("Core", v.root, color, coreSize);
        v.title = UiKit.MakeText("Title", v.root, fontSize, TextAnchor.MiddleCenter);
        UiKit.Place(v.title.rectTransform, new Vector2(0f, -coreSize * 0.5f - fontSize * 0.9f), new Vector2(320f, fontSize * 1.4f));
        v.kind = UiKit.MakeText("Kind", v.root, 16, TextAnchor.MiddleCenter);
        UiKit.Place(v.kind.rectTransform, new Vector2(0f, coreSize * 0.5f + 18f), new Vector2(260f, 24f));
        return v;
    }

    void SetMode(Mode m)
    {
        mode = m;
        modeT = 0f;
        bool slot = m == Mode.Slot;
        slotTitle.enabled = slot;
        foreach (var v in slots) v.SetVisible(slot);
        hint.text = slot ? "A / D or mouse: pick a slot  ·  E / click: replace  ·  Esc: back"
                         : m == Mode.Choose ? "A / D or mouse: pick a star  ·  E / Space / click: light it  ·  Right-drag / right stick: move map" : "";
        if (!slot) return;
        slotTitle.text = "Which skill should " + offer[selected].title + " replace?";
        slotSelected = 0;
        for (int i = 0; i < slots.Length && i < skills.SlotCount; i++) slots[i].Fill(SpiritSkills.DisplayName(skills.SlotSkill(i)));
    }

    void Update()
    {
        if (!open) return;
        float dt = Time.unscaledDeltaTime;
        openT += dt;
        modeT += dt;

        float o = Mathf.Clamp01(openT / 0.3f);
        overlay.color = new Color(Night.r, Night.g, Night.b, Night.a * (1f - (1f - o) * (1f - o)));
        if (backdrop.sprite) backdrop.color = new Color(1f, 1f, 1f, 1f - (1f - o) * (1f - o));
        for (int i = 0; i < dustDots.Length; i++)
            dustDots[i].color = new Color(0.8f, 0.9f, 1f, o * (0.25f + 0.3f * Mathf.Sin(Time.unscaledTime * 1.7f + dustPhase[i])));
        header.color = new Color(1f, 1f, 1f, o);

        UpdatePan(dt);
        mapScale = Mathf.Lerp(mapScale, targetScale, 1f - Mathf.Exp(-6f * dt));
        mapPos = Vector2.Lerp(mapPos, targetPos + pan, 1f - Mathf.Exp(-10f * dt));
        map.localScale = Vector3.one * mapScale;
        map.anchoredPosition = mapPos;

        // The run so far lights up star by star.
        for (int i = 0; i < takenViews.Count; i++)
        {
            float a = Mathf.Clamp01((openT - 0.1f - i * 0.05f) / 0.15f);
            takenViews[i].group.alpha = a;
            takenViews[i].line.color = new Color(PathGold.r, PathGold.g, PathGold.b, a * 0.9f);
            takenViews[i].title.color = new Color(1f, 1f, 1f, 0.45f * a);
        }

        float grow = 0.15f + takenViews.Count * 0.05f; // new branches start after the old path is lit
        if (mode == Mode.Chosen) AnimateChosen(dt);
        else
        {
            if (Time.frameCount != openedFrame && openT > grow + 0.2f) HandleInput();
            for (int i = 0; i < options.Count; i++) AnimateOption(options[i], dt, openT - grow - i * 0.07f, i == selected);
            if (mode == Mode.Slot)
                for (int i = 0; i < slots.Length; i++) slots[i].Animate(dt, modeT - i * 0.04f, i == slotSelected);
        }
    }

    void AnimateOption(StarView v, float dt, float t, bool isSelected)
    {
        float lineT = Mathf.Clamp01(t / 0.25f);
        v.line.rectTransform.localScale = new Vector3(1f - (1f - lineT) * (1f - lineT), 1f, 1f);
        float e = Mathf.Clamp01((t - 0.18f) / 0.25f);
        float back = 1f + 2.4f * Mathf.Pow(e - 1f, 3f) + 1.4f * Mathf.Pow(e - 1f, 2f); // pop with overshoot
        v.scale = Mathf.Lerp(v.scale, isSelected ? 1.35f : 1f, 1f - Mathf.Exp(-14f * dt));
        v.root.localScale = Vector3.one * v.scale * back;
        var hc = v.halo.color;
        hc.a = isSelected ? 0.45f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f) : 0.18f;
        v.halo.color = hc;
        v.title.color = new Color(1f, 1f, 1f, isSelected ? 1f : 0.5f);
        var kc = v.kind.color;
        kc.a = isSelected ? 1f : 0.5f;
        v.kind.color = kc;
        v.line.color = new Color(1f, 1f, 1f, isSelected ? 0.6f : 0.22f);
        if (isSelected) ShowInfo(offer[selected]);
    }

    void ShowInfo(SpiritLevel.Card card)
    {
        infoKind.text = card.kind.ToUpperInvariant();
        infoKind.color = card.color;
        infoTitle.text = card.title;
        infoDesc.text = card.description;
    }

    void HandleInput()
    {
        var input = UiKit.ReadMenuInput();
        int step = input.move + input.moveY;
        if (mode == Mode.Choose)
        {
            if (step != 0) selected = (selected + step + options.Count) % options.Count;
            bool clicked = false;
            for (int i = 0; i < options.Count; i++)
            {
                if (!UiKit.MouseNear(options[i].root, 70f)) continue;
                if (UiKit.MouseMoved || UiKit.MouseClicked) selected = i;
                clicked = UiKit.MouseClicked;
            }
            if (!input.confirm && !clicked) return;
            var card = offer[selected];
            if (card.newSkill != SpiritSkills.Skill.None && skills.EmptySlot < 0) { SetMode(Mode.Slot); return; }
            Choose(skills.EmptySlot);
        }
        else
        {
            int n = Mathf.Min(slots.Length, skills.SlotCount);
            if (input.move != 0) slotSelected = (slotSelected + input.move + n) % n;
            bool clicked = false;
            for (int i = 0; i < n; i++)
            {
                if (!UiKit.MouseInside(slots[i].Root)) continue;
                if (UiKit.MouseMoved || UiKit.MouseClicked) slotSelected = i;
                clicked = UiKit.MouseClicked;
            }
            if (input.back) { SetMode(Mode.Choose); return; }
            if (input.confirm || clicked) Choose(slotSelected);
        }
    }

    void Choose(int slot)
    {
        var card = offer[selected];
        if (card.newSkill != SpiritSkills.Skill.None) skills.SetSlot(slot, card.newSkill);
        else card.apply?.Invoke();
        SetMode(Mode.Chosen);

        var v = options[selected];
        v.line.rectTransform.localScale = Vector3.one;
        v.line.rectTransform.sizeDelta = new Vector2(v.line.rectTransform.sizeDelta.x, 5f);
        ring.rectTransform.anchoredPosition = v.pos;
        ring.rectTransform.SetAsLastSibling();
        for (int i = 0; i < 12; i++)
        {
            var spark = UiKit.MakeDisc("Spark", starLayer, card.color, 12f, true).rectTransform;
            spark.anchoredPosition = v.pos;
            float a = i / 12f * Mathf.PI * 2f + Random.value * 0.4f;
            sparks.Add(spark);
            sparkVel.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(250f, 520f));
        }
        Vector2 from = taken.Count > 0 ? taken[taken.Count - 1].pos : Vector2.zero;
        taken.Add(new Taken { pos = v.pos, from = from, color = card.color, title = card.title });
    }

    // The chosen star flashes and sends a ring and sparks; its branch turns gold, the others fade.
    void AnimateChosen(float dt)
    {
        float t = Mathf.Clamp01(modeT / ChosenTime);
        for (int i = 0; i < options.Count; i++)
        {
            var v = options[i];
            if (i == selected)
            {
                float f = Mathf.Clamp01(modeT / 0.25f);
                v.root.localScale = Vector3.one * Mathf.Lerp(2f, 1.2f, f);
                v.core.color = Color.Lerp(Color.white, offer[i].color, f);
                v.line.color = Color.Lerp(Color.white, PathGold, f);
                continue;
            }
            v.group.alpha = Mathf.Max(0f, 1f - modeT * 5f);
            v.line.color = new Color(1f, 1f, 1f, 0.22f * v.group.alpha);
        }
        float r = Mathf.Clamp01(modeT / 0.45f);
        ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(60f, 420f, 1f - (1f - r) * (1f - r));
        var c = offer[selected].color;
        ring.color = new Color(c.r, c.g, c.b, 0.6f * (1f - r));
        for (int i = 0; i < sparks.Count; i++)
        {
            sparkVel[i] *= Mathf.Exp(-4f * dt);
            sparks[i].anchoredPosition += sparkVel[i] * dt;
            var img = sparks[i].GetComponent<Image>();
            img.color = new Color(c.r, c.g, c.b, 1f - t);
        }
        if (modeT >= ChosenTime) Close();
    }

    void Close()
    {
        open = false;
        canvas.enabled = false;
        UiKit.SetMenuOpen(false);
        var level = SpiritLevel.Instance;
        if (level && level.Spirit) level.Spirit.Flare(6f);
        CameraFeel.Kick(1.5f);
        PlayerHUD.ShowBanner(offer[selected].title, 1.2f);
    }

    void OnDestroy()
    {
        if (open) HitStop.Paused = false;
    }

    class SlotView
    {
        readonly RectTransform root;
        readonly Image frame;
        readonly Text skill;
        float scale = 1f;

        public RectTransform Root => root;

        public SlotView(Transform parent, string key, Vector2 pos)
        {
            frame = UiKit.MakeImage("Slot_" + key, parent, Color.gray);
            root = frame.rectTransform;
            UiKit.Place(root, pos, new Vector2(140f, 80f));
            UiKit.Stretch(UiKit.MakeImage("Inner", root, new Color(0.06f, 0.07f, 0.1f, 0.95f)).rectTransform, 4f);
            var k = UiKit.MakeText("Key", root, 30, TextAnchor.MiddleCenter);
            UiKit.Place(k.rectTransform, new Vector2(0f, 14f), new Vector2(130f, 40f));
            k.text = key;
            skill = UiKit.MakeText("Skill", root, 20, TextAnchor.MiddleCenter);
            UiKit.Place(skill.rectTransform, new Vector2(0f, -20f), new Vector2(130f, 30f));
        }

        public void SetVisible(bool on) => root.gameObject.SetActive(on);
        public void Fill(string skillName) => skill.text = skillName;

        public void Animate(float dt, float enterTime, bool isSelected)
        {
            float e = Mathf.Clamp01(enterTime / 0.15f);
            scale = Mathf.Lerp(scale, isSelected ? 1.15f : 1f, 1f - Mathf.Exp(-14f * dt));
            root.localScale = Vector3.one * scale * e;
            frame.color = isSelected ? new Color(1f, 0.35f, 0.3f) : new Color(0.4f, 0.4f, 0.4f);
            // The skill about to be replaced turns red.
            skill.color = isSelected ? new Color(1f, 0.5f, 0.45f) : Color.white;
        }
    }
}
