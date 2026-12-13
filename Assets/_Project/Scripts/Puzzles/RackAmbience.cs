using UnityEngine;

public class RackAmbience : MonoBehaviour
{
    [SerializeField] Transform steamPoint;
    [SerializeField] Material steamMaterial;
    [SerializeField] float nearDistance = 8f;
    [SerializeField] float farDistance = 45f;
    [SerializeField] float volume = 0.7f;
    [SerializeField] Vector2 puffEvery = new Vector2(2.5f, 5f);

    AudioSource gear, hiss;
    AudioLowPassFilter muffle;
    ParticleSystem steam;
    Transform player;
    float nextPuff, closeness;

    const int Rate = 44100;

    void Start()
    {
        player = FindAnyObjectByType<PlayerVitals>()?.transform;
        var clip = Resources.Load<AudioClip>("Sfx/gear_loop");
        gear = MakeSource(clip ? clip : GearLoop(), true);
        muffle = gear.gameObject.AddComponent<AudioLowPassFilter>();
        gear.Play();
        var hissClip = Resources.Load<AudioClip>("Sfx/steam_hiss");
        hiss = MakeSource(hissClip ? hissClip : Hiss(), false);
        steam = MakeSteam();
        nextPuff = Time.time + Random.Range(puffEvery.x, puffEvery.y);
    }

    void Update()
    {
        if (!player) return;
        float d = Vector3.Distance(player.position, transform.position);
        float target = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(nearDistance, farDistance, d));
        closeness = Mathf.MoveTowards(closeness, target, Time.deltaTime * 2f);
        float c2 = closeness * closeness;
        gear.volume = volume * c2 * GameSettings.Effects;
        gear.pitch = Mathf.Lerp(0.9f, 1.05f, closeness);
        muffle.cutoffFrequency = Mathf.Lerp(500f, 22000f, c2);
        var cam = Camera.main;
        if (cam) gear.panStereo = hiss.panStereo = Mathf.Clamp(Vector3.Dot(cam.transform.right, (transform.position - cam.transform.position).normalized), -1f, 1f) * 0.6f * (1f - c2 * 0.5f);

        if (Time.time < nextPuff) return;
        nextPuff = Time.time + Random.Range(puffEvery.x, puffEvery.y);
        steam.Emit(Random.Range(10, 16));
        if (closeness > 0.05f) hiss.PlayOneShot(hiss.clip, volume * 0.8f * closeness * GameSettings.Effects);
    }

    AudioSource MakeSource(AudioClip clip, bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = loop;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = 0f;
        return s;
    }

    ParticleSystem MakeSteam()
    {
        var at = steamPoint ? steamPoint : transform;
        var go = new GameObject("Steam");
        go.transform.SetParent(at, false);
        if (!steamPoint)
        {
            var b = new Bounds(transform.position, Vector3.zero);
            foreach (var r in GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            go.transform.position = new Vector3(b.center.x, b.max.y, b.center.z);
        }
        go.transform.rotation = Quaternion.LookRotation(Vector3.up);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.92f, 0.92f, 0.9f, 0.55f);
        main.gravityModifier = -0.05f;
        main.maxParticles = 120;
        var emission = ps.emission;
        emission.rateOverTime = 3f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.3f;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        var r2 = go.GetComponent<ParticleSystemRenderer>();
        r2.sharedMaterial = steamMaterial ? steamMaterial : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        ps.Play();
        return ps;
    }

    static AudioClip GearLoop()
    {
        int n = Rate * 2;
        var data = new float[n];
        var rng = new System.Random(7);
        const int ticks = 28;
        for (int k = 0; k < ticks; k++)
        {
            int start = k * n / ticks + rng.Next(0, 300);
            float amp = (k % 7 == 0 ? 1f : 0.45f) * (0.8f + 0.4f * (float)rng.NextDouble());
            float ring = k % 7 == 0 ? 900f : 2300f + 400f * (float)rng.NextDouble();
            for (int i = 0; i < 2200; i++)
            {
                float t = i / (float)Rate;
                float e = Mathf.Exp(-t * (k % 7 == 0 ? 60f : 140f));
                float noise = (float)rng.NextDouble() * 2f - 1f;
                data[(start + i) % n] += amp * e * (0.5f * noise + 0.5f * Mathf.Sin(2f * Mathf.PI * ring * t));
            }
        }
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float wobble = 1f + 0.15f * Mathf.Sin(2f * Mathf.PI * 1f * t);
            data[i] = data[i] * 0.5f + 0.12f * wobble * (Mathf.Sin(2f * Mathf.PI * 55f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 110f * t));
        }
        var clip = AudioClip.Create("gear_loop_synth", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Hiss()
    {
        int n = (int)(Rate * 1.4f);
        var data = new float[n];
        var rng = new System.Random(11);
        float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float env = Mathf.Min(1f, t * 25f) * Mathf.Pow(1f - t, 1.6f);
            float noise = (float)rng.NextDouble() * 2f - 1f;
            float high = noise - prev;
            prev = noise;
            data[i] = 0.35f * env * high;
        }
        var clip = AudioClip.Create("steam_hiss_synth", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
