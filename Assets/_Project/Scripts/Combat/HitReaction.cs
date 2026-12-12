using UnityEngine;

// Visual reaction to being hit: white flash and a squash that springs back. Works on any Damageable.
[RequireComponent(typeof(Damageable))]
public class HitReaction : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] Renderer[] renderers;
    [SerializeField] Color flashColor = Color.white;
    [SerializeField] float flashTime = 0.08f;
    [SerializeField] float flashGlow = 0.9f;
    [SerializeField] Transform squashTarget;
    [SerializeField] float squashAmount = 0.18f;
    [SerializeField] float squashRecovery = 14f;

    Damageable damageable;
    MaterialPropertyBlock block;
    float flashUntil = float.NegativeInfinity;
    bool flashing;
    float squash;
    Vector3 baseScale;

    void Awake()
    {
        damageable = GetComponent<Damageable>();
        block = new MaterialPropertyBlock();
        if (squashTarget == null) squashTarget = transform;
        baseScale = squashTarget.localScale;
    }

    void OnEnable() => damageable.Damaged += OnDamaged;
    void OnDisable() => damageable.Damaged -= OnDamaged;

    void OnDamaged(HitInfo hit)
    {
        // Scaled time: the flash holds through the hitstop freeze, then fades.
        flashUntil = Time.time + flashTime;
        SetFlash(true);
        squash = squashAmount * (hit.heavy ? 1.6f : 1f);
    }

    void Update()
    {
        if (flashing && Time.time >= flashUntil) SetFlash(false);
        squash = Mathf.Lerp(squash, 0f, 1f - Mathf.Exp(-squashRecovery * Time.deltaTime));
        squashTarget.localScale = Vector3.Scale(baseScale, new Vector3(1f + squash, 1f - squash, 1f + squash));
    }

    void SetFlash(bool on)
    {
        flashing = on;
        foreach (var r in renderers)
        {
            if (!r) continue;
            if (on)
            {
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, flashColor);
                block.SetColor(EmissionId, flashColor * flashGlow);
                r.SetPropertyBlock(block);
            }
            else r.SetPropertyBlock(null);
        }
    }
}
