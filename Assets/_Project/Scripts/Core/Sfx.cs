using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// Plays one-shot sounds from Resources/Sfx (placeholders come from the menu KingdomJam > Generate Placeholder SFX;
// a real clip with the same name replaces one). "step" picks a random one of step_1..step_n.
// Each play gets a small random pitch so repeats don't sound copied. All 2D: the camera stays near the player.
public static class Sfx
{
    const int Voices = 12;

    static Dictionary<string, List<AudioClip>> clips;
    static AudioSource[] sources;
    static int next;

    public static void Play(string name, float volume = 1f, float pitch = 1f, float jitter = 0.06f)
    {
        if (clips == null) Load();
        if (!clips.TryGetValue(name, out var list))
        {
            Debug.LogWarning("Sfx: no clip named " + name); // once: the empty entry silences repeats
            clips[name] = list = new List<AudioClip>();
        }
        if (list.Count == 0) return;
        if (sources == null || !sources[0]) MakeSources();

        var s = sources[next];
        next = (next + 1) % Voices; // the oldest voice gets cut if more than 12 play at once
        s.clip = list[Random.Range(0, list.Count)];
        s.volume = volume * GameSettings.Effects;
        s.pitch = pitch * Random.Range(1f - jitter, 1f + jitter);
        s.Play();
    }

    static void Load()
    {
        clips = new Dictionary<string, List<AudioClip>>();
        foreach (var c in Resources.LoadAll<AudioClip>("Sfx"))
        {
            string key = Regex.Replace(c.name, @"_\d+$", "");
            if (!clips.TryGetValue(key, out var list)) clips[key] = list = new List<AudioClip>();
            list.Add(c);
        }
    }

    static void MakeSources()
    {
        var go = new GameObject("Sfx");
        Object.DontDestroyOnLoad(go);
        sources = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++)
        {
            sources[i] = go.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
        }
    }
}
