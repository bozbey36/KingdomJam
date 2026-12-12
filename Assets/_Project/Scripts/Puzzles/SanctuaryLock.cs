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

    bool done;
    float flash;

    void Update()
    {
        if (!done && sanctuary && PuzzleSignal.Evaluate(inputs, requireAll))
        {
            done = true;
            sanctuary.Solve();
            flash = 1f;
            if (impulse) impulse.GenerateImpulseWithForce(0.6f);
            HitFX.Spawn(sanctuary.SpiritAnchor.position, Vector3.up, true);
            GoldPickup.Burst(coinPrefab, sanctuary.SpiritAnchor.position, goldReward, 12);
            XpOrb.Burst(sanctuary.SpiritAnchor.position, xpReward, 6);
        }
        flash = Mathf.Lerp(flash, 0f, 1f - Mathf.Exp(-2f * Time.deltaTime));
        if (flare) flare.intensity = (done ? 1.5f : 0f) + flash * 10f;
    }
}
