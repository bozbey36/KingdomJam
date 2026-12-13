using UnityEngine;
using UnityEngine.InputSystem;

// Playtest shortcuts until combat and puzzles exist. Does nothing in release builds.
// K: 25 damage. O: full energy. T: break the bond / restore it. P: solve the sanctuary the spirit is waiting in.
// 1 / 2 / 3: cycle the skill in slot Q / R / F (includes empty). G: drop 30 gold in front. X: 50 spirit XP.
public class DebugKeys : MonoBehaviour
{
    [SerializeField] PlayerVitals player;
    [SerializeField] GoldPickup coinPrefab;

    void Update()
    {
#if UNITY_EDITOR || DEBUG
        var kb = Keyboard.current;
        if (kb == null || player == null) return;

        if (kb.kKey.wasPressedThisFrame) player.TakeDamage(25f);
        if (kb.oKey.wasPressedThisFrame) player.AddEnergy(player.MaxEnergy);
        // G: 30 gold burst 5 m in front (outside the magnet, so the pickup can be seen).
        if (kb.gKey.wasPressedThisFrame) GoldPickup.Burst(coinPrefab, player.transform.position + player.transform.forward * 5f, 30);

        // X: 50 spirit XP, straight in (no orbs, works spiritless too).
        if (kb.xKey.wasPressedThisFrame && SpiritLevel.Instance) SpiritLevel.Instance.Add(50f);
        if (kb.yKey.wasPressedThisFrame && Growth.Instance)
        {
            int steps = kb.leftShiftKey.isPressed ? 3 : 1;
            for (int i = 0; i < steps; i++) Growth.Instance.SkipToNextStep();
        }

        if (kb.tKey.wasPressedThisFrame)
        {
            if (player.HasSpirit) player.TakeDamage(player.Shield);
            else player.RestoreBond();
        }

        if (kb.pKey.wasPressedThisFrame)
        {
            foreach (var s in FindObjectsByType<Sanctuary>())
                if (s.HasSpirit) s.Solve();
        }

        // 1 / 2 / 3: cycle the skill in slot Q / R / F (until level-up cards hand them out).
        var skills = player.GetComponent<SpiritSkills>();
        if (skills)
        {
            var keys = new[] { kb.digit1Key, kb.digit2Key, kb.digit3Key };
            for (int i = 0; i < keys.Length && i < skills.SlotCount; i++)
            {
                if (!keys[i].wasPressedThisFrame) continue;
                int count = System.Enum.GetValues(typeof(SpiritSkills.Skill)).Length;
                var next = (SpiritSkills.Skill)(((int)skills.SlotSkill(i) + 1) % count);
                skills.SetSlot(i, next);
                PlayerHUD.ShowBanner(SpiritSkills.DisplayName(next), 1f);
            }
        }
#endif
    }
}
