using UnityEngine;

[DisallowMultipleComponent]
public class RatchetLoop50Audio : MonoBehaviour
{
    private const string ClipResourcePath = "Audio/RatchetLoop50";
    private const float PlaybackVolume = 0.5f;

    private AudioSource source;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = PlaybackVolume * AudioVolumeSettings.SfxVolume;
        source.clip = Resources.Load<AudioClip>(ClipResourcePath);

        if (source.clip == null)
        {
            Debug.LogWarning($"[RatchetLoop50Audio] Missing AudioClip at Resources/{ClipResourcePath}.");
        }
    }

    private void Update()
    {
        if (source == null)
        {
            return;
        }

        float targetVolume = PlaybackVolume * AudioVolumeSettings.SfxVolume;

        if (!Mathf.Approximately(source.volume, targetVolume))
        {
            source.volume = targetVolume;
        }
    }

    // Called once per frame by DeviceSelector. While active, the two-click loop
    // repeats; when inactive, the current cycle is allowed to finish naturally.
    public void SetActive(bool value)
    {
        if (source == null || source.clip == null)
        {
            return;
        }

        if (value)
        {
            source.loop = true;

            if (!source.isPlaying)
            {
                source.Play();
            }
        }
        else if (source.isPlaying && source.loop)
        {
            source.loop = false;
        }
    }
}
