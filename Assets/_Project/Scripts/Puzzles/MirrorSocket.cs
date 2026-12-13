using System.Collections.Generic;
using UnityEngine;

public class MirrorSocket : MonoBehaviour
{
    static readonly List<MirrorSocket> all = new List<MirrorSocket>();
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] Renderer ring;
    [SerializeField] GameObject ghost;
    [SerializeField] Color glow = new Color(0.31f, 0.89f, 0.82f);

    public Mirror Occupant { get; set; }

    MaterialPropertyBlock block;
    float flash;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);
    void Awake() => block = new MaterialPropertyBlock();

    public void Flash() => flash = 1f;

    public static MirrorSocket Nearest(Vector3 from, float range)
    {
        MirrorSocket best = null;
        float bestSq = range * range;
        foreach (var s in all)
        {
            if (s.Occupant) continue;
            float d = (s.transform.position - from).sqrMagnitude;
            if (d < bestSq) { bestSq = d; best = s; }
        }
        return best;
    }

    void Update()
    {
        bool carrying = Mirror.Holding && !Occupant;
        bool nearest = carrying && Nearest(Mirror.Holding.transform.position, 3.5f) == this;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (nearest ? 9f : 4f));
        float level = Occupant ? 0.25f : carrying ? (nearest ? 1.6f : 0.7f) + pulse * 0.8f : 0.35f + pulse * 0.25f;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2f);
        if (ring)
        {
            ring.GetPropertyBlock(block);
            block.SetColor(EmissionId, glow * (level + flash * 4f));
            ring.SetPropertyBlock(block);
        }
        if (ghost) ghost.SetActive(carrying);
        if (carrying) PlayerHUD.ShowHint(this, transform.position + Vector3.up * 1.4f, "PUT HERE", 25f);
    }
}
