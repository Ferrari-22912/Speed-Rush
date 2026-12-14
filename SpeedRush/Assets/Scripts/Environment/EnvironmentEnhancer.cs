using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Applies a per-track environment makeover when a gameplay scene starts:
/// gradient sky, tuned sun / ambient / fog, detailed buildings and vegetation,
/// street lights and trees along the road, and a day / night mode (N).
/// Added automatically by RaceManager, so it works in every track scene.
/// </summary>
public class EnvironmentEnhancer : MonoBehaviour
{
    public const string NightKey = "speedrush.night";

    EnvironmentTheme dayTheme;
    EnvironmentTheme nightTheme;
    SkyDome skyDome;
    Camera cam;
    Light sun;
    readonly List<EmissiveMaterial> emissive = new List<EmissiveMaterial>();
    readonly List<Light> streetLights = new List<Light>();
    readonly List<Light> buildingLights = new List<Light>();
    readonly List<Renderer> roadRenderers = new List<Renderer>();
    readonly List<Color> roadBaseColors = new List<Color>();
    VisualUpgradeConfiguration cfg;
    float dayShadowDistance = 150f;
    bool night;
    float blend;

    /// <summary>True when the saved day / night choice is night. Shared by the menus, the cars and the environment.</summary>
    public static bool IsNight()
    {
        return PlayerPrefs.GetInt(NightKey, 0) == 1;
    }

    void Start()
    {
        cfg = VisualUpgradeSettings.Get();
        night = IsNight();
        blend = night ? 1f : 0f;
        dayTheme = EnvironmentTheme.ForScene(gameObject.scene.name);
        nightTheme = dayTheme.Night();
        EnvironmentTheme theme = EnvironmentTheme.Lerp(dayTheme, nightTheme, blend);

        Shader shader = FindShader();
        CaptureLighting();
        if (shader == null)
        {
            ApplyBlend(blend);
            Debug.LogWarning("EnvironmentEnhancer: no renderer shader found - skipping detailed environment.");
            return;
        }

        skyDome = SkyDome.Create(theme, shader, cam != null ? cam.transform : null);
        RoadEnhancer.Enhance(RaceManager.Instance != null ? RaceManager.Instance.waypointPath : null);
        CollectRoadMaterials();
        BuildingEnhancer.Enhance(theme, shader, emissive);
        VegetationEnhancer.Enhance(theme, shader);
        AddStreetProps(theme, shader);
        AddBuildingLights();
        // Make sure the extra night lights get per-pixel shading instead of being dropped.
        QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 8);

        ApplyBlend(blend);
        Debug.Log("EnvironmentEnhancer: " + theme.kind + " environment applied (" + (night ? "night" : "day") + ").");
    }

    void Update()
    {
        // Day / night is chosen on the race setup screen; here it only blends smoothly.
        float target = night ? 1f : 0f;
        if (Mathf.Abs(blend - target) > 0.001f)
        {
            blend = Mathf.MoveTowards(blend, target, Time.unscaledDeltaTime / 1.5f);
            ApplyBlend(blend);
        }
    }

    /// <summary>Collects the road surface materials so they can be brightened at night.</summary>
    void CollectRoadMaterials()
    {
        Transform[] all = FindObjectsOfType<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (!t.name.StartsWith("Road_")) continue;
            for (int c = 0; c < t.childCount; c++)
            {
                Transform child = t.GetChild(c);
                if (child.name != "Surface") continue;
                Renderer r = child.GetComponent<Renderer>();
                if (r == null || r.sharedMaterial == null) continue;
                roadRenderers.Add(r);
                roadBaseColors.Add(r.sharedMaterial.color);
            }
        }
    }

    void ApplyBlend(float t)
    {
        EnvironmentTheme mixed = EnvironmentTheme.Lerp(dayTheme, nightTheme, t);
        RenderSettings.ambientLight = mixed.ambient;
        RenderSettings.fogColor = mixed.fog;
        RenderSettings.fogDensity = mixed.fogDensity;
        if (sun != null)
        {
            sun.color = mixed.sunColor;
            sun.intensity = mixed.sunIntensity;
        }
        if (cam != null) cam.backgroundColor = mixed.skyHorizon;
        if (skyDome != null) skyDome.SetTheme(mixed);
        for (int i = 0; i < emissive.Count; i++) emissive[i].Apply(t);

        // Real-time street lamps only glow at night, and their count is capped for performance.
        if (cfg != null)
        {
            float lampIntensity = cfg.streetLightIntensity * t;
            for (int i = 0; i < streetLights.Count; i++)
            {
                if (streetLights[i] == null) continue;
                streetLights[i].intensity = lampIntensity;
                streetLights[i].enabled = lampIntensity > 0.02f;
            }
            float buildingIntensity = cfg.buildingLightIntensity * t;
            for (int i = 0; i < buildingLights.Count; i++)
            {
                if (buildingLights[i] == null) continue;
                buildingLights[i].intensity = buildingIntensity;
                buildingLights[i].enabled = buildingIntensity > 0.02f;
            }
            QualitySettings.shadowDistance = Mathf.Lerp(dayShadowDistance, cfg.nightShadowDistance, t);

            // Brighten the road surface itself at night so the track reads clearly.
            float bright = Mathf.Lerp(1f, cfg.nightRoadBrightness, t);
            for (int i = 0; i < roadRenderers.Count; i++)
            {
                if (roadRenderers[i] == null || roadRenderers[i].sharedMaterial == null) continue;
                Color b = roadBaseColors[i];
                roadRenderers[i].sharedMaterial.color = new Color(
                    Mathf.Clamp01(b.r * bright + (bright - 1f) * 0.05f),
                    Mathf.Clamp01(b.g * bright + (bright - 1f) * 0.05f),
                    Mathf.Clamp01(b.b * bright + (bright - 1f) * 0.05f),
                    b.a);
            }
        }
    }

    static Shader FindShader()
    {
        Renderer r = Object.FindObjectOfType<Renderer>();
        return (r != null && r.sharedMaterial != null) ? r.sharedMaterial.shader : null;
    }

    void CaptureLighting()
    {
        cam = Camera.main;
        sun = RenderSettings.sun;
        dayShadowDistance = QualitySettings.shadowDistance;
        if (sun == null)
        {
            Light[] lights = Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) { sun = lights[i]; break; }
            }
        }

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;

        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1600f);
        }
    }

    void AddStreetProps(EnvironmentTheme theme, Shader shader)
    {
        RaceManager race = RaceManager.Instance;
        WaypointPath path = race != null ? race.waypointPath : null;
        if (path == null || path.Count < 8) return;
        if (cfg == null) cfg = VisualUpgradeSettings.Get();

        Material poleMat = MakeMaterial(shader, "StreetPole", new Color(0.16f, 0.17f, 0.18f), 0.7f, 0.5f, false);
        Material lampMat = MakeMaterial(shader, "StreetLamp", cfg.streetLightColor, 0.1f, 0.8f, true);
        Material leafMat = MakeMaterial(shader, "CityLeaves", theme.foliage[0], 0f, 0.2f, false);
        Material trunkMat = MakeMaterial(shader, "CityTrunk", new Color(0.25f, 0.18f, 0.12f), 0f, 0.2f, false);
        emissive.Add(new EmissiveMaterial(lampMat, cfg.streetLightColor, 0.30f, 2.2f));

        MeshBuilder poles = new MeshBuilder();
        MeshBuilder lamps = new MeshBuilder();
        MeshBuilder leaves = new MeshBuilder();
        MeshBuilder trunks = new MeshBuilder();

        // Every prop stays well outside the drivable road: configured clearance plus a road margin.
        float sideOffset = Mathf.Max(6f, cfg.roadClearance) + 8f;
        int lightStep = Mathf.Max(1, cfg.streetLightSpacing);
        int treeStep = Mathf.Max(1, cfg.treeSpacing);
        int slot = 0;
        int step = 2;

        for (int i = 0; i < path.Count; i += step)
        {
            Vector3 p = path.GetPoint(i, 0f);
            Vector3 next = path.GetPoint(i + step, 0f);
            Vector3 dir = next - p;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) continue;
            dir.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

            int sides = cfg.streetLightsBothSides ? 2 : 1;
            for (int side = 0; side < sides; side++)
            {
                int s = (side == 0) ? -1 : 1;
                if (!cfg.streetLightsBothSides) s = (slot % 2 == 0) ? -1 : 1;

                Vector3 probe = p + right * s * sideOffset;
                RaycastHit hit;
                if (!Physics.Raycast(probe + Vector3.up * 60f, Vector3.down, out hit, 150f)) continue;
                if (Mathf.Abs(hit.point.y - p.y) > 6f) continue;

                bool makeLamp = (slot % lightStep == 0);
                bool makeTree = cfg.vegetationEnabled && !makeLamp && (slot % treeStep == 1);

                if (makeLamp)
                {
                    Vector3 lampHead = AddStreetLight(poles, lamps, hit.point, -right * s, cfg.streetLightHeight);
                    if (cfg.realtimeStreetLights && streetLights.Count < cfg.maxRealtimeStreetLights)
                    {
                        streetLights.Add(CreateStreetLight(lampHead));
                    }
                }
                else if (makeTree)
                {
                    AddCityTree(trunks, leaves, hit.point, cfg.treeScale);
                }
                slot++;
            }
        }

        GameObject root = new GameObject("StreetProps");
        CreateMesh(root.transform, "Poles", poles.ToMesh("Poles"), poleMat, true);
        CreateMesh(root.transform, "Lamps", lamps.ToMesh("Lamps"), lampMat, false);
        CreateMesh(root.transform, "Leaves", leaves.ToMesh("Leaves"), leafMat, true);
        CreateMesh(root.transform, "Trunks", trunks.ToMesh("Trunks"), trunkMat, true);
        Debug.Log("EnvironmentEnhancer: street props created (" + streetLights.Count + " real lamps).");
    }

    Light CreateStreetLight(Vector3 position)
    {
        GameObject go = new GameObject("StreetLight");
        go.transform.SetParent(transform, true);
        go.transform.position = position;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = cfg.streetLightRange;
        l.color = cfg.streetLightColor;
        l.intensity = 0f;
        l.enabled = false;
        l.shadows = cfg.streetLightShadows ? LightShadows.Soft : LightShadows.None;
        l.renderMode = LightRenderMode.Auto;
        return l;
    }

    /// <summary>Warm facade lights on a few buildings near the road (pooled, capped by the config).</summary>
    void AddBuildingLights()
    {
        if (!cfg.realtimeBuildingLights || cfg.maxRealtimeBuildingLights <= 0) return;
        WaypointPath path = RaceManager.Instance != null ? RaceManager.Instance.waypointPath : null;
        if (path == null || path.waypoints == null || path.waypoints.Length == 0) return;

        Transform[] all = FindObjectsOfType<Transform>();
        List<Transform> buildings = new List<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name != "Building") continue;
            if (all[i].GetComponent<Renderer>() == null) continue;
            buildings.Add(all[i]);
        }
        if (buildings.Count == 0) return;

        int count = Mathf.Min(cfg.maxRealtimeBuildingLights, buildings.Count);
        int step = Mathf.Max(1, buildings.Count / count);
        int made = 0;
        for (int i = 0; i < buildings.Count && made < count; i += step)
        {
            Transform bt = buildings[i];
            Vector3 pos = bt.position;
            Vector3 nearest = pos;
            float best = float.MaxValue;
            for (int w = 0; w < path.waypoints.Length; w++)
            {
                Transform wp = path.waypoints[w];
                if (wp == null) continue;
                float d = (wp.position - pos).sqrMagnitude;
                if (d < best) { best = d; nearest = wp.position; }
            }
            Vector3 toward = nearest - pos;
            toward.y = 0f;
            if (toward.sqrMagnitude < 0.01f) toward = Vector3.forward;
            toward.Normalize();

            float height = Mathf.Min(6f, bt.lossyScale.y * 0.25f);
            // Put the light between the building and the road so its glow reaches the track.
            Vector3 lightPos = Vector3.Lerp(pos, nearest, 0.7f) + Vector3.up * Mathf.Max(4f, height);

            GameObject go = new GameObject("BuildingLight");
            go.transform.SetParent(transform, true);
            go.transform.position = lightPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = cfg.buildingLightRange;
            l.color = cfg.buildingLightColor;
            l.intensity = 0f;
            l.enabled = false;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
            buildingLights.Add(l);
            made++;
        }
        Debug.Log("EnvironmentEnhancer: " + made + " building lights created.");
    }

    static Vector3 AddStreetLight(MeshBuilder poles, MeshBuilder lamps, Vector3 ground, Vector3 towardRoad, float height)
    {
        towardRoad.y = 0f;
        if (towardRoad.sqrMagnitude < 0.001f) towardRoad = Vector3.forward;
        towardRoad.Normalize();

        float h = Mathf.Max(2f, height);
        poles.AddCylinder(ground + Vector3.up * h * 0.5f, Vector3.up, 0.11f, h * 0.5f, 6, false, false);
        Vector3 armStart = ground + Vector3.up * (h - 0.15f);
        Vector3 armEnd = armStart + towardRoad * 1.6f;
        poles.AddCylinder((armStart + armEnd) * 0.5f, towardRoad, 0.06f, 0.8f, 5, false, false);

        Quaternion rot = Quaternion.LookRotation(towardRoad, Vector3.up);
        lamps.AddBox(armEnd + Vector3.down * 0.13f, new Vector3(0.55f, 0.14f, 0.30f), rot);
        return armEnd + Vector3.down * 0.13f;
    }

    static void AddCityTree(MeshBuilder trunks, MeshBuilder leaves, Vector3 ground, float scale)
    {
        float k = Mathf.Max(0.3f, scale);
        float h = 2.2f * k;
        trunks.AddCylinder(ground + Vector3.up * h * 0.5f, Vector3.up, 0.15f * k, h * 0.5f, 6, false, false);
        leaves.AddSphere(ground + Vector3.up * (h + 1.0f * k), 1.15f * k, 8, 6);
        leaves.AddSphere(ground + Vector3.up * (h + 1.7f * k), 0.9f * k, 8, 6);
        leaves.AddSphere(ground + new Vector3(0.7f * k, h + 1.2f * k, 0.2f * k), 0.8f * k, 8, 6);
    }

    static Material MakeMaterial(Shader shader, string name, Color color, float metallic, float smoothness, bool emissive)
    {
        Material m = new Material(shader);
        m.name = name;
        if (m.HasProperty("_Color")) m.color = color;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (emissive && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 0.8f);
        }
        return m;
    }

    static void CreateMesh(Transform parent, string name, Mesh mesh, Material mat, bool shadows)
    {
        if (mesh == null || mat == null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        MeshFilter filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        renderer.receiveShadows = shadows;
    }
}
