using UnityEngine;
using UnityEngine.UI;

// Placeholder shop screen, built in code (Shop keeps the rules). A plain list: items top to bottom,
// a short description under each name, price on the right; the last row rerolls the shelf.
// Time stops and player controls are off while it is open.
// Keys: W/S or arrows (d-pad / stick) or mouse hover select, E/Space/Enter (A) or click buy,
// R (X) reroll, Esc/Backspace (B) close.
// Feel: rows slide in one after another, the selected row steps out, a purchase flashes and pops,
// a failed purchase shakes the row with a red price, a reroll flips the rows.
public class ShopUI : MonoBehaviour
{
    const float OpenTime = 0.22f, CloseTime = 0.12f, RowWidth = 920f, RowHeight = 118f, RowGap = 132f;
    static readonly Color Dark = new Color(0.09f, 0.08f, 0.07f, 0.96f);
    static readonly Color DarkSelected = new Color(0.16f, 0.14f, 0.11f, 0.98f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.25f);

    static ShopUI instance;
    public static bool IsOpen => instance && instance.shop != null;

    Shop shop;
    PlayerUpgrades upgrades;
    Canvas canvas;
    CanvasGroup group;
    Image overlay;
    RectTransform panel;
    Text goldText;
    Row[] rows;
    RerollRow reroll;
    int selected;
    float openT, closeT;
    bool closing;
    int openedFrame;
    float goldPop;

    int RowCount => shop.SlotCount + 1; // items, then the reroll row

    public static void Open(Shop s)
    {
        if (instance == null) instance = new GameObject("ShopUI").AddComponent<ShopUI>();
        instance.Show(s);
    }

    void Awake()
    {
        canvas = UiKit.MakeCanvas(gameObject, 10); // over the HUD
        group = gameObject.AddComponent<CanvasGroup>();

        overlay = UiKit.MakeImage("Overlay", transform, new Color(0f, 0f, 0f, 0f));
        UiKit.Stretch(overlay.rectTransform);

        panel = UiKit.MakeRect("Panel", transform);
        panel.sizeDelta = new Vector2(RowWidth, 900f);

        var title = UiKit.MakeText("Title", panel, 56, TextAnchor.MiddleLeft);
        UiKit.Place(title.rectTransform, new Vector2(-RowWidth * 0.5f + 230f, 390f), new Vector2(460f, 80f));
        title.text = "Shop";
        goldText = UiKit.MakeText("Gold", panel, 36, TextAnchor.MiddleRight);
        UiKit.Place(goldText.rectTransform, new Vector2(RowWidth * 0.5f - 200f, 390f), new Vector2(400f, 60f));
        goldText.color = Gold;
        var rule = UiKit.MakeImage("Rule", panel, new Color(1f, 0.8f, 0.25f, 0.35f));
        UiKit.Place(rule.rectTransform, new Vector2(0f, 345f), new Vector2(RowWidth, 3f));

        rows = new Row[3];
        for (int i = 0; i < rows.Length; i++) rows[i] = new Row(panel, i, new Vector2(0f, 255f - i * RowGap));
        reroll = new RerollRow(panel, new Vector2(0f, 255f - rows.Length * RowGap + 20f));

        var hint = UiKit.MakeText("Hint", panel, 22, TextAnchor.MiddleCenter);
        UiKit.Place(hint.rectTransform, new Vector2(0f, -330f), new Vector2(1200f, 40f));
        hint.text = "W / S or mouse: select  ·  E / Space / click: buy  ·  R: restock  ·  Esc: close";
        hint.color = new Color(1f, 1f, 1f, 0.5f);

        canvas.enabled = false;
    }

    void Show(Shop s)
    {
        shop = s;
        var wallet = PlayerWallet.Instance;
        upgrades = wallet ? wallet.GetComponent<PlayerUpgrades>() : null;
        UiKit.SetMenuOpen(true);

        selected = 0;
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].SetVisible(i < shop.SlotCount);
            if (i < shop.SlotCount) rows[i].Fill(shop.Stock(i), upgrades);
        }
        openT = 0f;
        closing = false;
        openedFrame = Time.frameCount; // the key that opened the shop must not buy
        canvas.enabled = true;
    }

    void Update()
    {
        if (shop == null) return;
        float dt = Time.unscaledDeltaTime;

        if (closing)
        {
            closeT += dt;
            float c = Mathf.Clamp01(closeT / CloseTime);
            group.alpha = 1f - c;
            panel.localScale = Vector3.one * Mathf.Lerp(1f, 0.97f, c);
            if (c >= 1f) Finish();
            return;
        }

        openT += dt;
        float o = Mathf.Clamp01(openT / OpenTime);
        group.alpha = 1f;
        panel.localScale = Vector3.one;
        overlay.color = new Color(0f, 0f, 0f, 0.7f * (1f - (1f - o) * (1f - o)));

        if (Time.frameCount != openedFrame && openT > 0.1f) HandleInput();

        var wallet = upgrades ? upgrades.Wallet : null;
        int gold = wallet ? wallet.Gold : 0;
        goldPop = Mathf.Lerp(goldPop, 0f, 1f - Mathf.Exp(-10f * dt));
        goldText.text = gold + " gold";
        goldText.rectTransform.localScale = Vector3.one * (1f + 0.2f * goldPop);

        for (int i = 0; i < shop.SlotCount; i++) rows[i].Animate(dt, openT - i * 0.05f, i == selected, gold);
        reroll.Animate(dt, openT - shop.SlotCount * 0.05f, selected == shop.SlotCount, shop.RerollCost, gold);
    }

    void HandleInput()
    {
        var input = UiKit.ReadMenuInput();
        int step = input.moveY + input.move;
        if (step != 0) selected = (selected + step + RowCount) % RowCount;

        bool clicked = false;
        for (int i = 0; i < RowCount; i++)
        {
            var r = i < shop.SlotCount ? rows[i].Root : reroll.Root;
            if (!UiKit.MouseInside(r)) continue;
            if (UiKit.MouseMoved || UiKit.MouseClicked) selected = i;
            clicked = UiKit.MouseClicked;
        }

        if (input.back) { closing = true; closeT = 0f; return; }
        if (input.extra) Reroll();
        else if (input.confirm || clicked)
        {
            if (selected == shop.SlotCount) Reroll();
            else Buy();
        }
    }

    void Buy()
    {
        var row = rows[selected];
        switch (shop.TryBuy(selected))
        {
            case Shop.BuyResult.Bought:
                row.Bought();
                goldPop = 1f;
                RefreshAll();
                break;
            case Shop.BuyResult.TooPoor:
                row.Refuse(true);
                break;
            default:
                row.Refuse(false);
                break;
        }
    }

    void Reroll()
    {
        if (!shop.TryReroll()) { reroll.Refuse(); return; }
        goldPop = 1f;
        reroll.Pop();
        for (int i = 0; i < shop.SlotCount; i++) rows[i].Flip(i * 0.05f, shop.Stock(i), upgrades);
    }

    void RefreshAll()
    {
        for (int i = 0; i < shop.SlotCount; i++) rows[i].Fill(shop.Stock(i), upgrades);
    }

    void Finish()
    {
        shop = null;
        canvas.enabled = false;
        UiKit.SetMenuOpen(false);
    }

    void OnDestroy()
    {
        if (shop != null) HitStop.Paused = false;
    }

    // Easing shared by the rows: slide in from the right with a slight overshoot.
    static float EnterOffset(float enterTime, out float alpha)
    {
        float e = Mathf.Clamp01(enterTime / 0.22f);
        alpha = e;
        float back = 1f + 2.2f * Mathf.Pow(e - 1f, 3f) + 1.2f * Mathf.Pow(e - 1f, 2f);
        return (1f - back) * 90f;
    }

    class Row
    {
        readonly RectTransform root;
        readonly CanvasGroup group;
        readonly Image frame, inner, strip;
        readonly Text rarity, title, description, owned, price;
        readonly Vector2 basePos;
        ShopItem item;
        Color rarityColor = Color.gray;
        float slide, pop, shake, priceFlash;
        float flipT = 1f, flipDelay;
        bool flipSwapped;
        ShopItem pendingItem;
        PlayerUpgrades pendingUpgrades;

        public RectTransform Root => root;

        public Row(RectTransform parent, int index, Vector2 pos)
        {
            frame = UiKit.MakeImage("Row" + index, parent, Color.gray);
            root = frame.rectTransform;
            UiKit.Place(root, pos, new Vector2(RowWidth, RowHeight));
            basePos = pos;
            group = root.gameObject.AddComponent<CanvasGroup>();
            inner = UiKit.MakeImage("Inner", root, Dark);
            UiKit.Stretch(inner.rectTransform, 3f);
            strip = UiKit.MakeImage("Rarity", root, Color.gray);
            UiKit.Place(strip.rectTransform, new Vector2(-RowWidth * 0.5f + 9f, 0f), new Vector2(12f, RowHeight - 6f));

            float textX = -RowWidth * 0.5f + 40f + 300f; // left column, 600 wide
            title = UiKit.MakeText("Name", root, 34, TextAnchor.MiddleLeft);
            UiKit.Place(title.rectTransform, new Vector2(textX, 26f), new Vector2(600f, 44f));
            description = UiKit.MakeText("Desc", root, 22, TextAnchor.UpperLeft);
            UiKit.Place(description.rectTransform, new Vector2(textX, -22f), new Vector2(600f, 56f));
            description.color = new Color(1f, 1f, 1f, 0.72f);

            float rightX = RowWidth * 0.5f - 130f;
            rarity = UiKit.MakeText("RarityName", root, 16, TextAnchor.MiddleRight);
            UiKit.Place(rarity.rectTransform, new Vector2(rightX, 38f), new Vector2(220f, 24f));
            price = UiKit.MakeText("Price", root, 36, TextAnchor.MiddleRight);
            UiKit.Place(price.rectTransform, new Vector2(rightX, 2f), new Vector2(220f, 46f));
            owned = UiKit.MakeText("Owned", root, 18, TextAnchor.MiddleRight);
            UiKit.Place(owned.rectTransform, new Vector2(rightX, -36f), new Vector2(220f, 26f));
            owned.color = new Color(1f, 1f, 1f, 0.55f);
        }

        public void SetVisible(bool on) => root.gameObject.SetActive(on);

        public void Fill(ShopItem newItem, PlayerUpgrades upgrades)
        {
            item = newItem;
            if (item == null)
            {
                rarityColor = new Color(0.3f, 0.3f, 0.3f);
                rarity.text = "";
                title.text = "Sold";
                title.color = new Color(1f, 1f, 1f, 0.35f);
                description.text = "";
                owned.text = "";
                price.text = "";
                return;
            }
            rarityColor = ShopCatalog.RarityColor(item.rarity);
            rarity.text = ShopCatalog.RarityName(item.rarity).ToUpperInvariant();
            rarity.color = rarityColor;
            title.text = item.name;
            title.color = Color.white;
            description.text = item.description;
            owned.text = upgrades ? "Owned " + upgrades.Count(item) + " / " + item.max : "";
            price.text = item.price + " g";
        }

        public void Bought() => pop = 1f;

        public void Refuse(bool tooPoor)
        {
            shake = 1f;
            if (tooPoor) priceFlash = 1f;
        }

        public void Flip(float delay, ShopItem newItem, PlayerUpgrades upgrades)
        {
            flipT = 0f;
            flipDelay = delay;
            flipSwapped = false;
            pendingItem = newItem;
            pendingUpgrades = upgrades;
        }

        public void Animate(float dt, float enterTime, bool isSelected, int gold)
        {
            float enter = EnterOffset(enterTime, out float alpha);
            group.alpha = alpha;
            pop = Mathf.Lerp(pop, 0f, 1f - Mathf.Exp(-7f * dt));
            shake = Mathf.Lerp(shake, 0f, 1f - Mathf.Exp(-9f * dt));
            priceFlash = Mathf.Lerp(priceFlash, 0f, 1f - Mathf.Exp(-6f * dt));
            slide = Mathf.Lerp(slide, isSelected ? 1f : 0f, 1f - Mathf.Exp(-16f * dt));

            // Reroll flip: squash to nothing vertically, swap content, open back up.
            float scaleY = 1f;
            if (flipT < 1f)
            {
                if (flipDelay > 0f) flipDelay -= dt;
                else flipT = Mathf.Min(1f, flipT + dt / 0.22f);
                if (!flipSwapped && flipT >= 0.5f)
                {
                    flipSwapped = true;
                    Fill(pendingItem, pendingUpgrades);
                }
                scaleY = Mathf.Abs(Mathf.Cos(flipT * Mathf.PI));
            }

            float s = 1f + 0.06f * pop;
            root.localScale = new Vector3(s, s * scaleY, 1f);
            root.anchoredPosition = basePos + new Vector2(enter + slide * 18f + Mathf.Sin(Time.unscaledTime * 60f) * 14f * shake, 0f);

            Color border = Color.Lerp(new Color(0.25f, 0.23f, 0.2f), rarityColor, slide);
            border.a = 1f;
            frame.color = Color.Lerp(border, Color.white, pop);
            inner.color = Color.Lerp(Dark, DarkSelected, slide);
            strip.color = rarityColor;
            if (item != null)
            {
                Color priceColor = gold >= item.price ? Gold : new Color(1f, 1f, 1f, 0.4f);
                price.color = Color.Lerp(priceColor, new Color(1f, 0.25f, 0.2f), priceFlash);
            }
        }
    }

    // Last row: reroll the shelf.
    class RerollRow
    {
        readonly RectTransform root;
        readonly Image frame, inner;
        readonly Text label, cost;
        readonly Vector2 basePos;
        float slide, pop, shake;

        public RectTransform Root => root;

        public RerollRow(RectTransform parent, Vector2 pos)
        {
            frame = UiKit.MakeImage("Reroll", parent, Color.gray);
            root = frame.rectTransform;
            UiKit.Place(root, pos, new Vector2(RowWidth, 70f));
            basePos = pos;
            inner = UiKit.MakeImage("Inner", root, Dark);
            UiKit.Stretch(inner.rectTransform, 3f);
            label = UiKit.MakeText("Label", root, 28, TextAnchor.MiddleLeft);
            UiKit.Place(label.rectTransform, new Vector2(-RowWidth * 0.5f + 340f, 0f), new Vector2(600f, 40f));
            label.text = "Restock  (R)";
            cost = UiKit.MakeText("Cost", root, 30, TextAnchor.MiddleRight);
            UiKit.Place(cost.rectTransform, new Vector2(RowWidth * 0.5f - 130f, 0f), new Vector2(220f, 40f));
        }

        public void Pop() => pop = 1f;
        public void Refuse() => shake = 1f;

        public void Animate(float dt, float enterTime, bool isSelected, int price, int gold)
        {
            float enter = EnterOffset(enterTime, out float alpha);
            pop = Mathf.Lerp(pop, 0f, 1f - Mathf.Exp(-7f * dt));
            shake = Mathf.Lerp(shake, 0f, 1f - Mathf.Exp(-9f * dt));
            slide = Mathf.Lerp(slide, isSelected ? 1f : 0f, 1f - Mathf.Exp(-16f * dt));
            root.localScale = Vector3.one * (1f + 0.05f * pop);
            root.anchoredPosition = basePos + new Vector2(enter + slide * 18f + Mathf.Sin(Time.unscaledTime * 60f) * 14f * shake, 0f);
            Color border = Color.Lerp(new Color(0.25f, 0.23f, 0.2f), Gold, slide);
            frame.color = Color.Lerp(new Color(border.r, border.g, border.b, alpha), Color.white, pop);
            inner.color = Color.Lerp(Dark, DarkSelected, slide) * new Color(1f, 1f, 1f, alpha);
            bool canPay = gold >= price;
            cost.text = price + " g";
            cost.color = Color.Lerp(canPay ? Gold : new Color(1f, 1f, 1f, 0.4f), new Color(1f, 0.25f, 0.2f), shake) * new Color(1f, 1f, 1f, alpha);
            label.color = new Color(1f, 1f, 1f, (isSelected ? 1f : 0.7f) * alpha);
        }
    }
}
