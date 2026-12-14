using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Track selection followed by a race setup panel: pick the car (with a live 3D preview picture),
/// choose day or night, then start the race. Every reference and preview value is Inspector editable.
/// </summary>
public class TrackSelectionManager : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("List of tracks. To add a track, add a TrackConfiguration to this asset's list.")]
    public GameConfiguration gameConfiguration;

    [Header("Track UI References")]
    public Image previewImage;
    public Text nameText;
    public Text difficultyText;

    [Header("Race Setup Panel")]
    [Tooltip("Panel shown after a track has been chosen.")]
    public GameObject setupPanel;
    [Tooltip("RawImage that shows the live 3D preview of the selected car.")]
    public RawImage carPreview;
    public Text setupCarName;
    public Text setupCarCategory;
    public Text setupCarSpec;
    public Text setupTimeLabel;
    [Tooltip("Left-to-right fill images of the speed / acceleration / handling / braking bars.")]
    public Image[] statFills;

    [Header("Car Preview Camera")]
    [Tooltip("Camera offset from the preview car (the car faces +Z).")]
    public Vector3 previewPosition = new Vector3(3.8f, 1.7f, 6.0f);
    [Tooltip("Point the preview camera looks at, relative to the car.")]
    public Vector3 previewLookAt = new Vector3(0f, 0.55f, 0f);
    [Range(10f, 90f)] public float previewFieldOfView = 30f;
    public Vector2 previewResolution = new Vector2(720f, 405f);
    [Range(0f, 2f)] public float previewFillIntensity = 0.7f;
    [Range(0f, 2f)] public float previewRimIntensity = 0.8f;
    [Header("Car Preview Stage")]
    [Tooltip("Radius of the round stage floor under the preview car.")]
    [Range(1f, 10f)] public float previewFloorRadius = 4.2f;
    public Color previewFloorColor = new Color(0.06f, 0.07f, 0.10f, 1f);
    public Color previewRingColor = new Color(0.10f, 0.50f, 0.95f, 1f);

    [Header("Fallback Previews (only used without a GameConfiguration)")]
    public Sprite[] previews;

    int index;
    Camera previewCam;
    RenderTexture previewRT;
    GameObject previewCar;
    CarVisualBuilder previewBuilder;
    bool previewLayersSet;
    bool previewLogged;
    float previewOpenedAt;

    void Awake()
    {
        if (gameConfiguration != null) GameManager.Config = gameConfiguration;
    }

    /// <summary>
    /// Scenes baked by an older build store 0 for fields that did not exist when they were saved.
    /// Replace such invalid values with the designed defaults so the preview works everywhere.
    /// </summary>
    void SanitizeSettings()
    {
        if (previewResolution.x < 64f || previewResolution.y < 64f) previewResolution = new Vector2(720f, 405f);
        if (previewPosition.sqrMagnitude < 0.01f) previewPosition = new Vector3(3.8f, 1.7f, 6.0f);
        if (previewLookAt.sqrMagnitude < 0.01f) previewLookAt = new Vector3(0f, 0.55f, 0f);
        if (previewFieldOfView < 5f) previewFieldOfView = 30f;
        if (previewFloorRadius < 0.5f) previewFloorRadius = 4.2f;
        if (previewFloorColor.a <= 0f) previewFloorColor = new Color(0.06f, 0.07f, 0.10f, 1f);
        if (previewRingColor.a <= 0f) previewRingColor = new Color(0.10f, 0.50f, 0.95f, 1f);
        if (previewFillIntensity <= 0.01f) previewFillIntensity = 0.7f;
        if (previewRimIntensity <= 0.01f) previewRimIntensity = 0.8f;
    }

    void Start()
    {
        SanitizeSettings();
        index = Mathf.Clamp(GameManager.SelectedTrack, 0, GameManager.TrackCount - 1);
        Refresh();
        if (setupPanel == null)
        {
            // Scenes baked by an older build may not contain the setup panel yet - build it now.
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = Object.FindObjectOfType<Canvas>();
            if (canvas != null) RuntimeUI.BuildRaceSetupPanel(this, canvas.transform);
            Debug.Log("TrackSelection: setup panel created at runtime.");
        }
        if (setupPanel != null) setupPanel.SetActive(false);
    }

    void Update()
    {
        // Debug helper: open the race setup directly from the track selection screen.
        if (Input.GetKeyDown(KeyCode.F9) && (setupPanel == null || !setupPanel.activeSelf)) SelectTrack();

        bool setupOpen = setupPanel != null && setupPanel.activeSelf;
        if (setupOpen)
        {
            if (Input.GetKeyDown(KeyCode.N)) ToggleTimeOfDay();
        }

        UpdatePreview();
    }

    // ------------------------------------------------------------------ race setup

    public void SelectTrack()
    {
        AudioManager.Click();
        if (setupPanel == null)
        {
            Debug.Log("TrackSelection: no setup panel - starting race directly.");
            GameManager.SelectedTrack = index;
            GameManager.StartSelectedTrack();
            return;
        }
        Debug.Log("TrackSelection: opening race setup for '" + GameManager.TrackName(index) + "'.");
        setupPanel.SetActive(true);
        previewLogged = false;
        previewOpenedAt = Time.time;
        BuildPreview();
        RefreshSetup();
    }

    public void CloseSetup()
    {
        AudioManager.Click();
        if (setupPanel != null) setupPanel.SetActive(false);
    }

    public void StartRaceFromSetup()
    {
        AudioManager.Click();
        Debug.Log("TrackSelection: starting race from setup.");
        GameManager.SelectedTrack = index;
        GameManager.StartSelectedTrack();
    }

    void RefreshSetup()
    {
        CarProfile p = CarCatalog.Selected;
        if (setupCarName != null) setupCarName.text = p.model;
        if (setupCarCategory != null) setupCarCategory.text = p.category.ToUpperInvariant();
        if (setupCarSpec != null) setupCarSpec.text = p.specLine;

        if (statFills != null && statFills.Length >= 4)
        {
            SetStat(0, p.topSpeed);
            SetStat(1, p.acceleration);
            SetStat(2, p.handling);
            SetStat(3, p.braking);
        }

        RefreshTimeOfDay();
    }

    void SetStat(int i, float value)
    {
        if (statFills[i] == null) return;
        RectTransform rt = statFills[i].rectTransform;
        Vector2 max = rt.anchorMax;
        max.x = Mathf.Clamp01(value / 100f);
        rt.anchorMax = max;
    }

    public void ToggleTimeOfDay()
    {
        bool night = PlayerPrefs.GetInt(EnvironmentEnhancer.NightKey, 0) == 1;
        PlayerPrefs.SetInt(EnvironmentEnhancer.NightKey, night ? 0 : 1);
        PlayerPrefs.Save();
        AudioManager.Click();
        RefreshTimeOfDay();
        // Re-run the preview readback so the car can be verified after switching day / night.
        previewLogged = false;
        previewOpenedAt = Time.time;
    }

    void RefreshTimeOfDay()
    {
        bool night = PlayerPrefs.GetInt(EnvironmentEnhancer.NightKey, 0) == 1;
        if (setupTimeLabel != null) setupTimeLabel.text = night ? "TIME: NIGHT" : "TIME: DAY";
    }

    // ------------------------------------------------------------------ 3D car preview

    void BuildPreview()
    {
        if (previewRT != null) return;
        if (carPreview == null)
        {
            Debug.LogWarning("TrackSelection: no car preview RawImage assigned - preview skipped.");
            return;
        }

        Vector3 origin = new Vector3(1000f, 1000f, 1000f);

        previewRT = new RenderTexture(Mathf.Clamp((int)previewResolution.x, 128, 1024), Mathf.Clamp((int)previewResolution.y, 64, 1024), 16);
        previewRT.name = "CarPreviewRT";
        carPreview.texture = previewRT;
        carPreview.enabled = true;

        GameObject camGo = new GameObject("CarPreviewCamera");
        camGo.transform.SetParent(transform, false);
        camGo.transform.position = origin + previewPosition;
        camGo.transform.LookAt(origin + previewLookAt);
        previewCam = camGo.AddComponent<Camera>();
        previewCam.cullingMask = 1 << 31;
        previewCam.clearFlags = CameraClearFlags.SolidColor;
        previewCam.backgroundColor = new Color(0.015f, 0.02f, 0.045f, 1f);
        previewCam.fieldOfView = previewFieldOfView;
        previewCam.nearClipPlane = 0.3f;
        previewCam.farClipPlane = 100f;
        previewCam.targetTexture = previewRT;

        VisualUpgradeConfiguration cfg = VisualUpgradeSettings.Get();

        GameObject keyGo = new GameObject("CarPreviewKeyLight");
        keyGo.transform.SetParent(transform, false);
        keyGo.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
        Light key = keyGo.AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = cfg.previewLightIntensity;
        key.color = cfg.previewLightColor;
        key.cullingMask = 1 << 31;
        key.shadows = LightShadows.None;

        GameObject fillGo = new GameObject("CarPreviewFillLight");
        fillGo.transform.SetParent(transform, false);
        fillGo.transform.rotation = Quaternion.Euler(18f, -35f, 0f);
        Light fillLight = fillGo.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.intensity = previewFillIntensity;
        fillLight.color = new Color(0.5f, 0.62f, 0.85f);
        fillLight.cullingMask = 1 << 31;
        fillLight.shadows = LightShadows.None;

        GameObject rimGo = new GameObject("CarPreviewRimLight");
        rimGo.transform.SetParent(transform, false);
        rimGo.transform.rotation = Quaternion.Euler(12f, 175f, 0f);
        Light rimLight = rimGo.AddComponent<Light>();
        rimLight.type = LightType.Directional;
        rimLight.intensity = previewRimIntensity;
        rimLight.color = new Color(0.75f, 0.85f, 1f);
        rimLight.cullingMask = 1 << 31;
        rimLight.shadows = LightShadows.None;

        // Round stage floor + accent ring (does not rotate with the car).
        // Use the shader of an existing scene material first: it is guaranteed to be
        // included in the build (Shader.Find can return null in a player build).
        Shader standard = null;
        Renderer anyRenderer = FindObjectOfType<Renderer>();
        if (anyRenderer != null && anyRenderer.sharedMaterial != null) standard = anyRenderer.sharedMaterial.shader;
        if (standard == null) standard = Shader.Find("Standard");
        if (standard == null)
        {
            Debug.LogWarning("TrackSelection: no shader found for the car preview.");
            return;
        }

        GameObject stage = new GameObject("CarPreviewStage");
        stage.transform.SetParent(transform, false);
        stage.transform.position = origin;
        stage.layer = 31;
        MeshBuilder floorBuilder = new MeshBuilder();
        floorBuilder.AddDisc(Vector3.zero, Vector3.up, previewFloorRadius, 28);
        AddStagePart(stage.transform, "Floor", floorBuilder.ToMesh("PreviewFloor"), previewFloorColor, 0.25f, 0.35f, standard);
        MeshBuilder ringBuilder = new MeshBuilder();
        ringBuilder.AddRing(new Vector3(0f, 0.012f, 0f), Vector3.up, previewFloorRadius, previewFloorRadius - 0.12f, 28);
        AddStagePart(stage.transform, "Ring", ringBuilder.ToMesh("PreviewRing"), previewRingColor, 0.2f, 0.9f, standard);

        previewCar = new GameObject("CarPreviewModel");
        previewCar.transform.SetParent(transform, false);
        previewCar.transform.position = origin;
        previewCar.layer = 31;

        GameObject dummy = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Collider collider = dummy.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        dummy.name = "Visual";
        dummy.transform.SetParent(previewCar.transform, false);
        dummy.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
        MeshRenderer dummyRenderer = dummy.GetComponent<MeshRenderer>();
        dummyRenderer.sharedMaterial = new Material(standard);

        previewBuilder = previewCar.AddComponent<CarVisualBuilder>();
        Debug.Log("TrackSelection: car preview rig created (" + previewRT.width + "x" + previewRT.height + ").");
    }

    void AddStagePart(Transform parent, string name, Mesh mesh, Color color, float metallic, float smoothness, Shader shader)
    {
        GameObject go = new GameObject(name);
        go.layer = 31;
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    void UpdatePreview()
    {
        if (previewCar == null) return;

        if (previewBuilder != null && previewBuilder.IsBuilt)
        {
            if (!previewLayersSet)
            {
                Transform[] all = previewCar.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++) all[i].gameObject.layer = 31;
                previewLayersSet = true;
            }
        }

        float speed = VisualUpgradeSettings.Get().previewRotationSpeed;
        previewCar.transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.World);

        // One-time diagnostic: read the preview texture back and report its content.
        if (!previewLogged && previewLayersSet && Time.time - previewOpenedAt > 1.5f)
        {
            previewLogged = true;
            LogPreviewStats();
        }
    }

    void LogPreviewStats()
    {
        if (previewRT == null) return;
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = previewRT;
        Texture2D tex = new Texture2D(previewRT.width, previewRT.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0f, 0f, previewRT.width, previewRT.height), 0, 0);
        tex.Apply();
        Color32[] px = tex.GetPixels32();
        long lum = 0;
        int bright = 0;
        for (int i = 0; i < px.Length; i++)
        {
            int l = (px[i].r * 30 + px[i].g * 59 + px[i].b * 11) / 100;
            lum += l;
            if (l > 60) bright++;
        }
        Debug.Log("CarPreview: avg luminance " + (lum / px.Length) + ", bright pixels " + bright + " / " + px.Length);
        Destroy(tex);
        RenderTexture.active = previous;
    }

    // ------------------------------------------------------------------ track

    public void Next() { AudioManager.Click(); index = (index + 1) % GameManager.TrackCount; Refresh(); }
    public void Previous() { AudioManager.Click(); index = (index + GameManager.TrackCount - 1) % GameManager.TrackCount; Refresh(); }
    public void BackToMainMenu() { AudioManager.Click(); GameManager.LoadScene(GameManager.MainMenuScene); }

    void Refresh()
    {
        if (nameText != null) nameText.text = GameManager.TrackName(index);
        if (difficultyText != null)
        {
            difficultyText.text = "Difficulty: " + GameManager.TrackDifficultyLabel(index);
            difficultyText.color = GameManager.TrackDifficultyColor(index);
        }
        if (previewImage != null)
        {
            TrackConfiguration t = GameManager.GetTrack(index);
            Sprite s = null;
            if (t != null) s = t.GetPreviewSprite();
            else if (previews != null && index < previews.Length) s = previews[index];
            previewImage.sprite = s;
        }
    }
}
