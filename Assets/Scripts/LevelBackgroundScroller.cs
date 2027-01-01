using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class LevelBackgroundScroller : MonoBehaviour
{
    private const string DefaultTextureResourcePath = "Textures/Level1Bg1080";
    private const string ShaderResourcePath = "Shaders/LevelBackground";
    private const float DefaultScrollCycleSeconds = 90f;
    private const float DefaultVignetteStart = 0.35f;
    private const float DefaultVignetteStrength = 0.75f;
    private const int BackgroundLayer = 30;
    private const float BackgroundCameraDepth = -100f;

    private static LevelBackgroundScroller instance;

    private Camera backgroundCamera;
    private Transform quadTransform;
    private Material material;
    private Texture2D texture;
    private Mesh quadMesh;
    private float scrollOffset;
    private float scrollCycleSeconds = DefaultScrollCycleSeconds;
    private float vignetteStart = DefaultVignetteStart;
    private float vignetteStrength = DefaultVignetteStrength;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null || FindObjectOfType<LevelBackgroundScroller>() != null)
        {
            return;
        }

        var backgroundObject = new GameObject("LevelBackground");
        DontDestroyOnLoad(backgroundObject);
        backgroundObject.AddComponent<LevelBackgroundScroller>();
    }

    public static void ConfigureLevelBackground(
        Texture2D levelTexture,
        float cycleSeconds,
        float vignetteStartValue,
        float vignetteStrengthValue)
    {
        if (instance == null)
        {
            EnsureInstance();
        }

        if (instance == null)
        {
            var backgroundObject = new GameObject("LevelBackground");
            DontDestroyOnLoad(backgroundObject);
            backgroundObject.AddComponent<LevelBackgroundScroller>();
        }

        if (instance != null)
        {
            instance.ApplyLevelConfig(
                levelTexture,
                cycleSeconds,
                vignetteStartValue,
                vignetteStrengthValue);
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        texture = Resources.Load<Texture2D>(DefaultTextureResourcePath);

        if (texture != null)
        {
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
        }
        else
        {
            Debug.LogWarning(
                $"[LevelBackgroundScroller] Missing Texture2D at Resources/{DefaultTextureResourcePath}.");
        }

        Shader shader = Resources.Load<Shader>(ShaderResourcePath);

        if (shader == null)
        {
            shader = Shader.Find("Lox/LevelBackground");
        }

        if (shader == null)
        {
            shader = Shader.Find("Unlit/Texture");
        }

        if (shader == null)
        {
            Debug.LogWarning("[LevelBackgroundScroller] Missing background shader.");
            return;
        }

        CreateBackgroundCamera();
        CreateQuad(shader);
        ApplyMaterialConfig();
        ApplyLayout();
    }

    private void ApplyLevelConfig(
        Texture2D levelTexture,
        float cycleSeconds,
        float vignetteStartValue,
        float vignetteStrengthValue)
    {
        if (levelTexture != null)
        {
            levelTexture.wrapMode = TextureWrapMode.Repeat;
            levelTexture.filterMode = FilterMode.Bilinear;
            texture = levelTexture;

            if (material != null)
            {
                material.mainTexture = texture;
            }
        }

        scrollCycleSeconds = cycleSeconds > 0f
            ? cycleSeconds
            : DefaultScrollCycleSeconds;
        vignetteStart = Mathf.Clamp01(vignetteStartValue);
        vignetteStrength = Mathf.Clamp01(vignetteStrengthValue);
        scrollOffset = 0f;

        ApplyMaterialConfig();
        ApplyLayout();
    }

    private void ApplyMaterialConfig()
    {
        if (material == null)
        {
            return;
        }

        material.mainTexture = texture;
        material.SetFloat("_VignetteStart", vignetteStart);
        material.SetFloat("_VignetteStrength", vignetteStrength);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        if (material != null)
        {
            Destroy(material);
        }

        if (quadMesh != null)
        {
            Destroy(quadMesh);
        }
    }

    private void LateUpdate()
    {
        if (material != null)
        {
            scrollOffset = Mathf.Repeat(
                scrollOffset + Time.unscaledDeltaTime / scrollCycleSeconds,
                1f);
        }

        ApplyLayout();
        SyncMainCamera();
    }

    private void CreateBackgroundCamera()
    {
        var cameraObject = new GameObject("LevelBackgroundCamera");
        cameraObject.transform.SetParent(transform, false);
        backgroundCamera = cameraObject.AddComponent<Camera>();
        backgroundCamera.clearFlags = CameraClearFlags.SolidColor;
        backgroundCamera.backgroundColor = Color.black;
        backgroundCamera.orthographic = true;
        backgroundCamera.orthographicSize = 1f;
        backgroundCamera.nearClipPlane = 0.1f;
        backgroundCamera.farClipPlane = 10f;
        backgroundCamera.depth = BackgroundCameraDepth;
        backgroundCamera.cullingMask = 1 << BackgroundLayer;
        backgroundCamera.useOcclusionCulling = false;
        backgroundCamera.allowHDR = false;
        backgroundCamera.allowMSAA = false;
    }

    private void CreateQuad(Shader shader)
    {
        var quadObject = new GameObject("LevelBackgroundQuad");
        quadObject.layer = BackgroundLayer;
        quadObject.transform.SetParent(transform, false);
        quadObject.transform.localPosition = new Vector3(0f, 0f, 1f);
        quadTransform = quadObject.transform;

        quadMesh = CreateQuadMesh();
        var meshFilter = quadObject.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = quadMesh;

        material = new Material(shader);
        material.mainTexture = texture;
        material.SetFloat("_VignetteStart", vignetteStart);
        material.SetFloat("_VignetteStrength", vignetteStrength);

        var meshRenderer = quadObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    private void ApplyLayout()
    {
        if (quadTransform == null || material == null)
        {
            return;
        }

        float screenWidth = Mathf.Max(1, Screen.width);
        float screenHeight = Mathf.Max(1, Screen.height);
        float screenAspect = screenWidth / screenHeight;

        // Orthographic size 1 shows 2 world units vertically, so the quad
        // always matches the window height exactly.
        quadTransform.localScale = new Vector3(screenAspect * 2f, 2f, 1f);

        float textureAspect = texture != null && texture.height > 0
            ? (float)texture.width / texture.height
            : 16f / 9f;

        material.mainTextureScale = new Vector2(screenAspect / textureAspect, 1f);
        material.mainTextureOffset = new Vector2(scrollOffset, 0f);
    }

    private void SyncMainCamera()
    {
        Camera mainCamera = Camera.main;

        if (mainCamera == null || mainCamera == backgroundCamera)
        {
            return;
        }

        if (mainCamera.clearFlags != CameraClearFlags.Depth)
        {
            mainCamera.clearFlags = CameraClearFlags.Depth;
        }

        int backgroundMask = 1 << BackgroundLayer;

        if ((mainCamera.cullingMask & backgroundMask) != 0)
        {
            mainCamera.cullingMask &= ~backgroundMask;
        }
    }

    private static Mesh CreateQuadMesh()
    {
        var mesh = new Mesh { name = "LevelBackgroundQuadMesh" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f)
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f)
        };
        mesh.triangles = new[] { 0, 3, 2, 0, 2, 1 };
        mesh.RecalculateBounds();
        return mesh;
    }
}
