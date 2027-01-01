using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class LevelShadowController : MonoBehaviour
{
    private const float ShadowDistance = 16f;
    private const float ShadowStrength = 0.45f;
    private const float ShadowBias = 0.01f;
    private const float ShadowNormalBias = 0.05f;
    private const float ShadowNearPlane = 0.1f;
    private const float Cascade2Split = 0.5625f;

    private static LevelShadowController instance;

    private Light directionalLight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null || FindObjectOfType<LevelShadowController>() != null)
        {
            return;
        }

        var shadowObject = new GameObject("LevelShadowController");
        DontDestroyOnLoad(shadowObject);
        shadowObject.AddComponent<LevelShadowController>();
    }

    public static void ApplyToBox(Transform boxRoot)
    {
        if (boxRoot == null)
        {
            return;
        }

        EnsureInstance();

        if (instance == null)
        {
            return;
        }

        instance.ConfigureDirectionalLight();
        instance.ConfigureStaticSurfaces(boxRoot);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplySettings();
    }

    private void Start()
    {
        ApplySettings();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void LateUpdate()
    {
        if (directionalLight == null)
        {
            ApplySettings();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySettings();
    }

    private void ApplySettings()
    {
        ConfigureDirectionalLight();
        ConfigureStaticSurfaces(null);
    }

    private void ConfigureDirectionalLight()
    {
        if (directionalLight == null)
        {
            Light[] lights = FindObjectsOfType<Light>();

            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    directionalLight = lights[i];
                    break;
                }
            }
        }

        if (directionalLight == null)
        {
            return;
        }

        directionalLight.shadows = LightShadows.Soft;
        directionalLight.shadowStrength = ShadowStrength;
        directionalLight.shadowBias = ShadowBias;
        directionalLight.shadowNormalBias = ShadowNormalBias;
        directionalLight.shadowNearPlane = ShadowNearPlane;

        QualitySettings.shadowDistance = ShadowDistance;
        QualitySettings.shadowCascades = 2;
        QualitySettings.shadowCascade2Split = Cascade2Split;
    }

    private void ConfigureStaticSurfaces(Transform boxRoot)
    {
        MeshRenderer[] renderers = boxRoot != null
            ? boxRoot.GetComponentsInChildren<MeshRenderer>(true)
            : FindObjectsOfType<MeshRenderer>();

        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer renderer = renderers[i];

            if (renderer == null)
            {
                continue;
            }

            if (IsUnderNamed(renderer.transform, "AluminumEdging"))
            {
                // The aluminum edging is opaque metal and must block the main
                // directional light instead of letting it pass through.
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                continue;
            }

            if (IsUnderNamed(renderer.transform, "Shell"))
            {
                // The outer acrylic shell stays transparent and never casts shadows.
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                continue;
            }

            if (IsUnderNamed(renderer.transform, "BoundaryWalls"))
            {
                // Boundary walls are opaque frosted walls inside the box; they
                // cast and receive shadows, blocking light like solid geometry.
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                continue;
            }

            if (IsUnderNamed(renderer.transform, "Liner"))
            {
                // The frosted liner is part of the closed box shell geometry and
                // blocks the main directional light when facing it.
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }
    }

    private static bool IsUnderNamed(Transform target, string name)
    {
        Transform current = target;

        while (current != null)
        {
            if (current.name == name)
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }
}
