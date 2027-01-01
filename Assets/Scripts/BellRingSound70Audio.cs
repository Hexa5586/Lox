using UnityEngine;

[DisallowMultipleComponent]
public class BellRingSound70Audio : MonoBehaviour
{
    private const string ClipResourcePath = "Audio/BellRingSound70";
    // The 70% loudness is baked into the clip itself (source amplitude * 0.7).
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
            Debug.LogWarning($"[BellRingSound70Audio] Missing AudioClip at Resources/{ClipResourcePath}.");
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
