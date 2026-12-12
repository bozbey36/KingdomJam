using UnityEngine;

// Spirit XP for killing this enemy. Only while bonded: without the spirit there is no XP (GDD).
[RequireComponent(typeof(Damageable))]
public class XpReward : MonoBehaviour
{
    [SerializeField] float xp = 10f;
    [SerializeField] int growthKills = 1;

    Damageable damageable;

    void Awake() => damageable = GetComponent<Damageable>();
    void OnEnable() => damageable.Died += Drop;
    void OnDisable() => damageable.Died -= Drop;

    void Drop()
    {
        var level = SpiritLevel.Instance;
        var vitals = level ? level.GetComponent<PlayerVitals>() : null;
        if (vitals && vitals.HasSpirit)
        {
            XpOrb.Burst(transform.position, xp);
            if (Growth.Instance) for (int i = 0; i < growthKills; i++) Growth.Instance.CountKill();
        }
    }
}
