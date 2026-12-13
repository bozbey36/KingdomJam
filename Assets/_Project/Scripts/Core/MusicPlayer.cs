using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    static MusicPlayer instance;

    [SerializeField] AudioClip clip;
    [SerializeField] AudioClip combatClip;
    [SerializeField, Range(0f, 1f)] float volume = 0.6f;
    [SerializeField] float fadeTime = 3f;
    [SerializeField] float combatFadeIn = 1.5f;
    [SerializeField] float combatHold = 5f;
    [SerializeField] float loopOverlap = 2.5f;

    class Voice
    {
        public AudioSource source;
        public float gain;
        public float target;
        public float rate;
    }

    readonly List<Voice> voices = new List<Voice>();
    readonly Dictionary<AudioClip, float> resumeAt = new Dictionary<AudioClip, float>();
    AudioClip sceneClip, sceneCombat;
    Voice current;
    float combatUntil;
    Transform player;

    void Awake()
    {
        if (instance && instance != this)
        {
            instance.Adopt(clip, combatClip, volume);
            GetComponent<AudioSource>().enabled = false;
            Destroy(this);
            return;
        }
        instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        var first = GetComponent<AudioSource>();
        first.Stop();
        voices.Add(NewVoice(first));
        Adopt(clip, combatClip, volume);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Adopt(AudioClip main, AudioClip combat, float vol)
    {
        sceneClip = main;
        sceneCombat = combat;
        volume = vol;
        player = null;
    }

    Voice NewVoice(AudioSource s)
    {
        s.loop = false;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = true;
        s.volume = 0f;
        return new Voice { source = s };
    }

    void Update()
    {
        float now = Time.unscaledTime;
        if (EnemyBrain.Engaged > 0) combatUntil = now + combatHold;
        bool combat = sceneCombat && now < combatUntil;

        AudioClip want = sceneClip;
        if (combat) want = sceneCombat;
        else
        {
            var zone = MusicZone.Find(PlayerPosition());
            if (zone && zone.Clip) want = zone.Clip;
        }

        float fade = combat ? combatFadeIn : fadeTime;
        if (current == null || current.source.clip != want) SwitchTo(want, fade);
        else if (want && current.source.isPlaying && current.source.time >= want.length - loopOverlap) Play(want, 0f, loopOverlap);

        Mix();
    }

    void SwitchTo(AudioClip want, float fade)
    {
        foreach (var v in voices)
        {
            if (v.source.clip == want && want && v.source.isPlaying && v.source.time < want.length - loopOverlap)
            {
                FadeAllBut(v, fade);
                v.target = 1f;
                v.rate = 1f / fade;
                current = v;
                return;
            }
        }
        if (!want)
        {
            FadeAllBut(null, fade);
            current = null;
            return;
        }
        float start = 0f;
        if (want != sceneCombat && resumeAt.TryGetValue(want, out var t) && t < want.length - loopOverlap * 2f) start = t;
        Play(want, start, fade);
    }

    void Play(AudioClip want, float start, float fade)
    {
        Voice v = null;
        foreach (var x in voices) if (!x.source.isPlaying && x.gain <= 0f) { v = x; break; }
        if (v == null) { v = NewVoice(gameObject.AddComponent<AudioSource>()); voices.Add(v); }
        FadeAllBut(v, fade);
        v.source.clip = want;
        v.source.time = start;
        v.gain = 0f;
        v.target = 1f;
        v.rate = 1f / Mathf.Max(0.05f, fade);
        v.source.Play();
        current = v;
    }

    void FadeAllBut(Voice keep, float fade)
    {
        foreach (var v in voices)
        {
            if (v == keep || v.target <= 0f) continue;
            v.target = 0f;
            v.rate = 1f / Mathf.Max(0.05f, fade);
        }
    }

    void Mix()
    {
        float dt = Time.unscaledDeltaTime;
        float master = volume * GameSettings.Music;
        foreach (var v in voices)
        {
            v.gain = Mathf.MoveTowards(v.gain, v.target, v.rate * dt);
            v.source.volume = master * Mathf.Sin(v.gain * Mathf.PI * 0.5f);
            if (v.gain <= 0f && v.target <= 0f && v.source.isPlaying)
            {
                if (v.source.clip) resumeAt[v.source.clip] = v.source.time;
                v.source.Stop();
            }
        }
    }

    Vector3 PlayerPosition()
    {
        if (player == null)
        {
            var go = GameObject.FindWithTag("Player");
            if (go == null) return new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            player = go.transform;
        }
        return player.position;
    }
}
