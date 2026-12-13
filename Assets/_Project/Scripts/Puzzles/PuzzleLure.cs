using UnityEngine;

public class PuzzleLure : MonoBehaviour
{
    public enum Sound { None, Shimmer, Drip, Knock }

    [SerializeField] PuzzleSignal[] doneWhen;
    [SerializeField] Color color = new Color(1f, 0.8f, 0.45f);
    [SerializeField] float lightRange = 6f;
    [SerializeField] float lightIntensity = 2.5f;
    [SerializeField] float pulseSpeed = 1.6f;
    [SerializeField] Sound sound = Sound.Shimmer;
    [SerializeField] float hearRadius = 22f;
    [SerializeField] float volume = 0.5f;

    Light glow;
    AudioSource source;
    Transform player;
    float fade = 1f, phase;

    const int Rate = 44100;

    void Start()
    {
        player = FindAnyObjectByType<PlayerVitals>()?.transform;
        phase = Random.value * 10f;
        if (lightIntensity > 0f)
        {
            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = color;
            glow.range = lightRange;
            glow.shadows = LightShadows.None;
        }
        if (sound == Sound.None) return;
        source = gameObject.AddComponent<AudioSource>();
        source.clip = Make(sound);
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.Play();
    }

    void Update()
    {
        bool done = PuzzleSignal.Evaluate(doneWhen, true);
        fade = Mathf.MoveTowards(fade, done ? 0f : 1f, Time.deltaTime * 0.5f);
        float beat = 0.55f + 0.45f * Mathf.Sin((Time.time + phase) * pulseSpeed);
        if (glow) glow.intensity = lightIntensity * beat * fade;
        if (!source) return;
        float near = 0f;
        if (player)
        {
            float d = Vector3.Distance(player.position, transform.position);
            near = 1f - Mathf.SmoothStep(0f, 1f, d / hearRadius);
        }
        source.volume = volume * near * near * fade * GameSettings.Effects;
        var cam = Camera.main;
        if (cam) source.panStereo = Vector3.Dot(cam.transform.right, (transform.position - cam.transform.position).normalized) * 0.7f;
        if (fade <= 0f && done) enabled = false;
    }

    static AudioClip Make(Sound kind)
    {
        int n = Rate * 4;
        var data = new float[n];
        var rng = new System.Random((int)kind * 31);
        if (kind == Sound.Shimmer)
        {
            float[] f = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float v = 0f;
                for (int k = 0; k < f.Length; k++) v += Mathf.Sin(2f * Mathf.PI * f[k] * t) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (0.25f * (k + 1)) * t));
                data[i] = 0.06f * v;
            }
        }
        else
        {
            int hits = kind == Sound.Drip ? 5 : 3;
            for (int h = 0; h < hits; h++)
            {
                int start = h * n / hits + rng.Next(0, Rate / 3);
                float f0 = kind == Sound.Drip ? 900f + 500f * (float)rng.NextDouble() : 140f + 40f * (float)rng.NextDouble();
                int len = kind == Sound.Drip ? Rate / 6 : Rate / 4;
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)Rate;
                    float e = Mathf.Exp(-t * (kind == Sound.Drip ? 30f : 22f));
                    float f = kind == Sound.Drip ? f0 * (1f + 1.5f * t * 6f) : f0;
                    float noise = kind == Sound.Knock ? ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 90f) * 0.6f : 0f;
                    data[(start + i) % n] += 0.5f * e * Mathf.Sin(2f * Mathf.PI * f * t) + noise;
                }
            }
        }
        var clip = AudioClip.Create("lure_" + kind, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
