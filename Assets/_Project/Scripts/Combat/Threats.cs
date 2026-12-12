using System.Collections.Generic;
using UnityEngine;

// Anything about to hurt the player (melee swing, projectile). Perfect dodge asks these.
public interface IThreat
{
    // True if this lands within `window` seconds at (or near) `position`.
    bool Threatens(Vector3 position, float window);
    // Perfect dodge: this can no longer hit the player.
    void MarkDodged();
}

public static class Threats
{
    public static readonly List<IThreat> All = new List<IThreat>();
}

// An enemy's attack, driven by EnemyBrain (or TrainingDummy).
public interface IEnemyAttack
{
    bool IsBusy { get; }
    bool TryAttack(Transform target);
    float Duration { get; } // whole attack, windup to end of recovery (animation timing)
}
