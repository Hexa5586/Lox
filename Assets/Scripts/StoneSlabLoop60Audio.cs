using UnityEngine;

[DisallowMultipleComponent]
public class StoneSlabLoop60Audio : MonoBehaviour
{
    private const string ClipResourcePath = "Audio/StoneSlabLoop60";
    private const float PlaybackVolume = 0.6f;
    private const float MinimumPlaybackTime = 0.1f;

    private AudioSource source;
    private bool actionActive;
    private float playbackStartTime;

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
            Debug.LogWarning($"[StoneSlabLoop60Audio] Missing AudioClip at Resources/{ClipResourcePath}.");
        }
    }

    private void Update()
    {
        if (source != null)
        {
            float targetVolume = PlaybackVolume * AudioVolumeSettings.SfxVolume;

            if (!Mathf.Approximately(source.volume, targetVolume))
            {
                source.volume = targetVolume;
            }
        }

        if (actionActive || source == null || !source.isPlaying)
        {
            return;
        }

        if (Time.unscaledTime - playbackStartTime >= MinimumPlaybackTime)
        {
            source.Stop();
        }
    }

    // Called once per frame by DeviceSelector. The loop stops as soon as the
    // device stops moving/rotating, but any brief tap still plays 0.1 s.
    public void SetActive(bool value)
    {
        if (source == null || source.clip == null)
        {
            return;
        }

        if (value)
        {
            if (!actionActive)
            {
                playbackStartTime = Time.unscaledTime;
            }

            actionActive = true;

            if (!source.isPlaying)
            {
                source.Play();
            }
        }
        else
        {
            actionActive = false;

            if (source.isPlaying && Time.unscaledTime - playbackStartTime >= MinimumPlaybackTime)
            {
                source.Stop();
            }
        }
    }
}
