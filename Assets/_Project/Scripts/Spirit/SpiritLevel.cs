using System;
using System.Collections.Generic;
using UnityEngine;

// Spirit XP and level-ups (GDD: "Spirit XP ve seviye").
// Kills while bonded drop XP orbs that fly into the spirit; a solved sanctuary gives XP too.
// First level needs 30 XP, each next one x1.35; while a slot is empty the cards offer only new skills. On a level-up: slow-mo + banner, then the game pauses
// and 3 random cards are offered (LevelUpUI). Several level-ups at once open one after another.
public class SpiritLevel : MonoBehaviour
{
    [SerializeField] float firstLevelXp = 30f;
    [SerializeField] float levelGrowth = 1.35f;
    [Tooltip("Real seconds between the level-up flash and the card screen.")]
    [SerializeField] float cardDelay = 0.6f;

    public static SpiritLevel Instance { get; private set; }
    public int Level { get; private set; } = 1;
    public float Xp { get; private set; }
    public float NextXp => firstLevelXp * Mathf.Pow(levelGrowth, Level - 1);
    public SpiritCompanion Spirit { get; private set; }
    // XP gained (UI pop) and a new level reached (UI flash).
    public event Action XpGained;
    public event Action<int> LeveledUp;

    PlayerVitals vitals;
    SpiritSkills skills;
    int pending;
    float openAt;
    readonly Dictionary<string, int> spiritCards = new Dictionary<string, int>();

    void Awake()
    {
        Instance = this;
        vitals = GetComponent<PlayerVitals>();
        skills = GetComponent<SpiritSkills>();
        Spirit = FindAnyObjectByType<SpiritCompanion>();
    }

    public void Add(float amount)
    {
        if (amount <= 0f) return;
        Xp += amount;
        XpGained?.Invoke();
        while (Xp >= NextXp)
        {
            Xp -= NextXp;
            Level++;
            pending++;
            openAt = Time.unscaledTime + cardDelay;
            LeveledUp?.Invoke(Level);
            HitStop.Slow(cardDelay, 0.25f);
            CameraFeel.Kick(-1.5f);
            if (Spirit) Spirit.Flare(8f);
            PlayerHUD.ShowBanner("Level " + Level + "!", cardDelay + 0.2f);
        }
    }

    void Update()
    {
        // Wait for a calm moment: no other menu, alive, not mid-air-combo.
        if (pending <= 0 || Time.unscaledTime < openAt || HitStop.Paused || ShopUI.IsOpen || LevelUpUI.IsOpen || IntroCinematic.Cutscene) return;
        if (vitals && vitals.Health <= 0f) return;
        var cards = RollCards(3);
        pending--;
        if (cards.Count == 0) return; // everything taken
        LevelUpUI.Open(cards, skills);
    }

    // --- Cards ---

    public class Card
    {
        public string kind, title, description;
        public Color color;
        public SpiritSkills.Skill newSkill = SpiritSkills.Skill.None; // set: needs a slot
        public Action apply;
    }

    static readonly Color NewSkillColor = new Color(0.31f, 0.89f, 0.82f);
    static readonly Color UpgradeColor = new Color(1f, 0.69f, 0.19f);
    static readonly Color SpiritColor = new Color(0.75f, 0.55f, 1f);

    List<Card> RollCards(int count)
    {
        var pool = new List<Card>();
        for (int i = 0; i < SpiritSkills.SkillCount; i++)
        {
            var s = (SpiritSkills.Skill)i;
            if (!skills.Has(s))
                pool.Add(new Card { kind = "New skill", title = SpiritSkills.DisplayName(s), description = SpiritSkills.Description(s), color = NewSkillColor, newSkill = s });
            else if (!skills.IsUpgraded(s))
                pool.Add(new Card { kind = "Upgrade", title = SpiritSkills.UpgradeName(s), description = SpiritSkills.UpgradeDescription(s), color = UpgradeColor, apply = () => skills.Upgrade(s) });
        }
        AddSpiritCard(pool, "guardian", "Guardian Spirit", "Max shield +15", 3, () => vitals.AddMaxShield(15f));
        AddSpiritCard(pool, "bright", "Bright Spirit", "Shield refills 2x faster out of combat", 1, () => vitals.ShieldRegenScale *= 2f);
        AddSpiritCard(pool, "flow", "Flow", "All skill cooldowns -15%", 2, () => skills.CooldownScale *= 0.85f);
        if (skills.EmptySlot >= 0 && pool.Exists(c => c.newSkill != SpiritSkills.Skill.None)) pool.RemoveAll(c => c.newSkill == SpiritSkills.Skill.None);

        var picked = new List<Card>();
        while (picked.Count < count && pool.Count > 0)
        {
            int i = UnityEngine.Random.Range(0, pool.Count);
            picked.Add(pool[i]);
            pool.RemoveAt(i);
        }
        return picked;
    }

    void AddSpiritCard(List<Card> pool, string id, string title, string description, int max, Action effect)
    {
        spiritCards.TryGetValue(id, out int n);
        if (n >= max) return;
        pool.Add(new Card
        {
            kind = "Spirit", title = title, description = description + (max > 1 ? "  (" + n + "/" + max + ")" : ""), color = SpiritColor,
            apply = () => { spiritCards[id] = n + 1; effect(); },
        });
    }
}
