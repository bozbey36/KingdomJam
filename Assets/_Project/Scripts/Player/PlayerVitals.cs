using System;
using UnityEngine;

// Health, shield and energy. Shield and energy come from the spirit; when the shield breaks the bond breaks.
[RequireComponent(typeof(PlayerMotor))]
public class PlayerVitals : MonoBehaviour
{
    [SerializeField] float maxHealth = 100f;
    [SerializeField] float maxShield = 100f;
    [SerializeField] float maxEnergy = 100f;
    [SerializeField] float shieldRegenDelay = 4f;
    [SerializeField] float shieldRegenPerSecond = 6f;
    [SerializeField] float energyRegenPerSecond = 4f;

    public float Health { get; private set; }
    public float Shield { get; private set; }
    public float Energy { get; private set; }
    public float MaxHealth => maxHealth;
    public float MaxShield => maxShield;
    public float MaxEnergy => maxEnergy;
    public bool HasSpirit => motor.HasSpirit;
    public bool IsInvulnerable => motor.IsDashing;

    // UI listens to Changed; gameplay listens to the bond events.
    public event Action Changed;
    public event Action BondBroken;
    public event Action BondRestored;
    public event Action Died;
    // amount, and whether the shield (true) or health (false) took it. Feel/feedback listens to this.
    public event Action<float, bool> Damaged;

    PlayerMotor motor;
    float lastCombatTime = float.NegativeInfinity;

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        Health = maxHealth;
        Shield = maxShield;
    }

    // Call when the player hits or is hit; shield only regenerates outside combat.
    public void MarkInCombat() => lastCombatTime = Time.time;

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || Health <= 0f) return;
        MarkInCombat();
        if (IsInvulnerable) return; // dash i-frames
        if (IntroCinematic.Cutscene) return;
        bool shieldHit = HasSpirit;
        if (HasSpirit)
        {
            Shield = Mathf.Max(0f, Shield - amount);
            if (Shield <= 0f) BreakBond();
        }
        else
        {
            Health = Mathf.Max(0f, Health - amount);
            if (Health <= 0f) Died?.Invoke();
        }
        Damaged?.Invoke(amount, shieldHit);
        Changed?.Invoke();
    }

    public void AddShield(float amount)
    {
        if (!HasSpirit) return;
        Shield = Mathf.Min(maxShield, Shield + amount);
        Changed?.Invoke();
    }

    public void AddEnergy(float amount)
    {
        if (!HasSpirit) return;
        Energy = Mathf.Min(maxEnergy, Energy + amount * EnergyGainMultiplier);
        Changed?.Invoke();
    }

    // Shop upgrades.
    public float EnergyGainMultiplier { get; set; } = 1f;
    // Level-up card 'Parlak ruh'.
    public float ShieldRegenScale { get; set; } = 1f;

    public void AddMaxHealth(float amount)
    {
        maxHealth += amount;
        Health += amount; // the new part comes filled
        Changed?.Invoke();
    }

    public void AddMaxShield(float amount)
    {
        maxShield += amount;
        if (HasSpirit) Shield += amount;
        Changed?.Invoke();
    }

    public void Heal(float amount)
    {
        if (amount <= 0f || Health <= 0f) return;
        Health = Mathf.Min(maxHealth, Health + amount);
        Changed?.Invoke();
    }

    public bool TrySpendEnergy(float amount)
    {
        if (!HasSpirit || Energy < amount) return false;
        Energy -= amount;
        Changed?.Invoke();
        return true;
    }

    // Respawn after death: health full, everything else (spiritless state, energy) stays as it was.
    public void Revive()
    {
        Health = maxHealth;
        Changed?.Invoke();
    }

    // Energy and cooldowns are kept while the spirit is away; only the shield comes back full.
    public void RestoreBond()
    {
        if (HasSpirit) return;
        Shield = maxShield;
        motor.SetSpirit(true);
        BondRestored?.Invoke();
        Changed?.Invoke();
    }

    public void SetBondSilently(bool bonded)
    {
        Shield = bonded ? maxShield : 0f;
        motor.SetSpirit(bonded);
        Changed?.Invoke();
    }

    void BreakBond()
    {
        motor.SetSpirit(false);
        BondBroken?.Invoke();
    }

    void Update()
    {
        if (!HasSpirit) return;
        bool changed = false;
        if (Energy < maxEnergy)
        {
            Energy = Mathf.Min(maxEnergy, Energy + energyRegenPerSecond * EnergyGainMultiplier * Time.deltaTime);
            changed = true;
        }
        if (Shield < maxShield && Time.time - lastCombatTime >= shieldRegenDelay)
        {
            Shield = Mathf.Min(maxShield, Shield + shieldRegenPerSecond * ShieldRegenScale * Time.deltaTime);
            changed = true;
        }
        if (changed) Changed?.Invoke();
    }
}
