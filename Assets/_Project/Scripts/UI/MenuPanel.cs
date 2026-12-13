using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MenuPanel : MonoBehaviour
{
    public class Item
    {
        public string label;
        public Action press;
        public Func<float> get;
        public Action<float> set;
        public float min, max = 1f, step = 0.05f;
        public Func<float, string> format;
        public Func<bool> getToggle;
        public Action<bool> setToggle;
        public Func<string> getText;
        public bool IsText => getText != null;
        public bool opensControls;
        public bool IsSlider => get != null;
        public bool IsToggle => getToggle != null;
    }

    class Row
    {
        public Item item;
        public RectTransform rect, bar, knob;
        public Image back, fill;
        public Text label, value;
    }

    public static readonly Color Dark = new Color(0.09f, 0.08f, 0.07f, 0.94f);
    public static readonly Color DarkSelected = new Color(0.2f, 0.16f, 0.1f, 0.98f);
    public static readonly Color Brass = new Color32(0xE8, 0xC4, 0x6A, 0xFF);
    public static readonly Color Light = new Color32(0xFF, 0xF1, 0xB0, 0xFF);

    const float Width = 820f, Height = 72f, Gap = 84f, Track = 300f;

    readonly List<Row> rows = new List<Row>();
    int selected;
    Row dragging;
    MenuPanel sub, controls;
    float rowHeight = Height;

    public static MenuPanel Create(string name, Transform parent, IList<Item> items, float top, float gap = Gap, float height = Height)
    {
        var rect = UiKit.MakeRect(name, parent);
        UiKit.Place(rect, Vector2.zero, new Vector2(Width, 900f));
        var panel = rect.gameObject.AddComponent<MenuPanel>();
        panel.rowHeight = height;
        for (int i = 0; i < items.Count; i++) panel.AddRow(items[i], top - i * gap);
        return panel;
    }

    public void OpenSub(MenuPanel panel)
    {
        sub = panel;
        foreach (var r in rows) r.rect.gameObject.SetActive(false);
        sub.gameObject.SetActive(true);
    }

    public bool Back()
    {
        if (ControlBindings.Busy) return true;
        if (!sub || !sub.gameObject.activeSelf) return false;
        CloseSub();
        return true;
    }

    void OnDisable() => ControlBindings.Cancel();

    public void CloseSub()
    {
        if (sub) sub.gameObject.SetActive(false);
        sub = null;
        foreach (var r in rows) r.rect.gameObject.SetActive(true);
    }

    void AddRow(Item item, float y)
    {
        var row = new Row { item = item };
        row.back = UiKit.MakeImage(item.label, transform, Color.white);
        row.back.sprite = UiKit.Art("Button");
        row.back.type = Image.Type.Sliced;
        row.rect = row.back.rectTransform;
        UiKit.Place(row.rect, new Vector2(0f, y), new Vector2(Width, rowHeight));
        bool hasValue = item.IsSlider || item.IsToggle || item.IsText;
        row.label = UiKit.MakeText("Label", row.rect, 28, hasValue ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
        UiKit.Place(row.label.rectTransform, hasValue ? new Vector2(-Width * 0.5f + 200f, 0f) : Vector2.zero, new Vector2(hasValue ? 340f : Width, rowHeight));
        row.label.text = item.label;
        row.label.color = Light;
        if (item.IsSlider)
        {
            var barBack = UiKit.MakeImage("Bar", row.rect, Color.white);
            barBack.sprite = UiKit.Art("SliderBar");
            barBack.SetNativeSize();
            row.bar = barBack.rectTransform;
            row.bar.anchoredPosition = new Vector2(120f, 0f);
            row.fill = UiKit.MakeImage("Fill", row.bar, Color.white);
            row.fill.sprite = UiKit.Art("SliderFill");
            row.fill.raycastTarget = false;
            var f = row.fill.rectTransform;
            f.pivot = new Vector2(0f, 0.5f);
            UiKit.Place(f, new Vector2(-Track * 0.5f, 0f), new Vector2(0f, 12f));
            var knob = UiKit.MakeImage("Knob", row.bar, Color.white);
            knob.sprite = UiKit.Art("SliderKnob");
            knob.SetNativeSize();
            knob.raycastTarget = false;
            row.knob = knob.rectTransform;
        }
        if (hasValue)
        {
            row.value = UiKit.MakeText("Value", row.rect, 26, TextAnchor.MiddleRight);
            float valueWidth = item.IsText ? 300f : 100f;
            UiKit.Place(row.value.rectTransform, new Vector2(Width * 0.5f - 32f - valueWidth * 0.5f, 0f), new Vector2(valueWidth, rowHeight));
            row.value.color = Brass;
        }
        rows.Add(row);
        Refresh(row);
    }

    void OnEnable()
    {
        if (sub) CloseSub();
        selected = 0;
        dragging = null;
        foreach (var r in rows) Refresh(r);
    }

    public void Tick(UiKit.MenuInput input)
    {
        ControlBindings.Tick();
        if (sub && sub.gameObject.activeSelf) { sub.Tick(input); return; }
        if (rows.Count == 0 || ControlBindings.Busy) { foreach (var r in rows) Refresh(r); return; }
        if (input.moveY != 0) selected = (selected + input.moveY + rows.Count) % rows.Count;

        var mouse = Mouse.current;
        if (UiKit.MouseMoved || UiKit.MouseClicked)
            for (int i = 0; i < rows.Count; i++)
                if (UiKit.MouseInside(rows[i].rect)) selected = i;

        var row = rows[selected];
        var item = row.item;
        if (input.move != 0) Change(row, input.move);
        if (input.confirm) Press(row);

        if (UiKit.MouseClicked && UiKit.MouseInside(row.rect))
        {
            if (item.IsSlider) { if (OverBar(row, mouse.position.ReadValue())) dragging = row; }
            else Press(row);
        }
        if (dragging != null)
        {
            if (mouse == null || !mouse.leftButton.isPressed) dragging = null;
            else Drag(dragging, mouse.position.ReadValue());
        }

        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            bool on = i == selected;
            if (r.item.IsText) Refresh(r);
            r.back.sprite = UiKit.Art(on ? "ButtonSelected" : "Button");
            r.label.color = on ? Brass : Light;
            float scale = Mathf.Lerp(r.rect.localScale.x, on ? 1.05f : 1f, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            r.rect.localScale = new Vector3(scale, scale, 1f);
        }
    }

    void Press(Row row)
    {
        var item = row.item;
        if (item.opensControls) { Sfx.Play("blip", 0.5f, 1f, 0f); OpenSub(controls ? controls : controls = Create("Controls", transform, ControlItems(CloseSub), 360f, 54f, 48f)); return; }
        if (item.IsToggle) { item.setToggle(!item.getToggle()); Refresh(row); Sfx.Play("blip", 0.5f, 1.2f, 0f); }
        else if (item.press != null) { Sfx.Play("blip", 0.5f, 1f, 0f); item.press(); }
    }

    void Change(Row row, int dir)
    {
        var item = row.item;
        if (item.IsToggle) { Press(row); return; }
        if (!item.IsSlider) return;
        item.set(Mathf.Clamp(item.get() + dir * item.step, item.min, item.max));
        Refresh(row);
        Sfx.Play("blip", 0.4f, 0.9f + 0.4f * Mathf.InverseLerp(item.min, item.max, item.get()), 0f);
    }

    bool OverBar(Row row, Vector2 screen) =>
        RectTransformUtility.ScreenPointToLocalPointInRectangle(row.bar, screen, null, out var local) && local.x >= -Track * 0.5f - 30f;

    void Drag(Row row, Vector2 screen)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(row.bar, screen, null, out var local)) return;
        float t = Mathf.Clamp01(local.x / Track + 0.5f);
        var item = row.item;
        float v = Mathf.Lerp(item.min, item.max, t);
        item.set(Mathf.Round(v / item.step) * item.step);
        Refresh(row);
    }

    void Refresh(Row row)
    {
        var item = row.item;
        if (item.IsSlider)
        {
            float v = item.get();
            float w = Mathf.Round(Mathf.InverseLerp(item.min, item.max, v) * Track / 4f) * 4f;
            row.fill.rectTransform.sizeDelta = new Vector2(w, 12f);
            row.knob.anchoredPosition = new Vector2(w - Track * 0.5f, 0f);
            row.value.text = item.format != null ? item.format(v) : Mathf.RoundToInt(v * 100f) + "%";
        }
        else if (item.IsToggle) row.value.text = item.getToggle() ? "On" : "Off";
        else if (item.IsText) row.value.text = item.getText();
    }

    public static Item[] SettingsItems(Action back) => new[]
    {
        new Item { label = "Master Volume", get = () => GameSettings.Master, set = v => GameSettings.Master = v },
        new Item { label = "Music Volume", get = () => GameSettings.Music, set = v => GameSettings.Music = v },
        new Item { label = "Effects Volume", get = () => GameSettings.Effects, set = v => GameSettings.Effects = v },
        new Item { label = "Camera Sensitivity", get = () => GameSettings.Sensitivity, set = v => GameSettings.Sensitivity = v,
                   min = 0.2f, max = 3f, step = 0.1f, format = v => "x" + v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) },
        new Item { label = "Invert Camera Y", getToggle = () => GameSettings.InvertY, setToggle = v => GameSettings.InvertY = v },
        new Item { label = "Fullscreen", getToggle = () => GameSettings.Fullscreen, setToggle = v => GameSettings.Fullscreen = v },
        new Item { label = "Controls", opensControls = true },
        new Item { label = "Back", press = back },
    };

    static Item Bind(string label, string action, int index) => new Item
    {
        label = label,
        getText = () => ControlBindings.Display(action, index),
        press = () => ControlBindings.Rebind(action, index, null),
    };

    public static Item[] ControlItems(Action back) => new[]
    {
        Bind("Move Forward", "Move", 2),
        Bind("Move Back", "Move", 4),
        Bind("Move Left", "Move", 6),
        Bind("Move Right", "Move", 8),
        Bind("Jump", "Jump", 0),
        Bind("Dash", "Sprint", 0),
        Bind("Attack", "Attack", 1),
        Bind("Heavy Attack", "HeavyAttack", 1),
        Bind("Parry", "Parry", 0),
        Bind("Interact", "Interact", 0),
        Bind("Lock On", "LockOn", 0),
        Bind("Skill 1", "Skill1", 0),
        Bind("Skill 2", "Skill2", 0),
        new Item { label = "Reset to Defaults", press = ControlBindings.ResetAll },
        new Item { label = "Back", press = back },
    };
}
