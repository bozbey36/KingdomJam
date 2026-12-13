using UnityEngine;

public class WaterStream : MonoBehaviour
{
    static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

    [SerializeField] Renderer[] streams;
    [SerializeField] float flowSpeed = 2.4f;
    [SerializeField] float growTime = 0.4f;
    [SerializeField] float wobble = 0.08f;
    [SerializeField] ParticleSystem[] atImpact;

    MaterialPropertyBlock block;
    Vector3 baseScale;
    float grow;
    bool landed;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        grow = 0f;
        landed = false;
        foreach (var p in atImpact) if (p) p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        Shape();
    }

    void Update()
    {
        grow = Mathf.MoveTowards(grow, 1f, Time.deltaTime / growTime);
        Shape();
        if (!landed && grow >= 1f)
        {
            landed = true;
            foreach (var p in atImpact) if (p) p.Play(true);
            Sfx.Play("land", 0.25f, 1.6f, 0.1f);
        }
        for (int i = 0; i < streams.Length; i++)
        {
            if (!streams[i]) continue;
            streams[i].GetPropertyBlock(block);
            block.SetVector(BaseMapStId, new Vector4(1f, 1.5f, i * 0.37f, Time.time * flowSpeed * (1f + i * 0.35f)));
            streams[i].SetPropertyBlock(block);
        }
    }

    void Shape()
    {
        float eased = 1f - (1f - grow) * (1f - grow);
        float w = 1f + Mathf.Sin(Time.time * 17f) * wobble * 0.5f + Mathf.Sin(Time.time * 7.3f) * wobble * 0.5f;
        transform.localScale = new Vector3(baseScale.x * w, baseScale.y * Mathf.Max(0.001f, eased), baseScale.z * w);
    }
}
