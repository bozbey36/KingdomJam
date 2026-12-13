using UnityEngine;

// Shows the spirit bond on the character itself, not only on screen (MoodFX does the screen):
// - Bonded: a turquoise rim aura on the body and spirit motes rising off it.
//   The aura and motes thin as the shield drops and sputter when it is almost gone: the shield reads on the body.
// - Spiritless: aura and motes gone; the body's colors turn grey and cold.
// - Bond break: the aura flares and the motes burst outward, then everything drains.
//   Bond restored: the aura floods back bright.
[RequireComponent(typeof(PlayerVitals))]
public class BondVisuals : MonoBehaviour
{
    [SerializeField] SkinnedMeshRenderer body;
    [SerializeField] Material auraMaterial;
    [Tooltip("Additive particle material for the motes.")]
    [SerializeField] Material moteMaterial;
    [SerializeField] Color spiritColor = new Color(0.31f, 0.89f, 0.82f);
    [Tooltip("Multiplies the body color when spiritless.")]
    [SerializeField] Color spiritlessBody = new Color(0.6f, 0.63f, 0.72f);
    [SerializeField] float transitionTime = 0.6f;
    [SerializeField] float moteRate = 16f;
    [SerializeField] Color streakColor = new Color(0.85f, 0.9f, 1f, 0.55f);
    [SerializeField] float streakRate = 40f;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int IntensityId = Shader.PropertyToID("_Intensity");

    PlayerVitals vitals;
    Material bodyMat, aura;
    Renderer shell;
    ParticleSystem motes;
    ParticleSystem streaks;
    PlayerMotor motor;
    float streakDebt;
    Color bodyBase;
    float bond = 1f, flare;

    void Awake()
    {
        vitals = GetComponent<PlayerVitals>();
        if (!body) body = GetComponentInChildren<SkinnedMeshRenderer>();
        bodyMat = body.material; // own instance; PlayerFeedback's hit flash still overrides it for a moment
        bodyBase = bodyMat.GetColor(BaseColorId);
        MakeShell();
        MakeMotes();
        motor = GetComponent<PlayerMotor>();
        MakeStreaks();
    }

    void OnEnable()
    {
        vitals.BondBroken += OnBondBroken;
        vitals.BondRestored += OnBondRestored;
    }

    void OnDisable()
    {
        vitals.BondBroken -= OnBondBroken;
        vitals.BondRestored -= OnBondRestored;
    }

    void OnBondBroken()
    {
        flare = 1f;
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < 40; i++)
        {
            p.position = transform.position + Vector3.up * Random.Range(0.4f, 1.6f);
            p.velocity = Random.onUnitSphere * Random.Range(2f, 5f);
            motes.Emit(p, 1);
        }
    }

    public void OnBondRestored() => flare = 1f;

    void Update()
    {
        float dt = Time.unscaledDeltaTime; // keeps moving through hitstop, slow motion and menus
        bond = Mathf.MoveTowards(bond, vitals.HasSpirit ? 1f : 0f, dt / transitionTime);
        flare = Mathf.MoveTowards(flare, 0f, dt * 1.5f);
        float b = bond * bond * (3f - 2f * bond);
        float shield = vitals.MaxShield > 0f ? vitals.Shield / vitals.MaxShield : 0f;
        float sputter = shield < 0.3f && Mathf.PerlinNoise(Time.unscaledTime * 12f, 0f) < 0.4f ? 0.25f : 1f;
        float strength = b * Mathf.Lerp(0.35f, 1f, shield) * sputter;

        float intensity = strength + flare * 2.5f;
        aura.SetFloat(IntensityId, intensity);
        shell.enabled = intensity > 0.01f;

        bodyMat.SetColor(BaseColorId, Color.Lerp(bodyBase * spiritlessBody, bodyBase, b));

        var emission = motes.emission;
        emission.rateOverTime = moteRate * strength;
        EmitStreaks(1f - b);
    }

    // A second renderer on the same skeleton with the aura material: follows every animation for free.
    void MakeShell()
    {
        var go = new GameObject("BondAura");
        go.transform.SetParent(body.transform.parent, false);
        go.transform.localPosition = body.transform.localPosition;
        go.transform.localRotation = body.transform.localRotation;
        go.transform.localScale = body.transform.localScale;
        var smr = go.AddComponent<SkinnedMeshRenderer>();
        smr.sharedMesh = body.sharedMesh;
        smr.bones = body.bones;
        smr.rootBone = body.rootBone;
        smr.localBounds = body.localBounds;
        smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        aura = new Material(auraMaterial);
        aura.SetColor("_Color", spiritColor);
        var mats = new Material[body.sharedMesh.subMeshCount];
        for (int i = 0; i < mats.Length; i++) mats[i] = aura;
        smr.sharedMaterials = mats;
        shell = smr;
    }

    void EmitStreaks(float spiritless)
    {
        if (!motor || Time.timeScale <= 0f) return;
        Vector3 v = motor.Velocity;
        v.y = 0f;
        float speed = v.magnitude;
        if (spiritless < 0.05f || speed < 2f) { streakDebt = 0f; return; }
        float scale = transform.localScale.y;
        Vector3 dir = v / speed;
        Vector3 side = Vector3.Cross(Vector3.up, dir);
        streakDebt += streakRate * spiritless * Mathf.Clamp01((speed - 2f) / 5f) * Time.deltaTime;
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (; streakDebt >= 1f; streakDebt -= 1f)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = Random.Range(0.75f, 1.05f);
            Vector3 ring = side * (Mathf.Cos(a) * r * 0.8f) + Vector3.up * (Mathf.Sin(a) * r);
            p.position = transform.position + (ring - dir * Random.Range(0.4f, 1.1f)) * scale;
            p.velocity = -dir * Random.Range(8f, 13f) * scale;
            p.startSize = Random.Range(0.03f, 0.05f) * scale;
            p.startLifetime = Random.Range(0.15f, 0.25f);
            streaks.Emit(p, 1);
        }
    }

    void MakeStreaks()
    {
        var go = new GameObject("SpeedStreaks");
        go.transform.SetParent(transform, false);
        streaks = go.AddComponent<ParticleSystem>();
        streaks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = streaks.main;
        main.playOnAwake = false;
        main.startColor = streakColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        var emission = streaks.emission;
        emission.enabled = false;
        var shape = streaks.shape;
        shape.enabled = false;
        var color = streaks.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.07f;
        r.lengthScale = 2f;
        r.sharedMaterial = moteMaterial;
        streaks.Play();
    }

    void MakeMotes()
    {
        var go = new GameObject("BondMotes");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * 1f;
        motes = go.AddComponent<ParticleSystem>();

        var main = motes.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        main.startSpeed = 0.2f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
        main.startColor = spiritColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World; // left behind while running: reads as a trail
        main.maxParticles = 120;

        var shape = motes.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.4f;
        shape.scale = new Vector3(1f, 2f, 1f);

        var velocity = motes.velocityOverLifetime;
        velocity.enabled = true;
        velocity.x = velocity.z = 0f;
        velocity.y = 0.9f;

        var color = motes.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        var size = motes.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = moteMaterial;
    }
}
