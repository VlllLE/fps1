using UnityEngine;

/// <summary>3D player skin stage for the desktop lobby: lit preview layer, turntable rotation and spotlight.</summary>
[DisallowMultipleComponent]
public sealed class LobbyPlayerStage : MonoBehaviour
{
    public const int PreviewLayer = 29;

    private static readonly Vector3 StageWorldOffset = new Vector3(0f, -2500f, 0f);

    [SerializeField] private Transform pivot;
    [SerializeField] private float rotationSpeed = 22f;

    private Camera stageCamera;
    private RenderTexture renderTexture;
    private Transform previewRoot;
    private GameObject previewInstance;
    private string shownSkinId;
    private Light keyLight;
    private Light rimLight;
    private bool turntableEnabled = true;

    public RenderTexture Texture => renderTexture;
    public int PreviewLayerIndex => PreviewLayer;
    public Camera StageCamera => stageCamera;

    private void Awake()
    {
        transform.position = StageWorldOffset;
        if (pivot == null)
        {
            var pivotObject = new GameObject("Pivot");
            pivotObject.transform.SetParent(transform, false);
            pivot = pivotObject.transform;
        }

        BuildEnvironment();
        BuildCamera();
        BuildLights();
        RefreshPreview(PlayerSkins.SelectedId);
    }

    private void OnDestroy()
    {
        DestroyPreview();
        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }
    }

    private void Update()
    {
        if (turntableEnabled && pivot != null && rotationSpeed != 0f)
            pivot.localRotation = Quaternion.Euler(0f, pivot.localEulerAngles.y + rotationSpeed * Time.unscaledDeltaTime, 0f);
    }

    /// <summary>
    /// Stops the turntable and faces the preview at the stage camera. CreatePreview uses +Z forward; the stage
    /// camera sits on -Z looking +Z, so Y=180 puts the face toward the lens. Pulls the camera back for a full-body frame.
    /// </summary>
    public void FaceCameraFullBody()
    {
        turntableEnabled = false;
        if (pivot != null)
            pivot.localRotation = Quaternion.Euler(0f, 180f, 0f);
        if (stageCamera != null)
        {
            // Full-body frame including head/wings; CreatePreview faces +Z so Y=180 above faces the lens.
            stageCamera.transform.localPosition = new Vector3(0f, 1.15f, -4.25f);
            stageCamera.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            stageCamera.fieldOfView = 30f;
        }
    }

    public void ResumeTurntable()
    {
        turntableEnabled = true;
    }

    public void RefreshPreview(string skinId)
    {
        if (string.IsNullOrEmpty(skinId))
            skinId = PlayerSkins.DefaultId;
        if (previewInstance != null && shownSkinId == skinId)
            return;

        DestroyPreview();
        shownSkinId = skinId;
        if (previewRoot == null)
        {
            var root = new GameObject("PreviewRoot");
            root.transform.SetParent(pivot, false);
            previewRoot = root.transform;
        }

        previewInstance = PlayerSkins.CreatePreview(skinId, previewRoot);
        if (previewInstance == null)
        {
            shownSkinId = null;
            return;
        }

        SetLayerRecursive(previewInstance.transform, PreviewLayer);
        if (!turntableEnabled)
            FaceCameraFullBody();
    }

    private void DestroyPreview()
    {
        if (previewInstance != null)
        {
            Destroy(previewInstance);
            previewInstance = null;
        }

        shownSkinId = null;
    }

    private void BuildEnvironment()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "StageFloor";
        floor.transform.SetParent(transform, false);
        floor.transform.localPosition = new Vector3(0f, -0.02f, 0f);
        floor.transform.localScale = new Vector3(2.8f, 0.04f, 2.8f);
        floor.GetComponent<Collider>().enabled = false;
        SetLayerRecursive(floor.transform, PreviewLayer);
        if (floor.TryGetComponent(out Renderer floorRenderer))
            floorRenderer.sharedMaterial = StageMaterial(new Color(0.12f, 0.14f, 0.18f));

        var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedestal.name = "Pedestal";
        pedestal.transform.SetParent(transform, false);
        pedestal.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        pedestal.transform.localScale = new Vector3(0.9f, 0.05f, 0.9f);
        pedestal.GetComponent<Collider>().enabled = false;
        SetLayerRecursive(pedestal.transform, PreviewLayer);
        if (pedestal.TryGetComponent(out Renderer pedestalRenderer))
            pedestalRenderer.sharedMaterial = StageMaterial(new Color(0.08f, 0.1f, 0.14f));
    }

    private void BuildCamera()
    {
        var cameraObject = new GameObject("LobbyStageCamera");
        cameraObject.transform.SetParent(transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 1.15f, -2.75f);
        cameraObject.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
        stageCamera = cameraObject.AddComponent<Camera>();
        stageCamera.clearFlags = CameraClearFlags.SolidColor;
        stageCamera.backgroundColor = new Color(0.04f, 0.06f, 0.1f, 1f);
        stageCamera.cullingMask = 1 << PreviewLayer;
        stageCamera.fieldOfView = 32f;
        stageCamera.nearClipPlane = 0.1f;
        stageCamera.farClipPlane = 12f;
        stageCamera.depth = -20f;

        renderTexture = new RenderTexture(960, 1200, 24, RenderTextureFormat.ARGB32)
        {
            name = "LobbyPlayerPreview",
            antiAliasing = 4
        };
        stageCamera.targetTexture = renderTexture;
    }

    private void BuildLights()
    {
        keyLight = CreateLight("Key", new Vector3(1.2f, 2.4f, -1.5f), Quaternion.Euler(42f, -24f, 0f), 1.35f, new Color(1f, 0.96f, 0.9f));
        rimLight = CreateLight("Rim", new Vector3(-1.4f, 1.8f, 1.2f), Quaternion.Euler(18f, 140f, 0f), 0.85f, new Color(0.55f, 0.72f, 1f));
        var fill = CreateLight("Fill", new Vector3(0f, 1.2f, 2f), Quaternion.Euler(10f, 180f, 0f), 0.35f, new Color(0.75f, 0.82f, 0.95f));
        fill.shadows = LightShadows.None;
    }

    private Light CreateLight(string name, Vector3 localPosition, Quaternion localRotation, float intensity, Color color)
    {
        var lightObject = new GameObject(name);
        lightObject.transform.SetParent(transform, false);
        lightObject.transform.localPosition = localPosition;
        lightObject.transform.localRotation = localRotation;
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.color = color;
        light.cullingMask = 1 << PreviewLayer;
        light.shadows = LightShadows.Soft;
        return light;
    }

    private static Material StageMaterial(Color color)
    {
        Shader shader = Shader.Find("Standard");
        var material = new Material(shader != null ? shader : Shader.Find("Diffuse"));
        material.color = color;
        if (shader != null && shader.name == "Standard")
            material.SetFloat("_Glossiness", 0.35f);
        return material;
    }

    private static void SetLayerRecursive(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++)
            SetLayerRecursive(root.GetChild(i), layer);
    }
}