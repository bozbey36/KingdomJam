using System.Collections.Generic;
using UnityEngine;

// A shop stand. Its stock is rolled the first time it opens and stays for the run; a sold slot stays empty.
// Each slot picks a rarity by weight (60 / 30 / 10 %), then a random item of it; no duplicates on one shelf,
// and items the player already has at max never appear. Reroll costs more each time at this shop.
public class Shop : Interactable
{
    [SerializeField] int slotCount = 3;
    [SerializeField] int rerollBaseCost = 20;
    [SerializeField] int rerollCostStep = 10;

    public override string Prompt => "Shop: E";
    public int SlotCount => slotCount;
    public int RerollCost => rerollBaseCost + rerolls * rerollCostStep;
    public ShopItem Stock(int slot) => stock[slot];

    ShopItem[] stock;
    int rerolls;

    public override void Interact(bool pressed, bool held)
    {
        if (!pressed) return;
        if (stock == null) Roll(Upgrades());
        ShopUI.Open(this);
    }

    public enum BuyResult { Bought, TooPoor, Unavailable }

    public BuyResult TryBuy(int slot)
    {
        var item = stock[slot];
        var upgrades = Upgrades();
        if (item == null || upgrades == null || upgrades.IsMaxed(item)) return BuyResult.Unavailable;
        if (!upgrades.Wallet.TrySpend(item.price)) return BuyResult.TooPoor;
        upgrades.Grant(item);
        stock[slot] = null;
        return BuyResult.Bought;
    }

    public bool TryReroll()
    {
        var upgrades = Upgrades();
        if (upgrades == null || !upgrades.Wallet.TrySpend(RerollCost)) return false;
        rerolls++;
        Roll(upgrades);
        return true;
    }

    void Roll(PlayerUpgrades upgrades)
    {
        stock = new ShopItem[slotCount];
        var taken = new List<ShopItem>();
        for (int i = 0; i < slotCount; i++)
        {
            stock[i] = Pick(upgrades, taken);
            if (stock[i] != null) taken.Add(stock[i]);
        }
    }

    static ShopItem Pick(PlayerUpgrades upgrades, List<ShopItem> taken)
    {
        // Rarity first, so legendaries stay rare however many commons exist.
        float r = Random.value;
        var rarity = r < ShopCatalog.RarityWeights[0] ? Rarity.Common : r < ShopCatalog.RarityWeights[0] + ShopCatalog.RarityWeights[1] ? Rarity.Rare : Rarity.Legendary;
        var pool = new List<ShopItem>();
        foreach (var item in ShopCatalog.All)
            if (item.rarity == rarity && Available(item, upgrades, taken)) pool.Add(item);
        if (pool.Count == 0) // nothing left of that rarity: any available item
            foreach (var item in ShopCatalog.All)
                if (Available(item, upgrades, taken)) pool.Add(item);
        return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
    }

    static bool Available(ShopItem item, PlayerUpgrades upgrades, List<ShopItem> taken) =>
        !taken.Contains(item) && (upgrades == null || !upgrades.IsMaxed(item));

    static PlayerUpgrades Upgrades() => PlayerWallet.Instance ? PlayerWallet.Instance.GetComponent<PlayerUpgrades>() : null;
}
