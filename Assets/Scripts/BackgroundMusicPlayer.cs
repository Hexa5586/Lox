using UnityEngine;

[DisallowMultipleComponent]
public class BackgroundMusicPlayer : MonoBehaviour
{
    private const string ClipResourcePath = "Audio/AmbientGroove";
    private const float PlaybackVolume = 1f;

    private static BackgroundMusicPlayer instance;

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

        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = PlaybackVolume;
        source.clip = Resources.Load<AudioClip>(ClipResourcePath);

        if (source.clip == null)
        {
            Debug.LogWarning($"[BackgroundMusicPlayer] Missing AudioClip at Resources/{ClipResourcePath}.");
            return;
        }

        source.Play();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}
