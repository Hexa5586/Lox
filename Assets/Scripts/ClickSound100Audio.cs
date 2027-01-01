using UnityEngine;

[DisallowMultipleComponent]
public class ClickSound100Audio : MonoBehaviour
{
    private const string ClipResourcePath = "Audio/ClickSound100";
    private const float PlaybackVolume = 1f;

    private AudioClip clip;
    private AudioSource source;

    private void Awake()
    {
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

    public void Play()
    {
        if (source == null || clip == null)
        {
            return;
        }

        source.PlayOneShot(clip, 1f);
    }
}
