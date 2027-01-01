using UnityEngine;

[DisallowMultipleComponent]
public class RatchetLoop30Audio : MonoBehaviour
{
    private const string ClipResourcePath = "Audio/RatchetLoop30";
    private const float PlaybackVolume = 0.3f;

    private AudioSource source;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = PlaybackVolume;
        source.clip = Resources.Load<AudioClip>(ClipResourcePath);

        if (source.clip == null)
        {
            Debug.LogWarning($"[RatchetLoop30Audio] Missing AudioClip at Resources/{ClipResourcePath}.");
        }
    }

    // Called once per frame while the box is being rotated. The current cycle
    // is allowed to finish naturally when rotation stops.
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
