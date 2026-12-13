using System;
using UnityEngine;

public static class GameSettings
{
    public static event Action Changed;

    public static float Master { get => PlayerPrefs.GetFloat("master", 1f); set => Set("master", value); }
    public static float Music { get => PlayerPrefs.GetFloat("music", 0.7f); set => Set("music", value); }
    public static float Effects { get => PlayerPrefs.GetFloat("sfx", 1f); set => Set("sfx", value); }
    public static float Sensitivity { get => PlayerPrefs.GetFloat("sens", 1f); set => Set("sens", value); }

    public static bool InvertY
    {
        get => PlayerPrefs.GetInt("invertY", 0) == 1;
        set { PlayerPrefs.SetInt("invertY", value ? 1 : 0); Apply(); }
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt("fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt("fullscreen", value ? 1 : 0); Screen.fullScreen = value; Apply(); }
    }

    static void Set(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        Apply();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Apply()
    {
        AudioListener.volume = Master;
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
