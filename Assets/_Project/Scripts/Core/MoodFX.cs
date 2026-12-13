using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Post-process mood, driven by the player's state. Builds its own global Volume at runtime.
// - Bonded: full, slightly warm color.
// - Spiritless: color drains and cools, edges darken (eases in over ~1 s).
// - Bond break: a hit of chromatic aberration, a dark vignette punch and a flash, then the drained look.
// - Bond restored: color floods back with a warm flash.
// - Spiritless and low health: the vignette beats red like a heartbeat; a health hit flashes it red.
// - Death: the screen goes grey, back on respawn.
// Unscaled time, so it keeps moving through hitstop, slow motion and menus.
public class MoodFX : MonoBehaviour
{
    [SerializeField] PlayerVitals player;
    [SerializeField] float transitionTime = 1f;

    [Header("Spiritless look")]
    [SerializeField] float spiritlessSaturation = -45f;
    [SerializeField] float spiritlessVignette = 0.35f;
    [SerializeField] Color spiritlessTint = new Color(0.85f, 0.92f, 1f);
    [SerializeField] Color bondedTint = new Color(1f, 0.97f, 0.92f);

    [Header("Danger")]
    [Tooltip("Spiritless health ratio below which the heartbeat starts.")]
    [SerializeField] float lowHealth = 0.3f;
    [SerializeField] Color dangerColor = new Color(0.55f, 0f, 0f);
    [Tooltip("Vignette flash when the shield takes a hit.")]
    [SerializeField] Color guardColor = new Color(0.1f, 0.55f, 0.6f);

    ColorAdjustments color;
    Vignette vignette;
    ChromaticAberration chroma;
    float spiritless, dead, punch, flash, hurt, guard;

    void Awake()
    {
        var cam = Camera.main;
        if (cam) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        color = profile.Add<ColorAdjustments>(true);
        vignette = profile.Add<Vignette>(true);
        chroma = profile.Add<ChromaticAberration>(true);
        vignette.smoothness.value = 0.45f;
        var volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = profile;
    }

    void OnEnable()
    {
        if (!player) return;
        player.BondBroken += OnBondBroken;
        player.BondRestored += OnBondRestored;
        player.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        if (!player) return;
        player.BondBroken -= OnBondBroken;
        player.BondRestored -= OnBondRestored;
        player.Damaged -= OnDamaged;
    }

    void OnBondBroken()
    {
        punch = 1f;
        flash = 0.6f;
    }

    public void OnBondRestored() => flash = 1f;

    void OnDamaged(float amount, bool shieldHit)
    {
        if (shieldHit) guard = 1f;
        else hurt = 1f;
    }

    void Update()
    {
        if (!player) return;
        float dt = Time.unscaledDeltaTime;
        bool bonded = player.HasSpirit;

        spiritless = Mathf.MoveTowards(spiritless, bonded ? 0f : 1f, dt / transitionTime);
        float s = spiritless * spiritless * (3f - 2f * spiritless); // smoothstep
        dead = Mathf.MoveTowards(dead, player.Health <= 0f ? 1f : 0f, dt / 0.8f);
        punch = Mathf.Lerp(punch, 0f, 1f - Mathf.Exp(-3f * dt));
        flash = Mathf.Lerp(flash, 0f, 1f - Mathf.Exp(-4f * dt));
        hurt = Mathf.Lerp(hurt, 0f, 1f - Mathf.Exp(-5f * dt));
        guard = Mathf.Lerp(guard, 0f, 1f - Mathf.Exp(-6f * dt));

        float hp = player.Health / player.MaxHealth;
        float danger = !bonded && hp > 0f && hp < lowHealth ? 1f - hp / lowHealth : 0f;
        // Heartbeat: two quick beats then a rest, faster when closer to death.
        float beatRate = Mathf.Lerp(1.1f, 2f, danger);
        float phase = Time.unscaledTime * beatRate % 1f;
        float beat = Mathf.Max(Pulse(phase, 0f), 0.6f * Pulse(phase, 0.18f)) * danger;

        color.saturation.value = Mathf.Lerp(0f, spiritlessSaturation, s) + Mathf.Lerp(0f, -100f, dead) + 25f * flash * (bonded ? 1f : 0f);
        color.colorFilter.value = Color.Lerp(bondedTint, spiritlessTint, s);
        color.postExposure.value = 0.6f * flash - 0.3f * punch;
        color.contrast.value = 8f * s;

        float red = Mathf.Max(hurt * 0.8f, beat);
        vignette.color.value = Color.Lerp(Color.Lerp(Color.black, guardColor, guard), dangerColor, red);
        vignette.intensity.value = Mathf.Clamp01(spiritlessVignette * s + 0.25f * punch + 0.2f * red + 0.15f * dead + 0.22f * guard);
        chroma.intensity.value = Mathf.Clamp01(punch + 0.4f * hurt + 0.25f * guard);
    }

    static float Pulse(float phase, float at)
    {
        float d = phase - at;
        return d < 0f || d > 0.15f ? 0f : 1f - d / 0.15f;
    }
}
