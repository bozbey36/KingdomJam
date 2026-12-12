using System;
using UnityEngine;

// The player's gold. Dropped by enemies and sanctuaries, spent in shops, all of it lost on death.
public class PlayerWallet : MonoBehaviour
{
    public static PlayerWallet Instance { get; private set; }

    [Tooltip("Coins fly to the player inside this range (shop item 'Magnet' doubles it).")]
    [SerializeField] float magnetRange = 4f;

    public int Gold { get; private set; }
    public float MagnetRange { get => magnetRange; set => magnetRange = value; }
    // Shop item 'Açgözlülük': drops are worth more.
    public float DropMultiplier { get; set; } = 1f;
    // (new total, change)
    public event Action<int, int> Changed;

    void Awake() => Instance = this;

    public void Add(int amount)
    {
        if (amount <= 0) return;
        Gold += amount;
        Changed?.Invoke(Gold, amount);
    }

    public bool TrySpend(int amount)
    {
        if (amount > Gold) return false;
        Gold -= amount;
        Changed?.Invoke(Gold, -amount);
        return true;
    }

    // Death: every carried coin is gone; bought items stay.
    public int LoseAll()
    {
        int lost = Gold;
        Gold = 0;
        if (lost > 0) Changed?.Invoke(0, -lost);
        return lost;
    }
}
