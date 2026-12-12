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

    [SerializeField] Color goldColor = new Color(1f, 0.8f, 0.25f);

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
    float calmSince, barAlpha = 1f;
    SkillBox[] slotBoxes;
    Text prompt;
    float promptUntil;
    Text banner;
    float bannerUntil, bannerPop;
    Image fade;
    float fadeTarget, fadeSpeed;
    RectTransform compass;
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
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
        xpBar = new Bar(this, "Xp", new Vector2(150f, 30f), new Vector2(480f, 4f), new Color(0.5f, 1f, 0.95f));
        level = vitals ? vitals.GetComponent<SpiritLevel>() : null;
        if (level) level.LeveledUp += OnLeveledUp;
        slotBoxes = new[] { new SkillBox(this, "Q", new Vector2(-240f, 70f)), new SkillBox(this, "R", new Vector2(-150f, 70f)), new SkillBox(this, "F", new Vector2(-60f, 70f)) };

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

        // Compass marker to the spirit (spiritless only): a diamond on the top edge plus the distance.
        var marker = MakeImage("SpiritCompass", transform, shieldColor);
        compass = marker.rectTransform;
        compass.anchorMin = compass.anchorMax = new Vector2(0.5f, 1f);
        compass.sizeDelta = new Vector2(22f, 22f);
        compass.localRotation = Quaternion.Euler(0f, 0f, 45f);
        compassText = MakeText("Distance", transform, 20, TextAnchor.MiddleCenter);
        var cr = compassText.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 1f);
        cr.sizeDelta = new Vector2(120f, 30f);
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

        // Compass: horizontal position = angle between the camera's view and the spirit, clamped to the edges.
        bool showCompass = !bonded && spirit && mainCam;
        compass.gameObject.SetActive(showCompass);
        compassText.enabled = showCompass;
        if (!showCompass) return;
        Vector3 to = spirit.position - mainCam.transform.position;
        Vector3 fwd = mainCam.transform.forward;
        to.y = fwd.y = 0f;
        float angle = Vector3.SignedAngle(fwd, to, Vector3.up);
        float half = 1920f * 0.5f - 60f;
        float x = Mathf.Clamp(angle / 90f, -1f, 1f) * half;
        float pulse = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f);
        compass.anchoredPosition = new Vector2(x, -40f);
        compass.localScale = Vector3.one * pulse;
        compassText.rectTransform.anchoredPosition = new Vector2(x, -72f);
        compassText.text = Mathf.RoundToInt((spirit.position - vitals.transform.position).magnitude) + " m";
    }

    void Update()
    {
        if (!vitals) return;
        bool bonded = vitals.HasSpirit;
        health.Set(vitals.Health / vitals.MaxHealth, true);
        shield.Set(bonded ? vitals.Shield / vitals.MaxShield : 0f, bonded);
        energy.Set(vitals.MaxEnergy > 0f ? vitals.Energy / vitals.MaxEnergy : 0f, bonded);
        bool calm = vitals.Health >= vitals.MaxHealth && (!bonded || vitals.Shield >= vitals.MaxShield);
        if (!calm) calmSince = Time.unscaledTime;
        barAlpha = Mathf.MoveTowards(barAlpha, Time.unscaledTime - calmSince > 3f ? 0.35f : 1f, Time.unscaledDeltaTime * 2f);
        health.Alpha = shield.Alpha = energy.Alpha = xpBar.Alpha = barAlpha;
        frame.color = new Color(1f, 1f, 1f, barAlpha);

        // Low health: the bar pulses so it is felt without looking at the number.
        float hp = vitals.Health / vitals.MaxHealth;
        health.Pulse(hp < 0.3f ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f);

        if (skills)
        {
            for (int i = 0; i < slotBoxes.Length && i < skills.SlotCount; i++)
            {
                var s = skills.SlotSkill(i);
                slotBoxes[i].Set(skills.CooldownRatio(s), vitals.Energy >= skills.Cost(s), bonded, skills.IsActive(s));
            }
        }

        prompt.enabled = Time.unscaledTime < promptUntil;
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
        var shadow = go.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(2f, -2f);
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
        float pop;
        bool wasReady = true;

        public SkillBox(PlayerHUD hud, string key, Vector2 pos)
        {
            frame = MakeImage("Skill_" + key, hud.transform, new Color(0f, 0f, 0f, 0.55f));
            box = frame.rectTransform;
            box.anchorMin = box.anchorMax = new Vector2(1f, 0f);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = pos;
            box.sizeDelta = new Vector2(70f, 70f);
            iconColor = hud.shieldColor;
            icon = MakeImage("Icon", box, iconColor);
            Inset(icon.rectTransform, 8f);
            cooldownImage = MakeImage("Cooldown", box, new Color(0f, 0f, 0f, 0.7f));
            cooldown = cooldownImage.rectTransform;
            label = hud.MakeText("Key", box, 26, TextAnchor.MiddleCenter);
            Inset(label.rectTransform, 0f);
            label.text = key;
        }

        static void Inset(RectTransform r, float inset)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset);
            r.offsetMax = new Vector2(-inset, -inset);
        }

        public void Set(float cooldownRatio, bool affordable, bool bonded, bool active)
        {
            icon.color = bonded && affordable ? iconColor : Color.Lerp(iconColor, new Color(0.35f, 0.35f, 0.38f), 0.75f);
            // Dark overlay shrinks from the top as the cooldown runs out.
            cooldown.anchorMin = Vector2.zero;
            cooldown.anchorMax = new Vector2(1f, bonded ? Mathf.Clamp01(cooldownRatio) : 1f);
            cooldown.offsetMin = cooldown.offsetMax = Vector2.zero;

            bool ready = bonded && affordable && cooldownRatio <= 0f;
            if (ready && !wasReady) pop = 1f; // "ready" pop
            wasReady = ready;
            pop = Mathf.Lerp(pop, 0f, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            box.localScale = Vector3.one * (1f + 0.25f * pop);

            frame.color = Color.Lerp(new Color(0f, 0f, 0f, 0.55f), Color.white, pop * 0.8f);
            // Running (spin / frenzy): the frame throbs orange until it ends.
            if (active) frame.color = Color.Lerp(new Color(1f, 0.45f, 0.15f, 0.6f), new Color(1f, 0.7f, 0.3f, 1f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f));
            label.color = ready || active ? Color.white : new Color(1f, 1f, 1f, 0.4f);
        }
    }
}
