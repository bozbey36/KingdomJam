using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Placeholder HUD, built in code: health / shield / energy bars, two skill boxes, an interaction prompt.
// Ahmet's real UI can replace it; it only reads PlayerVitals and SpiritSkills, like this one does.
// Feel: bars drop instantly with a white flash and leave a "damage trail" that drains after a beat;
// skill boxes fill up while cooling down and pop when ready; low health pulses; spiritless greys out.
public class PlayerHUD : MonoBehaviour
{
    [SerializeField] PlayerVitals vitals;
    [SerializeField] SpiritSkills skills;
    [SerializeField] Color healthColor = new Color(0.89f, 0.27f, 0.23f);
    [SerializeField] Color shieldColor = new Color(0.31f, 0.89f, 0.82f);
    [SerializeField] Color energyColor = new Color(0.88f, 0.66f, 0.23f);
    [SerializeField] Color disabledColor = new Color(0.35f, 0.35f, 0.38f);

    [Tooltip("Spiritless: a marker at the top of the screen points to the spirit.")]
    [SerializeField] Transform spirit;
    [SerializeField] float cmPerUnit = 6f;

    [SerializeField] Color goldColor = new Color(1f, 0.8f, 0.25f);

    [Tooltip("Frame drawn over the bars: the gear and borders only, the slots cut out.")]
    [SerializeField] Sprite frameTopSprite;
    [SerializeField] Sprite skillFrameSprite;
    [Tooltip("Skill icons in SpiritSkills.Skill order: Push, Pull, Lift, Barrage, Frenzy.")]
    [SerializeField] Sprite[] skillIcons;
    [SerializeField] Sprite frameSprite, shieldSprite, shieldBackSprite, healthSprite, energySprite, energyBackSprite;

    SpiritLevel level;
    Bar xpBar;
    float levelPop;

    PlayerWallet wallet;
    RectTransform goldIcon;
    Text goldText;
    float shownGold, goldPop, goldUntil;
    bool goldLost;

    static PlayerHUD instance;
    Font font;
    Bar health, shield, energy;
    Image frame;
    SkillBox[] slotBoxes;
    Text prompt;
    float promptUntil;
    class Hint { public Text text; public Vector3 at; public float until; }
    const float HintRange = 5f;
    readonly Dictionary<Object, Hint> hints = new Dictionary<Object, Hint>();
    readonly Stack<Text> hintPool = new Stack<Text>();
    readonly List<Object> hintsDone = new List<Object>();
    Text banner;
    float bannerUntil, bannerPop;
    Image fade;
    float fadeTarget, fadeSpeed;
    RectTransform compass, compassTip;
    Text compassText;
    Camera mainCam;

    // Center-screen message. seconds <= 0 keeps it up.
    public static void ShowBanner(string text, float seconds)
    {
        if (!instance) return;
        instance.banner.text = text;
        instance.bannerUntil = seconds > 0f ? Time.unscaledTime + seconds : float.PositiveInfinity;
        instance.bannerPop = 1f;
    }

    // Full-screen black: 1 = black, 0 = clear.
    public static void Fade(float target, float seconds)
    {
        if (!instance) return;
        instance.fadeTarget = target;
        instance.fadeSpeed = 1f / Mathf.Max(0.01f, seconds);
    }

    // Puzzle pieces call this every frame while the player can interact with them.
    public static void ShowHint(Object owner, Vector3 world, string label, float range = HintRange)
    {
        if (!instance || !instance.vitals || string.IsNullOrEmpty(label)) return;
        float s = instance.vitals.transform.localScale.y;
        Vector3 d = world - instance.vitals.transform.position;
        if (Mathf.Abs(d.y) > 3f * s || new Vector2(d.x, d.z).sqrMagnitude > range * range * s * s) return;
        if (!instance.hints.TryGetValue(owner, out var h))
        {
            h = new Hint { text = instance.hintPool.Count > 0 ? instance.hintPool.Pop() : instance.MakeHint() };
            instance.hints[owner] = h;
        }
        h.text.text = label;
        h.at = world;
        h.until = Time.unscaledTime + 0.1f;
    }

    public static void ShowGold()
    {
        if (instance) instance.goldUntil = Mathf.Max(instance.goldUntil, Time.unscaledTime + 0.5f);
    }

    public static void ShowPrompt(string text)
    {
        if (!instance) return;
        instance.prompt.text = text;
        instance.promptUntil = Time.unscaledTime + 0.1f;
    }

    void Awake()
    {
        instance = this;
        font = UiKit.Font;
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        frame = MakeImage("Frame", transform, Color.white);
        frame.sprite = frameSprite;
        var fr0 = frame.rectTransform;
        fr0.anchorMin = fr0.anchorMax = fr0.pivot = Vector2.zero;
        fr0.anchoredPosition = new Vector2(40f, 40f);
        fr0.sizeDelta = new Vector2(640f, 120f);
        frame.enabled = frameSprite;
        health = new Bar(this, "Health", new Vector2(150f, 60f), new Vector2(480f, 35f), healthColor, healthSprite, shieldBackSprite);
        shield = new Bar(this, "Shield", new Vector2(150f, 60f), new Vector2(480f, 35f), shieldColor, shieldSprite, shieldBackSprite);
        shield.Overlay();
        energy = new Bar(this, "Energy", new Vector2(180f, 130f), new Vector2(425f, 10f), energyColor, energySprite, energyBackSprite);
        if (frameTopSprite)
        {
            var top = MakeImage("FrameTop", transform, Color.white);
            top.sprite = frameTopSprite;
            top.raycastTarget = false;
            var tr = top.rectTransform;
            tr.anchorMin = tr.anchorMax = tr.pivot = Vector2.zero;
            tr.anchoredPosition = fr0.anchoredPosition;
            tr.sizeDelta = fr0.sizeDelta;
        }
        xpBar = new Bar(this, "Xp", new Vector2(150f, 30f), new Vector2(480f, 4f), new Color(0.5f, 1f, 0.95f));
        level = vitals ? vitals.GetComponent<SpiritLevel>() : null;
        if (level) level.LeveledUp += OnLeveledUp;
        slotBoxes = new[] { new SkillBox(this, "Skill1", new Vector2(-152f, 72f)), new SkillBox(this, "Skill2", new Vector2(-62f, 72f)) };

        // Gold: coin diamond + count, above the bars.
        goldIcon = MakeImage("GoldIcon", transform, goldColor).rectTransform;
        goldIcon.anchorMin = goldIcon.anchorMax = Vector2.zero;
        goldIcon.anchoredPosition = new Vector2(72f, 185f);
        goldIcon.sizeDelta = new Vector2(18f, 18f);
        goldIcon.localRotation = Quaternion.Euler(0f, 0f, 45f);
        goldText = MakeText("Gold", transform, 30, TextAnchor.MiddleLeft);
        var gr = goldText.rectTransform;
        gr.anchorMin = gr.anchorMax = Vector2.zero;
        gr.pivot = new Vector2(0f, 0.5f);
        gr.anchoredPosition = new Vector2(94f, 185f);
        gr.sizeDelta = new Vector2(300f, 40f);
        wallet = vitals ? vitals.GetComponent<PlayerWallet>() : null;
        if (wallet) wallet.Changed += OnGoldChanged;

        prompt = MakeText("Prompt", transform, 30, TextAnchor.MiddleCenter);
        var pr = prompt.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
        pr.anchoredPosition = new Vector2(0f, 220f);
        pr.sizeDelta = new Vector2(600f, 50f);

        // Compass marker to the spirit (spiritless only): a diamond on screen plus the distance.
        var marker = MakeImage("SpiritCompass", transform, shieldColor);
        compass = marker.rectTransform;
        compass.anchorMin = compass.anchorMax = Vector2.zero;
        compass.sizeDelta = new Vector2(22f, 22f);
        compass.localRotation = Quaternion.Euler(0f, 0f, 45f);
        compassText = MakeText("Distance", transform, 20, TextAnchor.MiddleCenter);
        var cr = compassText.rectTransform;
        cr.anchorMin = cr.anchorMax = Vector2.zero;
        cr.sizeDelta = new Vector2(220f, 30f);
        compassTip = MakeImage("SpiritCompassTip", compass, shieldColor).rectTransform;
        compassTip.sizeDelta = new Vector2(10f, 10f);
        mainCam = Camera.main;

        banner = MakeText("Banner", transform, 56, TextAnchor.MiddleCenter);
        var br = banner.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.62f);
        br.sizeDelta = new Vector2(1200f, 200f);
        banner.enabled = false;

        // Last, so it covers everything.
        fade = MakeImage("Fade", transform, Color.black);
        var fr = fade.rectTransform;
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = fr.offsetMax = Vector2.zero;
        fade.color = new Color(0f, 0f, 0f, 0f);
    }

    void UpdateOverlays(bool bonded)
    {
        float dt = Time.unscaledDeltaTime;

        // Banner: pops in big, settles, fades out over its last 0.3 s.
        bool showBanner = Time.unscaledTime < bannerUntil;
        banner.enabled = showBanner;
        if (showBanner)
        {
            bannerPop = Mathf.Lerp(bannerPop, 0f, 1f - Mathf.Exp(-10f * dt));
            banner.rectTransform.localScale = Vector3.one * (1f + 0.3f * bannerPop);
            float left = bannerUntil - Time.unscaledTime;
            banner.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / 0.3f));
        }

        float a = Mathf.MoveTowards(fade.color.a, fadeTarget, fadeSpeed * dt);
        fade.color = new Color(0f, 0f, 0f, a);

        // Compass: sits on the spirit when visible, otherwise clamped to the screen edge pointing at it.
        bool showCompass = !bonded && spirit && mainCam;
        compass.gameObject.SetActive(showCompass);
        compassText.enabled = showCompass;
        if (!showCompass) return;
        Vector2 size = ((RectTransform)transform).rect.size;
        Vector3 vp = mainCam.WorldToViewportPoint(spirit.position);
        Vector2 p = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
        if (vp.z < 0f) p = -p;
        float hx = 0.5f - 50f / size.x, hy = 0.5f - 60f / size.y;
        bool onScreen = vp.z > 0f && Mathf.Abs(p.x) < hx && Mathf.Abs(p.y) < hy;
        if (!onScreen)
        {
            if (p.sqrMagnitude < 1e-6f) p = Vector2.down;
            p /= Mathf.Max(Mathf.Abs(p.x) / hx, Mathf.Abs(p.y) / hy);
        }
        Vector2 pos = (p + new Vector2(0.5f, 0.5f)) * size;
        Vector2 dir = p.normalized;
        float pulse = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f);
        compass.anchoredPosition = pos;
        compass.localScale = Vector3.one * pulse;
        compassTip.gameObject.SetActive(!onScreen);
        Vector2 local = Quaternion.Euler(0f, 0f, -45f) * (dir * 20f);
        compassTip.anchoredPosition = local;
        compassTip.anchorMin = compassTip.anchorMax = new Vector2(0.5f, 0.5f);
        compassText.rectTransform.anchoredPosition = pos + (onScreen ? new Vector2(0f, -30f) : -dir * 46f);
        Vector3 delta = spirit.position - vitals.transform.position;
        float cm = delta.magnitude * cmPerUnit;
        string dist = cm < 100f ? Mathf.RoundToInt(cm) + " cm" : (cm / 100f).ToString("0.0") + " m";
        float rise = delta.y * cmPerUnit;
        if (rise > 20f) dist += "  above";
        else if (rise < -20f) dist += "  below";
        compassText.text = dist;
    }

    void Update()
    {
        if (!vitals) return;
        bool bonded = vitals.HasSpirit;
        health.Set(vitals.Health / vitals.MaxHealth, true);
        shield.Set(bonded ? vitals.Shield / vitals.MaxShield : 0f, bonded);
        energy.Set(vitals.MaxEnergy > 0f ? vitals.Energy / vitals.MaxEnergy : 0f, bonded);

        // Low health: the bar pulses so it is felt without looking at the number.
        float hp = vitals.Health / vitals.MaxHealth;
        health.Pulse(hp < 0.3f ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f);

        if (skills)
        {
            for (int i = 0; i < slotBoxes.Length && i < skills.SlotCount; i++)
            {
                var s = skills.SlotSkill(i);
                slotBoxes[i].Set(skills.CooldownRatio(s), vitals.Energy >= skills.Cost(s), bonded, skills.IsActive(s), s == SpiritSkills.Skill.None, skillIcons != null && (int)s < skillIcons.Length ? skillIcons[(int)s] : null);
            }
        }

        prompt.enabled = Time.unscaledTime < promptUntil;
        UpdateHints();
        UpdateLevel(bonded);
        UpdateGold();
        UpdateOverlays(bonded);
    }

    void OnDestroy()
    {
        if (wallet) wallet.Changed -= OnGoldChanged;
        if (level) level.LeveledUp -= OnLeveledUp;
    }

    void OnLeveledUp(int newLevel) => levelPop = 1f;

    // XP bar greys out spiritless (no XP then); the level number pops and glows on a level-up.
    void UpdateLevel(bool bonded)
    {
        if (!level) return;
        xpBar.Set(level.Xp / level.NextXp, bonded);
        levelPop = Mathf.Lerp(levelPop, 0f, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
        xpBar.Pulse(levelPop);
    }

    void OnGoldChanged(int total, int delta)
    {
        goldUntil = Time.unscaledTime + 2.5f;
        goldPop = 1f;
        goldLost = delta < 0 && total == 0; // death: flash red as it drains
    }

    // The number counts toward the real value (fast), and the icon and text pop on every change.
    Text MakeHint()
    {
        var t = MakeText("Hint", transform, 26, TextAnchor.MiddleCenter);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
        t.rectTransform.sizeDelta = new Vector2(240f, 40f);
        t.rectTransform.SetSiblingIndex(0);
        t.color = new Color(1f, 0.82f, 0.35f);
        var arrow = MakeImage("Arrow", t.transform, t.color).rectTransform;
        arrow.sizeDelta = new Vector2(14f, 14f);
        arrow.anchoredPosition = new Vector2(0f, -26f);
        arrow.localRotation = Quaternion.Euler(0f, 0f, 45f);
        UiKit.AddOutline(arrow.gameObject);
        return t;
    }

    void UpdateHints()
    {
        Vector2 size = ((RectTransform)transform).rect.size;
        float bob = 8f * Mathf.Sin(Time.unscaledTime * 4f);
        Vector3 pulse = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 8f));
        hintsDone.Clear();
        foreach (var kv in hints)
        {
            var h = kv.Value;
            Vector3 vp = mainCam ? mainCam.WorldToViewportPoint(h.at) : Vector3.back;
            bool show = Time.unscaledTime < h.until;
            if (!show || !kv.Key) { hintsDone.Add(kv.Key); h.text.gameObject.SetActive(false); hintPool.Push(h.text); continue; }
            h.text.gameObject.SetActive(vp.z > 0f);
            h.text.rectTransform.anchoredPosition = new Vector2(vp.x * size.x, vp.y * size.y + bob);
            h.text.rectTransform.localScale = pulse;
        }
        foreach (var k in hintsDone) hints.Remove(k);
    }

    void UpdateGold()
    {
        if (!wallet) return;
        float dt = Time.unscaledDeltaTime;
        float diff = wallet.Gold - shownGold;
        shownGold = Mathf.Abs(diff) < 0.5f ? wallet.Gold : shownGold + diff * (1f - Mathf.Exp(-12f * dt));
        goldText.text = Mathf.RoundToInt(shownGold).ToString();
        float goldAlpha = Mathf.Clamp01((goldUntil - Time.unscaledTime) / 0.4f);
        goldPop = Mathf.Lerp(goldPop, 0f, 1f - Mathf.Exp(-9f * dt));
        float s = 1f + 0.3f * goldPop;
        goldIcon.localScale = Vector3.one * s;
        goldIcon.GetComponent<Image>().color = new Color(goldColor.r, goldColor.g, goldColor.b, goldAlpha);
        goldText.rectTransform.localScale = Vector3.one * (1f + 0.15f * goldPop);
        Color baseColor = Color.Lerp(Color.white, goldColor, 0.4f);
        Color gc = Color.Lerp(baseColor, goldLost ? new Color(1f, 0.3f, 0.25f) : Color.white, goldPop);
        gc.a = goldAlpha;
        goldText.color = gc;
        if (goldPop < 0.05f) goldLost = false;
    }

    Text MakeText(string name, Transform parent, int size, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = Color.white;
        UiKit.AddOutline(go);
        return t;
    }

    static Image MakeImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static void Stretch(RectTransform r, float right)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = new Vector2(right, 1f);
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    class Bar
    {
        readonly RectTransform fill, trail;
        readonly Image fillImage, background;
        readonly Color color, disabled;
        float shown, trailValue = 1f, trailDelayUntil, flash, pulse;
        readonly Image trailImage;
        Color backColor = new Color(0f, 0f, 0f, 0.55f), trailColor = new Color(1f, 1f, 1f, 0.6f);
        public float Alpha = 1f;
        bool first = true;

        readonly bool sprited;

        public Bar(PlayerHUD hud, string name, Vector2 pos, Vector2 size, Color c, Sprite fillSprite = null, Sprite trailSprite = null)
        {
            color = c;
            disabled = hud.disabledColor;
            background = MakeImage(name, hud.transform, new Color(0f, 0f, 0f, 0.55f));
            var r = background.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            trailImage = MakeImage("Trail", r, trailColor);
            trail = trailImage.rectTransform;
            fillImage = MakeImage("Fill", r, c);
            fill = fillImage.rectTransform;
            if (!fillSprite) return;
            sprited = true;
            color = Color.white;
            backColor = Color.clear;
            trailColor = new Color(1f, 1f, 1f, 0.85f);
            Sprited(fillImage, fillSprite);
            Sprited(trailImage, trailSprite);
        }

        static void Sprited(Image img, Sprite s)
        {
            img.sprite = s;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            Stretch(img.rectTransform, 1f);
        }

        public void Set(float ratio, bool active)
        {
            ratio = Mathf.Clamp01(ratio);
            float dt = Time.unscaledDeltaTime;
            if (first) { shown = trailValue = ratio; first = false; }

            if (ratio < shown - 0.001f)
            {
                // Drop: the fill snaps down, the trail waits, then drains.
                trailDelayUntil = Time.unscaledTime + 0.4f; // each new hit restarts the wait, so a combo reads as one chunk
                if (ratio < shown - 0.01f) flash = 1f;
                shown = ratio;
            }
            else shown = Mathf.Lerp(shown, ratio, 1f - Mathf.Exp(-8f * dt)); // rise smoothly

            if (trailValue < shown) trailValue = shown;
            else if (Time.unscaledTime > trailDelayUntil) trailValue = Mathf.Lerp(trailValue, shown, 1f - Mathf.Exp(-4f * dt));

            flash = Mathf.Lerp(flash, 0f, 1f - Mathf.Exp(-12f * dt));
            if (sprited)
            {
                fillImage.fillAmount = shown;
                trailImage.fillAmount = trailValue;
            }
            else
            {
                Stretch(fill, shown);
                Stretch(trail, trailValue);
            }
            Color baseColor = active ? color : disabled;
            Color f = Color.Lerp(Color.Lerp(baseColor, Color.white, flash), Color.white, pulse * 0.35f);
            f.a *= Alpha;
            fillImage.color = f;
            background.color = new Color(backColor.r, backColor.g, backColor.b, backColor.a * Alpha);
            trailImage.color = new Color(trailColor.r, trailColor.g, trailColor.b, trailColor.a * Alpha);
        }

        public void Pulse(float amount) => pulse = amount;

        public void Overlay() => backColor = Color.clear;
    }

    class SkillBox
    {
        readonly RectTransform box, cooldown;
        readonly Image frame, cooldownImage, icon;
        readonly Color iconColor;
        readonly Text label;
        readonly bool sprited;
        readonly string action;
        readonly Color baseColor;
        readonly float cooldownInset;
        float pop;
        bool wasReady = true;

        public SkillBox(PlayerHUD hud, string key, Vector2 pos)
        {
            action = key;
            sprited = hud.skillFrameSprite;
            baseColor = sprited ? Color.white : new Color(0f, 0f, 0f, 0.55f);
            frame = MakeImage("Skill_" + key, hud.transform, baseColor);
            frame.sprite = hud.skillFrameSprite;
            box = frame.rectTransform;
            box.anchorMin = box.anchorMax = new Vector2(1f, 0f);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = pos;
            box.sizeDelta = sprited ? new Vector2(80f, 76f) : new Vector2(70f, 70f);
            float inner = sprited ? 12f : 8f;
            iconColor = hud.shieldColor;
            icon = MakeImage("Icon", box, iconColor);
            Inset(icon.rectTransform, inner + 2f);
            icon.preserveAspect = true;
            cooldownImage = MakeImage("Cooldown", box, new Color(0f, 0f, 0f, 0.7f));
            cooldown = cooldownImage.rectTransform;
            cooldownInset = inner;
            label = hud.MakeText("Key", box, 22, TextAnchor.LowerCenter);
            var lr = label.rectTransform;
            lr.anchorMin = new Vector2(0f, 1f);
            lr.anchorMax = Vector2.one;
            lr.pivot = new Vector2(0.5f, 0f);
            lr.anchoredPosition = new Vector2(0f, 2f);
            lr.sizeDelta = new Vector2(0f, 28f);
        }

        static void Inset(RectTransform r, float inset)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset);
            r.offsetMax = new Vector2(-inset, -inset);
        }

        public void Set(float cooldownRatio, bool affordable, bool bonded, bool active, bool empty, Sprite iconSprite)
        {
            label.text = ControlBindings.KeyboardKey(action);
            icon.enabled = !empty;
            if (empty)
            {
                cooldownImage.enabled = false;
                box.localScale = Vector3.one;
                frame.color = baseColor;
                label.color = new Color(1f, 1f, 1f, 0.25f);
                return;
            }
            cooldownImage.enabled = true;
            icon.sprite = iconSprite;
            Color tint = iconSprite ? Color.white : iconColor;
            icon.color = bonded && affordable ? tint : Color.Lerp(tint, new Color(0.35f, 0.35f, 0.38f), 0.75f);
            // Dark overlay shrinks from the top as the cooldown runs out.
            cooldown.anchorMin = Vector2.zero;
            cooldown.anchorMax = new Vector2(1f, bonded ? Mathf.Clamp01(cooldownRatio) : 1f);
            cooldown.offsetMin = new Vector2(cooldownInset, cooldownInset);
            cooldown.offsetMax = new Vector2(-cooldownInset, -cooldownInset);

            bool ready = bonded && affordable && cooldownRatio <= 0f;
            if (ready && !wasReady) pop = 1f; // "ready" pop
            wasReady = ready;
            pop = Mathf.Lerp(pop, 0f, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            box.localScale = Vector3.one * (1f + 0.25f * pop);

            frame.color = sprited ? Color.Lerp(baseColor, new Color(1.3f, 1.3f, 1.3f), pop) : Color.Lerp(baseColor, Color.white, pop * 0.8f);
            // Running (spin / frenzy): the frame throbs orange until it ends.
            if (active) frame.color = Color.Lerp(new Color(1f, 0.45f, 0.15f, 0.6f), new Color(1f, 0.7f, 0.3f, 1f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f));
            label.color = ready || active ? Color.white : new Color(1f, 1f, 1f, 0.4f);
        }
    }
}
