using UnityEngine;

[DisallowMultipleComponent]
public class BackgroundMusicPlayer : MonoBehaviour
{
    private const string ClipResourcePath = "Audio/AmbientGroove";
    private const float PlaybackVolume = 1f;

    private static BackgroundMusicPlayer instance;

    private AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
        {
            return;
        }

        var musicObject = new GameObject("BackgroundMusic");
        DontDestroyOnLoad(musicObject);
        musicObject.AddComponent<BackgroundMusicPlayer>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = PlaybackVolume * AudioVolumeSettings.MusicVolume;
        source.clip = Resources.Load<AudioClip>(ClipResourcePath);

        if (source.clip == null)
        {
            Debug.LogWarning($"[BackgroundMusicPlayer] Missing AudioClip at Resources/{ClipResourcePath}.");
            return;
        }

        source.Play();
    }

    private void Update()
    {
        if (source == null)
        {
            return;
        }

        float targetVolume = PlaybackVolume * AudioVolumeSettings.MusicVolume;

        if (!Mathf.Approximately(source.volume, targetVolume))
        {
            source.volume = targetVolume;
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}
