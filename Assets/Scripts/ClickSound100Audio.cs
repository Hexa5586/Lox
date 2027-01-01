using UnityEngine;

[DisallowMultipleComponent]
public class ClickSound100Audio : MonoBehaviour
{
    private const string ClipResourcePath = "Audio/ClickSound100";
    private const float PlaybackVolume = 1f;

    private static ClickSound100Audio instance;

    private AudioClip clip;
    private AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
        {
            return;
        }

        var clickObject = new GameObject("GlobalClickSound");
        DontDestroyOnLoad(clickObject);
        clickObject.AddComponent<ClickSound100Audio>();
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
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = PlaybackVolume;
        clip = Resources.Load<AudioClip>(ClipResourcePath);

        if (clip == null)
        {
            Debug.LogWarning($"[ClickSound100Audio] Missing AudioClip at Resources/{ClipResourcePath}.");
        }
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Play();
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public void Play()
    {
        if (source == null || clip == null)
        {
            return;
        }

        source.PlayOneShot(clip, PlaybackVolume * AudioVolumeSettings.SfxVolume);
    }
}
