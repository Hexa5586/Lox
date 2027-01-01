using UnityEngine;

public static class AudioVolumeSettings
{
    private const string MusicVolumeKey = "Audio.MusicVolume";
    private const string SfxVolumeKey = "Audio.SfxVolume";

    private static bool loaded;
    private static float musicVolume = 1f;
    private static float sfxVolume = 1f;

    public static float MusicVolume
    {
        get
        {
            EnsureLoaded();
            return musicVolume;
        }
    }

    public static float SfxVolume
    {
        get
        {
            EnsureLoaded();
            return sfxVolume;
        }
    }

    public static void SetMusicVolume(float value)
    {
        EnsureLoaded();
        value = Mathf.Clamp01(value);

        if (Mathf.Approximately(musicVolume, value))
        {
            return;
        }

        musicVolume = value;
        PlayerPrefs.SetFloat(MusicVolumeKey, value);
    }

    public static void SetSfxVolume(float value)
    {
        EnsureLoaded();
        value = Mathf.Clamp01(value);

        if (Mathf.Approximately(sfxVolume, value))
        {
            return;
        }

        sfxVolume = value;
        PlayerPrefs.SetFloat(SfxVolumeKey, value);
    }

    private static void EnsureLoaded()
    {
        if (loaded)
        {
            return;
        }

        loaded = true;
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));
    }
}
