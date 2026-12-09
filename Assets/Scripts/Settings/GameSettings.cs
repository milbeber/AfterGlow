using UnityEngine;

/// День 19: громкость, разрешение и оконный режим. Живут в PlayerPrefs между запусками.
public static class GameSettings
{
    public const float DefaultVolume = 0.7f;

    public static float MasterVolume { get; private set; } = DefaultVolume;
    public static float MusicVolume { get; private set; } = DefaultVolume;
    public static float EffectsVolume { get; private set; } = DefaultVolume;
    public static float VoiceVolume { get; private set; } = DefaultVolume;
    public static int Width { get; private set; } = 1920;
    public static int Height { get; private set; } = 1080;

    /// 0 — окно, 1 — окно без рамки, 2 — полный экран.
    public static int WindowMode { get; private set; } = 1;

    public static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1366, 768),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1440)
    };

    public static string WindowModeName(int mode)
    {
        switch (mode)
        {
            case 0: return "Оконный";
            case 2: return "Полный экран";
            default: return "Окно без рамки";
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        Load();
#if !UNITY_EDITOR
        ApplyResolution();
#endif
    }

    public static void Load()
    {
        MusicVolume = PlayerPrefs.GetFloat("ag_vol_music", DefaultVolume);
        EffectsVolume = PlayerPrefs.GetFloat("ag_vol_effects", DefaultVolume);
        VoiceVolume = PlayerPrefs.GetFloat("ag_vol_voice", DefaultVolume);
        MasterVolume = MusicVolume;
        Width = PlayerPrefs.GetInt("ag_res_w", 1920);
        Height = PlayerPrefs.GetInt("ag_res_h", 1080);
        WindowMode = Mathf.Clamp(PlayerPrefs.GetInt("ag_window", 1), 0, 2);
        AudioListener.volume = MusicVolume;
    }

    public static void Save(float music, float effects, float voice, int width, int height, int windowMode)
    {
        MusicVolume = Mathf.Clamp01(music);
        EffectsVolume = Mathf.Clamp01(effects);
        VoiceVolume = Mathf.Clamp01(voice);
        MasterVolume = MusicVolume;
        Width = Mathf.Max(640, width);
        Height = Mathf.Max(480, height);
        WindowMode = Mathf.Clamp(windowMode, 0, 2);

        PlayerPrefs.SetFloat("ag_vol_music", MusicVolume);
        PlayerPrefs.SetFloat("ag_vol_effects", EffectsVolume);
        PlayerPrefs.SetFloat("ag_vol_voice", VoiceVolume);
        PlayerPrefs.SetFloat("ag_vol_master", MusicVolume);
        PlayerPrefs.SetInt("ag_res_w", Width);
        PlayerPrefs.SetInt("ag_res_h", Height);
        PlayerPrefs.SetInt("ag_window", WindowMode);
        PlayerPrefs.Save();

        AudioListener.volume = MusicVolume;
        ApplyResolution();
        Debug.Log("[Settings] Сохранено: " + Width + "×" + Height + ", " + WindowModeName(WindowMode)
            + ", музыка " + Mathf.RoundToInt(MusicVolume * 100) + "%"
            + ", эффекты " + Mathf.RoundToInt(EffectsVolume * 100) + "%"
            + ", голос " + Mathf.RoundToInt(VoiceVolume * 100) + "%.");
    }

    public static void ApplyResolution()
    {
        FullScreenMode mode = WindowMode == 0 ? FullScreenMode.Windowed
            : WindowMode == 2 ? FullScreenMode.ExclusiveFullScreen
            : FullScreenMode.FullScreenWindow;
        Screen.SetResolution(Width, Height, mode);
    }
}
