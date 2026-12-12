using System;
using UnityEngine;

public enum Rarity { Common, Rare, Legendary }

// One passive upgrade sold in shops. Values match the GDD shop table.
public class ShopItem
{
    public string id, name, description;
    public Rarity rarity;
    public int price, max;
    public Action<PlayerUpgrades> apply;
}

public static class ShopCatalog
{
    // Chance of each rarity when a shop slot is rolled.
    public static readonly float[] RarityWeights = { 0.6f, 0.3f, 0.1f };

    public static readonly ShopItem[] All =
    {
        new ShopItem { id = "iron_heart", name = "Iron Heart", description = "Max health +20", rarity = Rarity.Common, price = 40, max = 3,
                       apply = u => u.Vitals.AddMaxHealth(20f) },
        new ShopItem { id = "sharp_blade", name = "Sharp Blade", description = "Attack damage +10%", rarity = Rarity.Common, price = 50, max = 3,
                       apply = u => u.Combat.DamageMultiplier += 0.1f },
        new ShopItem { id = "light_step", name = "Light Step", description = "Dash recharge time -15%", rarity = Rarity.Common, price = 40, max = 2,
                       apply = u => u.Motor.DashRechargeScale *= 0.85f },
        new ShopItem { id = "magnet", name = "Magnet", description = "Gold pickup range x2", rarity = Rarity.Common, price = 30, max = 1,
                       apply = u => u.Wallet.MagnetRange *= 2f },
        new ShopItem { id = "thick_shield", name = "Thick Shield", description = "Max shield +20", rarity = Rarity.Rare, price = 70, max = 2,
                       apply = u => u.Vitals.AddMaxShield(20f) },
        new ShopItem { id = "energy_crystal", name = "Energy Crystal", description = "Energy regen +25%", rarity = Rarity.Rare, price = 70, max = 2,
                       apply = u => u.Vitals.EnergyGainMultiplier += 0.25f },
        new ShopItem { id = "greed", name = "Greed", description = "Gold drops +25%", rarity = Rarity.Rare, price = 60, max = 2,
                       apply = u => u.Wallet.DropMultiplier += 0.25f },
        new ShopItem { id = "lone_wolf", name = "Lone Wolf", description = "Without the spirit: speed +10%, damage +15%", rarity = Rarity.Rare, price = 80, max = 1,
                       apply = u => { u.Motor.SpiritlessSpeedBonus += 0.1f; u.Combat.SpiritlessDamageBonus += 0.15f; } },
        new ShopItem { id = "blood_bond", name = "Blood Bond", description = "3% of the damage you deal heals you", rarity = Rarity.Legendary, price = 120, max = 1,
                       apply = u => u.Combat.Lifesteal += 0.03f },
        new ShopItem { id = "master_reflex", name = "Master Reflex", description = "Perfect dodge window +40%", rarity = Rarity.Legendary, price = 110, max = 1,
                       apply = u => u.Feedback.PerfectWindowScale += 0.4f },
    };

    public static Color RarityColor(Rarity r) => r switch
    {
        Rarity.Common => new Color(0.85f, 0.85f, 0.85f),
        Rarity.Rare => new Color(0.31f, 0.64f, 1f),
        _ => new Color(1f, 0.69f, 0.19f),
    };

    public static string RarityName(Rarity r) => r switch
    {
        Rarity.Common => "Common",
        Rarity.Rare => "Rare",
        _ => "Legendary",
    };
}
