using UnityEngine;

public class EnemiesCleared : PuzzleSignal
{
    [SerializeField] Damageable[] enemies;
    [SerializeField] Transform hintAt;
    [TextArea] [SerializeField] string sealedLine;

    Transform player;
    bool told;

    void Update()
    {
        if (IsActive) return;
        int alive = 0;
        foreach (var e in enemies) if (e && !e.IsDead) alive++;
        if (alive == 0)
        {
            SetActive(true);
            if (hintAt && player && Vector3.Distance(player.position, hintAt.position) < 25f)
            {
                PlayerHUD.ShowBanner("Seal broken!", 2f);
                Sfx.Play("bond", 0.7f);
            }
            return;
        }
        if (!hintAt) return;
        if (!player)
        {
            var vitals = FindAnyObjectByType<PlayerVitals>();
            if (!vitals) return;
            player = vitals.transform;
        }
        float d = Vector3.Distance(player.position, hintAt.position);
        if (d > 16f) return;
        PlayerHUD.ShowHint(this, hintAt.position + Vector3.up * 1.2f, "DEFEAT THE GUARDS: " + alive, 16f);
        if (!told && d < 10f && !string.IsNullOrEmpty(sealedLine))
        {
            told = true;
            SpiritDialogue.Say(sealedLine, true);
        }
    }
}
