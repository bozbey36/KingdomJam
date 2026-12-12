using UnityEngine;

// Time effects in one place, so they never fight over Time.timeScale:
// - Do(): freeze-frame on impact, a few real-time milliseconds at near-zero time.
// - Slow(): slow motion (perfect dodge, bond break) that eases back to normal over its last 40%.
// A freeze during slow motion pauses on top of it, then the slow motion continues.
public class HitStop : MonoBehaviour
{
    const float FrozenTimeScale = 0.02f;

    static HitStop instance;
    static bool paused;
    float freezeLeft;

    // Menus (shop, level-up): time stops completely; freezes and slow-mo resume after.
    public static bool Paused
    {
        get => paused;
        // No instance yet (or already destroyed while the scene closes): set the time scale directly
        // instead of spawning a new HitStop from an OnDestroy.
        set { paused = value; if (instance) instance.Apply(); else Time.timeScale = value ? 0f : 1f; }
    }
    float slowLeft, slowLength, slowScale = 1f;

    public static void Do(float seconds)
    {
        if (seconds <= 0f) return;
        Instance.freezeLeft = Mathf.Max(Instance.freezeLeft, seconds);
        Instance.Apply();
    }

    public static void Slow(float seconds, float scale)
    {
        if (seconds <= 0f) return;
        var i = Instance;
        if (i.slowLeft > 0f && scale > i.slowScale && i.slowLeft > seconds) return; // a stronger slow-mo is running
        i.slowLeft = i.slowLength = seconds;
        i.slowScale = scale;
        i.Apply();
    }

    static HitStop Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("HitStop");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<HitStop>();
            }
            return instance;
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (paused) { Apply(); return; }
        if (freezeLeft > 0f) freezeLeft -= dt;
        else if (slowLeft > 0f) slowLeft -= dt;
        Apply();
    }

    void Apply()
    {
        if (paused) Time.timeScale = 0f;
        else if (freezeLeft > 0f) Time.timeScale = FrozenTimeScale;
        else if (slowLeft > 0f)
        {
            float easeOutPart = slowLength * 0.4f;
            float t = slowLeft >= easeOutPart ? 0f : 1f - slowLeft / easeOutPart;
            Time.timeScale = Mathf.Lerp(slowScale, 1f, t * t);
        }
        else Time.timeScale = 1f;
    }

    // Leaving play mode mid-freeze must not keep the slow time scale.
    void OnDestroy()
    {
        paused = false;
        Time.timeScale = 1f;
    }
}
