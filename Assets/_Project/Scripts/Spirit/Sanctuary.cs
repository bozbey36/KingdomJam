using UnityEngine;

// A hiding place for the spirit. Its puzzle calls Solve(); after that, reaching the waiting spirit restores the bond.
// Needs a trigger collider covering the area where the player can reach the spirit.
public class Sanctuary : MonoBehaviour
{
    [SerializeField] Transform spiritAnchor;
    [SerializeField] bool solved;

    public bool Solved => solved;
    public bool HasSpirit => waitingSpirit != null;
    public Transform SpiritAnchor => spiritAnchor ? spiritAnchor : transform;

    SpiritCompanion waitingSpirit;

    public void Solve() => solved = true;

    public void Occupy(SpiritCompanion spirit) => waitingSpirit = spirit;

    void OnTriggerStay(Collider other)
    {
        if (!solved || waitingSpirit == null) return;
        if (!other.TryGetComponent(out PlayerVitals vitals)) return;
        vitals.RestoreBond();
    }

    // Nearest unsolved sanctuary, so every bond break sends the player somewhere new.
    // When all are solved, the nearest solved one (a quick recovery).
    public static Sanctuary FindFor(Vector3 from)
    {
        Sanctuary bestUnsolved = null, bestSolved = null;
        float unsolvedDist = float.MaxValue, solvedDist = float.MaxValue;
        var guarded = new System.Collections.Generic.HashSet<Sanctuary>();
        foreach (var l in FindObjectsByType<SanctuaryLock>()) if (l.Guarded && l.Sanctuary) guarded.Add(l.Sanctuary);
        foreach (var s in FindObjectsByType<Sanctuary>())
        {
            float d = (s.transform.position - from).sqrMagnitude;
            if (!s.solved && !guarded.Contains(s) && d < unsolvedDist) { unsolvedDist = d; bestUnsolved = s; }
            if (s.solved && d < solvedDist) { solvedDist = d; bestSolved = s; }
        }
        return bestUnsolved ? bestUnsolved : bestSolved;
    }
}
