using UnityEngine;

[DisallowMultipleComponent]
public class LevelController : MonoBehaviour
{
    [SerializeField] private GameObject boxPrefab;
    [SerializeField] private DeviceConfigLoader loader;
    [SerializeField] private Texture2D backgroundTexture;
    [SerializeField] private float backgroundScrollCycleSeconds = 90f;
    [SerializeField] private float backgroundVignetteStart = 0.35f;
    [SerializeField] private float backgroundVignetteStrength = 0.75f;

    private void Start()
    {
        if (loader == null)
        {
            loader = FindObjectOfType<DeviceConfigLoader>();
        }

        if (boxPrefab == null)
        {
            Debug.LogError("[LevelController] Box prefab is not assigned.");
            return;
        }

        if (loader == null)
        {
            Debug.LogError("[LevelController] DeviceConfigLoader was not found.");
            return;
        }

        GameObject boxInstance = Instantiate(boxPrefab);
        boxInstance.name = boxPrefab.name;

        LevelShadowController.ApplyToBox(boxInstance.transform);
        loader.BuildLevel(boxInstance.transform);
        LevelBackgroundScroller.ConfigureLevelBackground(
            backgroundTexture,
            backgroundScrollCycleSeconds,
            backgroundVignetteStart,
            backgroundVignetteStrength);
    }
}
