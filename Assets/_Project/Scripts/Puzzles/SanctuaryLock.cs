using UnityEngine;

// Solves its sanctuary once the puzzle inputs are active. The spirit can then be reclaimed there.
// Feel: the altar flares and the camera bumps when it opens.
public class SanctuaryLock : MonoBehaviour
{
    [SerializeField] Sanctuary sanctuary;
    [SerializeField] PuzzleSignal[] inputs;
    [SerializeField] bool requireAll = true;
    [SerializeField] Light flare;
    [SerializeField] Unity.Cinemachine.CinemachineImpulseSource impulse;
    [SerializeField] GoldPickup coinPrefab;
    [SerializeField] int goldReward = 50;
    [SerializeField] float xpReward = 30f;
    [SerializeField] int growthPoints = 3;
    [SerializeField] Ambush ambushOnSolve;
    [TextArea] [SerializeField] string ambushLine = "Uh oh... opening that woke them up!";

    bool done;
    float flash;

    public Sanctuary Sanctuary => sanctuary;
    public bool Guarded => System.Array.Exists(inputs, i => i is EnemiesCleared && !i.IsActive);

    void Update()
    {
        if (!done && PuzzleSignal.Evaluate(inputs, requireAll))
        {
            done = true;
            if (sanctuary) sanctuary.Solve();
            Transform at = sanctuary ? sanctuary.SpiritAnchor : transform;
            flash = 1f;
            if (impulse) impulse.GenerateImpulseWithForce(0.6f);
            HitFX.Spawn(at.position, Vector3.up, true);
            GoldPickup.Burst(coinPrefab, at.position, goldReward, 12);
            XpOrb.Burst(at.position, xpReward, 6);
            if (Growth.Instance) Growth.Instance.AddPoints(growthPoints);
            if (ambushOnSolve) StartCoroutine(AmbushAfterSolve());
        }
        flash = Mathf.Lerp(flash, 0f, 1f - Mathf.Exp(-2f * Time.deltaTime));
        if (flare) flare.intensity = (done ? 1.5f : 0f) + flash * 10f;
    }

    System.Collections.IEnumerator AmbushAfterSolve()
    {
        yield return new WaitForSeconds(2.2f);
        var vitals = FindAnyObjectByType<PlayerVitals>();
        while (vitals && !vitals.HasSpirit) yield return null;
        SpiritDialogue.Say(ambushLine, true);
        yield return new WaitForSeconds(0.8f);
        ambushOnSolve.Trigger();
    }
}
