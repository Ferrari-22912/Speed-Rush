using UnityEngine;

/// <summary>
/// Central Inspector configuration for the visual upgrade: night lighting, car lights,
/// street lights, city vegetation, performance budgets and the car-selection presentation.
///
/// The asset lives in Assets/Resources/VisualUpgradeConfiguration.asset so the running game can
/// load it. Every system reads this file, so you can tune the whole visual upgrade from one
/// Inspector asset without touching code. If the asset is missing every value falls back to
/// the defaults below.
/// </summary>
[CreateAssetMenu(fileName = "VisualUpgradeConfiguration", menuName = "SpeedRush/Visual Upgrade Configuration")]
public class VisualUpgradeConfiguration : ScriptableObject
{
    [Header("Night Mode  -  Vehicle Visibility")]
    [Tooltip("Extra emission added to the car paint at night so the original colour stays recognisable (red stays red).")]
    [Range(0f, 2f)] public float carNightEmission = 0.45f;
    [Tooltip("Extra diffuse light applied only to car materials at night - brightens cars without brightening the world.")]
    [Range(0f, 1f)] public float carNightFill = 0.22f;
    [Tooltip("How quickly cars blend between the day and the night look.")]
    [Range(0.1f, 10f)] public float nightBlendSpeed = 2f;

    [Header("Headlights")]
    [Tooltip("Adds real headlights to the player and to every AI car.")]
    public bool headlightsEnabled = true;
    [Range(0f, 20f)] public float headlightIntensity = 4.5f;
    [Tooltip("Distance the headlights reach, in metres.")]
    [Range(5f, 150f)] public float headlightRange = 45f;
    [Tooltip("Cone angle of each headlight.")]
    [Range(10f, 120f)] public float headlightAngle = 55f;
    public Color headlightColor = new Color(1f, 0.96f, 0.88f);
    [Tooltip("Real-time shadows for headlights are expensive on a laptop - off by default.")]
    public bool headlightShadows = false;
    [Tooltip("Height of the headlight lamps above the ground.")]
    public float headlightHeight = 0.62f;

    [Header("Rear Lights and Brake Lights")]
    [Range(0f, 5f)] public float rearLightIntensity = 1.2f;
    [Range(0f, 8f)] public float brakeLightIntensity = 3.5f;
    [Range(0.1f, 20f)] public float rearLightFadeSpeed = 8f;
    public Color rearLightColor = new Color(1f, 0.08f, 0.06f);
    [Tooltip("Adds a small red point light at the back of the player car that switches on when braking.")]
    public bool brakeLightPointLight = true;
    [Range(1f, 20f)] public float brakeLightPointRange = 8f;
    [Range(0f, 8f)] public float brakeLightPointIntensity = 2.5f;

    [Header("Street Lights  -  City")]
    [Tooltip("Spacing along the waypoint path (higher = fewer lamps).")]
    [Range(1, 12)] public int streetLightSpacing = 2;
    [Range(2f, 20f)] public float streetLightHeight = 6.5f;
    [Range(0f, 12f)] public float streetLightIntensity = 3.5f;
    [Range(4f, 60f)] public float streetLightRange = 30f;
    public Color streetLightColor = new Color(1f, 0.86f, 0.6f);
    public bool streetLightShadows = false;
    [Tooltip("Place lamps on both sides of the road instead of alternating with trees.")]
    public bool streetLightsBothSides = true;

    [Header("City Vegetation")]
    [Tooltip("Spacing along the waypoint path for the next tree (higher = fewer trees).")]
    [Range(1, 12)] public int treeSpacing = 4;
    [Tooltip("Minimum distance from the centre of the road to any tree or lamp.")]
    [Range(2f, 30f)] public float roadClearance = 8f;
    [Range(0.3f, 2f)] public float treeScale = 1f;
    public bool vegetationEnabled = true;

    [Header("Building Lights")]
    [Tooltip("Adds warm point lights at the facades of buildings near the road at night.")]
    public bool realtimeBuildingLights = true;
    [Tooltip("Maximum number of real-time building lights (each one costs performance).")]
    [Range(0, 20)] public int maxRealtimeBuildingLights = 14;
    [Range(0f, 8f)] public float buildingLightIntensity = 7f;
    [Range(4f, 40f)] public float buildingLightRange = 34f;
    public Color buildingLightColor = new Color(1f, 0.82f, 0.55f);

    [Header("Performance")]
    [Tooltip("Maximum number of real-time street lamps. Extra lamps keep their glowing material only.")]
    [Range(0, 40)] public int maxRealtimeStreetLights = 14;
    [Tooltip("Shadow distance used at night (day keeps the project setting).")]
    [Range(0f, 200f)] public float nightShadowDistance = 60f;
    public bool realtimeStreetLights = true;
    [Tooltip("How much the road material brightens at night (1 = unchanged).")]
    [Range(1f, 3f)] public float nightRoadBrightness = 1.9f;

    [Header("Car Selection UI")]
    [Range(0f, 90f)] public float previewRotationSpeed = 22f;
    [Range(0.1f, 3f)] public float previewTransitionDuration = 0.45f;
    [Range(0f, 2f)] public float previewLightIntensity = 1.3f;
    public Color previewLightColor = new Color(0.85f, 0.9f, 1f);
    public Color statBarColor = new Color(0.3f, 0.95f, 1f);

    [Header("Gameplay Integration")]
    [Tooltip("When enabled, the selected car's display stats slightly scale the existing CarController values. Off keeps the original driving defaults exactly as they are.")]
    public bool applyVehicleStats = false;
    [Tooltip("Maximum fraction the stats may change a driving value when the option above is enabled.")]
    [Range(0f, 0.5f)] public float maxStatInfluence = 0.15f;

    [Header("Imported Vehicle Models (optional)")]
    [Tooltip("Optional high-quality imported car model (FBX/OBJ prefab). When assigned it replaces the procedural body of the selected car. Leave empty to keep the built-in procedural models.")]
    public GameObject importedCarModelPrefab;
    [Tooltip("Tick when the imported model already contains wheels (the procedural wheels are then not built).")]
    public bool importedModelIncludesWheels = false;
    [Tooltip("Uniform scale applied to the imported model so it matches the physics collider.")]
    [Range(0.1f, 5f)] public float importedModelScale = 1f;
}

/// <summary>Loads the VisualUpgradeConfiguration asset (with safe defaults when it is missing).</summary>
public static class VisualUpgradeSettings
{
    public const string ResourcePath = "VisualUpgradeConfiguration";

    static VisualUpgradeConfiguration cached;

    public static VisualUpgradeConfiguration Get()
    {
        if (cached == null)
        {
            cached = Resources.Load<VisualUpgradeConfiguration>(ResourcePath);
            if (cached == null) cached = ScriptableObject.CreateInstance<VisualUpgradeConfiguration>();
        }
        return cached;
    }
}
