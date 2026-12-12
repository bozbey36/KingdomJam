using UnityEngine;

// Throws gold coins when this enemy dies.
[RequireComponent(typeof(Damageable))]
public class GoldDrop : MonoBehaviour
{
    [SerializeField] GoldPickup coinPrefab;
    [SerializeField] Vector2Int amount = new Vector2Int(5, 10);

    Damageable damageable;

    void Awake() => damageable = GetComponent<Damageable>();
    void OnEnable() => damageable.Died += Drop;
    void OnDisable() => damageable.Died -= Drop;

    void Drop()
    {
        var wallet = PlayerWallet.Instance;
        float mult = wallet ? wallet.DropMultiplier : 1f;
        int gold = Mathf.RoundToInt(Random.Range(amount.x, amount.y + 1) * mult);
        GoldPickup.Burst(coinPrefab, transform.position, gold);
    }
}
