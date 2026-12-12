using System;
using UnityEngine;

public struct HitInfo
{
    // Knockback is a starting speed that decays by this rate (1/s), so it travels knockback / KnockbackDrag metres.
    // Enemy movers use it; the pull skill uses it to land an enemy at an exact distance.
    public const float KnockbackDrag = 8f;

    public float damage;
    public Vector3 point;
    public Vector3 direction;
    public float knockback;
    public bool heavy;
}

// Anything the player can hit (enemies, dummies, breakables).
public class Damageable : MonoBehaviour
{
    [SerializeField] float maxHealth = 60f;
    [Tooltip("Training dummies: takes every hit (reactions, knockback, juggles) but never loses health.")]
    [SerializeField] bool infiniteHealth;

    public float Health { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead => Health <= 0f;

    public event Action<HitInfo> Damaged;
    public event Action Died;

    void Awake() => Health = maxHealth;

    public void Revive() => Health = maxHealth;

    public void TakeHit(HitInfo hit)
    {
        if (IsDead) return;
        if (!infiniteHealth) Health = Mathf.Max(0f, Health - hit.damage);
        Damaged?.Invoke(hit);
        if (IsDead) Died?.Invoke();
    }
}
