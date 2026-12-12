using System.Collections.Generic;
using UnityEngine;

// Passive upgrades bought this run, and the player parts they change.
public class PlayerUpgrades : MonoBehaviour
{
    public PlayerVitals Vitals { get; private set; }
    public PlayerMotor Motor { get; private set; }
    public PlayerCombat Combat { get; private set; }
    public PlayerWallet Wallet { get; private set; }
    public PlayerFeedback Feedback { get; private set; }

    readonly Dictionary<string, int> owned = new Dictionary<string, int>();

    void Awake()
    {
        Vitals = GetComponent<PlayerVitals>();
        Motor = GetComponent<PlayerMotor>();
        Combat = GetComponent<PlayerCombat>();
        Wallet = GetComponent<PlayerWallet>();
        Feedback = GetComponent<PlayerFeedback>();
    }

    public int Count(ShopItem item) => owned.TryGetValue(item.id, out int n) ? n : 0;
    public bool IsMaxed(ShopItem item) => Count(item) >= item.max;

    public void Grant(ShopItem item)
    {
        owned[item.id] = Count(item) + 1;
        item.apply(this);
    }
}
