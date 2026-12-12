using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerParry : MonoBehaviour
{
    [SerializeField] float window = 0.22f;
    [SerializeField] float cooldown = 0.45f;
    [SerializeField] float energyReward = 12f;
    [SerializeField] float counterWindow = 1.1f;
    [SerializeField] float breakWindow = 0.45f;
    [SerializeField] GameObject fxPrefab;

    public static PlayerParry Instance { get; private set; }
    public static bool CounterReady => Instance && Time.time < Instance.counterUntil;
    public static bool ConsumeCounter()
    {
        if (!CounterReady) return false;
        Instance.counterUntil = 0f;
        return true;
    }
    public event Action Raised;
    public event Action Succeeded;

    InputAction action;
    PlayerCombat combat;
    PlayerVitals vitals;
    float raisedAt = float.NegativeInfinity;
    float readyAt;
    float counterUntil;

    void Awake()
    {
        Instance = this;
        action = InputSystem.actions.FindAction("Player/Parry", true);
        combat = GetComponent<PlayerCombat>();
        vitals = GetComponent<PlayerVitals>();
    }

    void Update()
    {
        if (!action.WasPressedThisFrame() || Time.time < readyAt || vitals.Health <= 0f) return;
        if (combat && combat.IsAttacking) return;
        raisedAt = Time.time;
        readyAt = Time.time + cooldown;
        Raised?.Invoke();
        BreakPatterns();
    }

    void BreakPatterns()
    {
        EnemyMeleeAttack first = null;
        for (int i = Threats.All.Count - 1; i >= 0; i--)
        {
            if (!(Threats.All[i] is EnemyMeleeAttack m) || !m.Threatens(transform.position, breakWindow)) continue;
            m.BreakByParry();
            if (!first) first = m;
        }
        if (first) Succeed(first.transform.position + Vector3.up * 1.2f);
    }

    public static bool TryParry(Vector3 from)
    {
        var p = Instance;
        if (!p || !p.isActiveAndEnabled || Time.time - p.raisedAt > p.window) return false;
        p.Succeed(from);
        return true;
    }

    void Succeed(Vector3 from)
    {
        raisedAt = float.NegativeInfinity;
        readyAt = Time.time + 0.1f;
        Vector3 to = from - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
        Vector3 point = Vector3.Lerp(transform.position + Vector3.up * 0.4f * transform.localScale.y, from, 0.4f);
        if (fxPrefab) Destroy(Instantiate(fxPrefab, point, Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : transform.forward)), 3f);
        Sfx.Play("parry", 1f, 1f, 0.04f);
        HitStop.Do(0.12f);
        HitStop.Slow(0.45f, 0.35f);
        CameraFeel.Kick(-2f);
        counterUntil = Time.time + counterWindow;
        vitals.AddEnergy(energyReward);
        vitals.MarkInCombat();
        Succeeded?.Invoke();
    }
}
