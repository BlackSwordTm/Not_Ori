using UnityEngine;

/// <summary>Пользовательские настройки (PlayerPrefs): громкость, экран, тряска камеры.</summary>
public static class SettingsStore
{
    const string KeyMaster = "notori.volume.master";
    const string KeyMusic = "notori.volume.music";
    const string KeySfx = "notori.volume.sfx";
    const string KeyFullscreen = "notori.video.fullscreen";
    const string KeyShake = "notori.video.shake";
    const string KeyHints = "notori.ui.hints";

    static bool _loaded;

    public static float MasterVolume { get; private set; } = 0.8f;
    public static float MusicVolume { get; private set; } = 0.65f;
    public static float SfxVolume { get; private set; } = 0.8f;
    public static bool Fullscreen { get; private set; } = true;
    public static bool CameraShake { get; private set; } = true;
    public static bool ShowHints { get; private set; } = true;

    public static void Load()
    {
        if (_loaded)
            return;
        _loaded = true;

        MasterVolume = PlayerPrefs.GetFloat(KeyMaster, 0.8f);
        MusicVolume = PlayerPrefs.GetFloat(KeyMusic, 0.65f);
        SfxVolume = PlayerPrefs.GetFloat(KeySfx, 0.8f);
        Fullscreen = PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        CameraShake = PlayerPrefs.GetInt(KeyShake, 1) == 1;
        ShowHints = PlayerPrefs.GetInt(KeyHints, 1) == 1;

        Apply();
    }

    public static void SetMaster(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(KeyMaster, MasterVolume);
        Apply();
    }

    public static void SetMusic(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(KeyMusic, MusicVolume);
        Apply();
        if (AudioDirector.Instance != null)
            AudioDirector.Instance.ApplyVolumes();
    }

    public static void SetSfx(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(KeySfx, SfxVolume);
        Apply();
        if (AudioDirector.Instance != null)
            AudioDirector.Instance.ApplyVolumes();
    }

    public static void SetFullscreen(bool value)
    {
        Fullscreen = value;
        PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0);
        Apply();
    }

    public static void SetCameraShake(bool value)
    {
        CameraShake = value;
        PlayerPrefs.SetInt(KeyShake, value ? 1 : 0);
    }

    public static void SetHints(bool value)
    {
        ShowHints = value;
        PlayerPrefs.SetInt(KeyHints, value ? 1 : 0);
    }

    public static void SaveAll()
    {
        PlayerPrefs.Save();
    }

    static void Apply()
    {
        AudioListener.volume = Mathf.Clamp01(MasterVolume);

        if (Application.isEditor)
            return;

        Screen.fullScreen = Fullscreen;
    }
}
