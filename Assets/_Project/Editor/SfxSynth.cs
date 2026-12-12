using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Placeholder SFX built from filtered noise and sine sweeps: simple, dry sounds that suit the low-poly look.
// Writes 16-bit mono WAVs to Audio/Resources/Sfx, where Sfx.Play finds them by name ("step" -> step_1..step_n).
// Tweak a recipe and run the menu again; the clips are overwritten in place.
public static class SfxSynth
{
    const int Rate = 44100;
    const string Folder = "Assets/_Project/Audio/Resources/Sfx";
    static System.Random rng;

    [MenuItem("KingdomJam/Generate Placeholder SFX")]
    public static void Generate()
    {
        Directory.CreateDirectory(Folder);
        rng = new System.Random(7); // same clips every run

        for (int i = 1; i <= 4; i++) Write("step_" + i, Step(0.8f + 0.12f * i));
        Write("swing_1", Swing(0.2f, 500f, 2600f));
        Write("swing_2", Swing(0.18f, 600f, 3000f));
        Write("swing_heavy", SwingHeavy());
        Write("hit_1", Hit(1f));
        Write("hit_2", Hit(1.15f));
        Write("hit_heavy", HitHeavy());
        Write("jump", Jump());
        Write("land", Land());
        Write("dash", Dash());
        Write("hurt", Hurt());
        Write("hurt_shield", HurtShield());
        Write("enemy_death", EnemyDeath());
        Write("coin", Coin());
        Write("blip", Blip());
        Write("bond", Bond());

        AssetDatabase.Refresh();
        Debug.Log("Placeholder SFX written to " + Folder);
    }

    // ---- Recipes (times in seconds) ----

    // Dull dirt step: a soft noise scuff over a low thump.
    static float[] Step(float tone)
    {
        var b = Buf(0.14f);
        AddNoise(b, 0.8f, t => 900f * tone, Perc(0.002f, 0.025f), 120f);
        AddTone(b, 0.7f, 110f * tone, 70f * tone, Perc(0.002f, 0.03f));
        return Normalize(b, 0.5f);
    }

    // Whoosh: noise whose brightness rises and falls with the swing.
    static float[] Swing(float len, float low, float high)
    {
        var b = Buf(len);
        var shape = Bell(len, 0.45f);
        AddNoise(b, 1f, t => low + (high - low) * shape(t), shape, low * 0.5f);
        return Normalize(b, 0.55f);
    }

    static float[] SwingHeavy()
    {
        var b = Buf(0.34f);
        var shape = Bell(0.34f, 0.5f);
        AddNoise(b, 1f, t => 250f + 1250f * shape(t), shape, 120f);
        AddTone(b, 0.25f, 90f, 60f, shape);
        return Normalize(b, 0.65f);
    }

    // Blade into body: a dropping thud plus a short bright crack.
    static float[] Hit(float pitch)
    {
        var b = Buf(0.25f);
        AddTone(b, 1f, 180f * pitch, 55f * pitch, Perc(0.001f, 0.06f));
        AddNoise(b, 0.9f, t => 4000f * Mathf.Exp(-t * 30f) + 300f, Perc(0.0005f, 0.02f));
        return Normalize(b, 0.85f);
    }

    static float[] HitHeavy()
    {
        var b = Buf(0.45f);
        AddTone(b, 1f, 130f, 40f, Perc(0.001f, 0.12f));
        AddTone(b, 0.6f, 65f, 35f, Perc(0.002f, 0.18f));
        AddNoise(b, 0.9f, t => 3000f * Mathf.Exp(-t * 15f) + 200f, Perc(0.001f, 0.05f));
        return Normalize(b, 0.95f);
    }

    static float[] Jump()
    {
        var b = Buf(0.16f);
        AddNoise(b, 0.7f, t => 500f + 2500f * t / 0.16f, Bell(0.16f, 0.3f), 300f);
        AddTone(b, 0.25f, 180f, 320f, Perc(0.005f, 0.05f));
        return Normalize(b, 0.4f);
    }

    static float[] Land()
    {
        var b = Buf(0.22f);
        AddNoise(b, 0.8f, t => 1200f * Mathf.Exp(-t * 20f) + 200f, Perc(0.001f, 0.04f), 60f);
        AddTone(b, 1f, 120f, 50f, Perc(0.001f, 0.06f));
        return Normalize(b, 0.65f);
    }

    static float[] Dash()
    {
        var b = Buf(0.28f);
        var shape = Bell(0.28f, 0.25f);
        AddNoise(b, 1f, t => 400f + 3600f * shape(t), shape, 250f);
        return Normalize(b, 0.55f);
    }

    // Health hit: a low punch. Shield hit: a glassy ping so the two read apart.
    static float[] Hurt()
    {
        var b = Buf(0.3f);
        AddTone(b, 1f, 220f, 90f, Perc(0.002f, 0.08f));
        AddNoise(b, 0.7f, t => 1500f * Mathf.Exp(-t * 12f) + 200f, Perc(0.001f, 0.05f));
        return Normalize(b, 0.8f);
    }

    static float[] HurtShield()
    {
        var b = Buf(0.45f);
        AddTone(b, 0.6f, 1320f, 1250f, Perc(0.001f, 0.12f));
        AddTone(b, 0.4f, 1980f, 1900f, Perc(0.001f, 0.08f));
        AddNoise(b, 0.4f, t => 6000f, Perc(0.0005f, 0.01f), 2000f);
        return Normalize(b, 0.6f);
    }

    // "Poof": a falling tone under a noise puff.
    static float[] EnemyDeath()
    {
        var b = Buf(0.5f);
        AddNoise(b, 0.8f, t => 2500f * Mathf.Exp(-t * 6f) + 150f, Perc(0.002f, 0.12f));
        AddTone(b, 0.8f, 260f, 70f, Perc(0.005f, 0.18f));
        return Normalize(b, 0.8f);
    }

    // "Tink": C7 with two bright partials. Sfx raises the pitch for coins in a row.
    static float[] Coin()
    {
        var b = Buf(0.35f);
        AddTone(b, 0.7f, 2093f, 2093f, Perc(0.001f, 0.08f));
        AddTone(b, 0.35f, 3136f, 3136f, Perc(0.001f, 0.05f));
        AddTone(b, 0.2f, 4186f, 4186f, Perc(0.001f, 0.03f));
        return Normalize(b, 0.5f);
    }

    // Speech blip (one per letter): a short buzzy beep, sine plus its 3rd harmonic.
    static float[] Blip()
    {
        var b = Buf(0.06f);
        AddTone(b, 1f, 620f, 600f, Perc(0.002f, 0.025f));
        AddTone(b, 0.35f, 1860f, 1800f, Perc(0.002f, 0.02f));
        return Normalize(b, 0.45f);
    }

    static float[] Bond()
    {
        var b = Buf(1.4f);
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int n = 0; n < notes.Length; n++)
        {
            float start = n * 0.09f;
            AddTone(b, 0.5f, notes[n], notes[n], t => t < start ? 0f : Perc(0.005f, 0.5f)(t - start));
        }
        AddNoise(b, 0.25f, t => 7000f, Bell(1.4f, 0.3f), 3000f);
        return Normalize(b, 0.6f);
    }

    // ---- Building blocks ----

    static float[] Buf(float seconds) => new float[(int)(seconds * Rate)];

    // Fast attack, exponential decay (decay = seconds to fall to ~37%).
    static Func<float, float> Perc(float attack, float decay) =>
        t => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);

    // Smooth rise to the peak (fraction of len), smooth fall to zero at len.
    static Func<float, float> Bell(float len, float peak) => t =>
    {
        float x = t / len;
        float y = Mathf.Clamp01(x < peak ? x / peak : 1f - (x - peak) / (1f - peak));
        return y * y * (3f - 2f * y);
    };

    // White noise through a low-pass at cutoff(t) Hz, optionally minus a low-pass at highPass Hz (= band-pass).
    static void AddNoise(float[] b, float gain, Func<float, float> cutoff, Func<float, float> env, float highPass = 0f)
    {
        float lp = 0f, low = 0f;
        float hpCoef = 1f - Mathf.Exp(-2f * Mathf.PI * highPass / Rate);
        for (int i = 0; i < b.Length; i++)
        {
            float t = (float)i / Rate;
            lp += ((float)(rng.NextDouble() * 2.0 - 1.0) - lp) * (1f - Mathf.Exp(-2f * Mathf.PI * cutoff(t) / Rate));
            float s = lp;
            if (highPass > 0f) { low += (lp - low) * hpCoef; s = lp - low; }
            b[i] += s * gain * env(t);
        }
    }

    // Sine gliding exponentially from f0 to f1 Hz over the buffer.
    static void AddTone(float[] b, float gain, float f0, float f1, Func<float, float> env)
    {
        double phase = 0.0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = (float)i / Rate;
            float f = f0 * Mathf.Pow(f1 / f0, (float)i / b.Length);
            phase += 2.0 * Math.PI * f / Rate;
            b[i] += (float)Math.Sin(phase) * gain * env(t);
        }
    }

    // Scale to the peak level and fade the last 5 ms so the clip never ends on a click.
    static float[] Normalize(float[] b, float peak)
    {
        float max = 1e-6f;
        foreach (var s in b) max = Mathf.Max(max, Mathf.Abs(s));
        int fade = Rate / 200;
        for (int i = 0; i < b.Length; i++)
            b[i] *= peak / max * Mathf.Clamp01((float)(b.Length - 1 - i) / fade);
        return b;
    }

    static void Write(string name, float[] b)
    {
        using (var w = new BinaryWriter(File.Create(Path.Combine(Folder, name + ".wav"))))
        {
            w.Write("RIFF".ToCharArray()); w.Write(36 + b.Length * 2); w.Write("WAVE".ToCharArray());
            w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(b.Length * 2);
            foreach (var s in b) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
        }
    }
}
