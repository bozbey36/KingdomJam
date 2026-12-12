using UnityEngine;

public class SwordFold : MonoBehaviour
{
    [SerializeField] Animator sword;
    [SerializeField] float closeDelay = 4f;

    public static SwordFold Instance { get; private set; }
    public bool IsOpen { get; private set; }

    PlayerCombat combat;
    LockOn lockOn;
    PlayerParry parry;
    SpiritSkills skills;
    float lastUse;

    void Awake()
    {
        Instance = this;
        combat = GetComponent<PlayerCombat>();
        lockOn = GetComponent<LockOn>();
        parry = GetComponent<PlayerParry>();
        skills = GetComponent<SpiritSkills>();
    }

    void OnEnable()
    {
        if (combat) combat.AttackStarted += OnAttack;
        if (parry) parry.Raised += Open;
    }

    void OnDisable()
    {
        if (combat) combat.AttackStarted -= OnAttack;
        if (parry) parry.Raised -= Open;
    }

    void Start()
    {
        if (sword) sword.Play("Close", 0, 1f);
    }

    void OnAttack(string name, float windup, float active) => Open();

    public void Open()
    {
        lastUse = Time.time;
        if (IsOpen || !sword) return;
        IsOpen = true;
        sword.CrossFadeInFixedTime("Open", 0.05f, 0, 0f);
    }

    void Close()
    {
        IsOpen = false;
        sword.CrossFadeInFixedTime("Close", 0.05f, 0, 0f);
    }

    void Update()
    {
        if (skills && skills.IsActive(SpiritSkills.Skill.Barrage)) { if (IsOpen) Close(); return; }
        if (lockOn && lockOn.Target) Open();
        if (IsOpen && Time.time - lastUse > closeDelay) Close();
    }
}
