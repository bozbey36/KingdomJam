using UnityEngine;

// Spark burst at the contact point. One shared particle system, built in code so it is easy to tune here.
public class HitFX : MonoBehaviour
{
    [SerializeField] Material material;
    [SerializeField] Color color = new Color(0.31f, 0.89f, 0.82f);
    [SerializeField] int lightCount = 10;
    [SerializeField] int heavyCount = 22;

    static HitFX instance;
    ParticleSystem sparks;
    ParticleSystem glint;

    void Awake()
    {
        instance = this;
        var go = new GameObject("Sparks");
        go.transform.SetParent(transform, false);
        sparks = go.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 11f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
        main.gravityModifier = 1.5f;
        main.maxParticles = 300;

        var emission = sparks.emission;
        emission.rateOverTime = 0f;

        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 40f;
        shape.radius = 0.05f;

        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = material;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.04f;
        r.lengthScale = 1f;

        glint = MakeGlint();
    }

    ParticleSystem MakeGlint()
    {
        var go = new GameObject("Glint");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;
        main.maxParticles = 40;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.enabled = false;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
        var rotation = ps.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(Mathf.PI);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Additive(material, StarTexture());
        return ps;
    }

    public static Material Additive(Material source, Texture texture)
    {
        var m = source ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }

    static Texture2D star;

    static Texture2D StarTexture()
    {
        if (star) return star;
        const int n = 64;
        star = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float arms = Mathf.Exp(-Mathf.Abs(v) * 30f) * (1f - Mathf.Abs(u)) + Mathf.Exp(-Mathf.Abs(u) * 30f) * (1f - Mathf.Abs(v));
                float core = Mathf.Exp(-(u * u + v * v) * 25f);
                px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(arms + core));
            }
        star.SetPixels(px);
        star.Apply();
        return star;
    }

    public static void Glint(Vector3 point, float scale)
    {
        if (instance == null) return;
        float life = PlayerParry.Window + 0.05f;
        var gold = new Color(1f, 0.92f, 0.6f);
        var cam = Camera.main;
        if (cam) point += (cam.transform.position - point).normalized * 0.5f * scale;
        instance.glint.Emit(new ParticleSystem.EmitParams { position = point, startSize = 1.6f * scale, startLifetime = life, startColor = gold, rotation = 0f }, 1);
        instance.glint.Emit(new ParticleSystem.EmitParams { position = point, startSize = 0.9f * scale, startLifetime = life, startColor = Color.white, rotation = 45f }, 1);
    }

    public static void Spawn(Vector3 point, Vector3 direction, bool heavy)
    {
        if (instance == null) return;
        var t = instance.sparks.transform;
        t.position = point;
        if (direction.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(direction);
        instance.sparks.Emit(heavy ? instance.heavyCount : instance.lightCount);
    }
}
