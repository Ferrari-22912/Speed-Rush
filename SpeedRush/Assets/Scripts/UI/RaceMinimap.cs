using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-down minimap of the current track drawn into a small texture, with one dot per car
/// (the player is highlighted). It is part of the HUD canvas and reads the racers from RaceManager.
/// Every visual value is exposed in the Inspector.
/// </summary>
public class RaceMinimap : MonoBehaviour
{
    [Header("Map")]
    [Tooltip("Size of the generated map texture in pixels.")]
    [Range(64, 512)] public int textureSize = 160;
    [Tooltip("Distance in metres kept between the track outline and the texture border.")]
    [Range(0f, 64f)] public float padding = 10f;
    [Tooltip("Seconds between two map redraws (0 = every frame).")]
    [Range(0f, 0.5f)] public float updateInterval = 0.05f;
    [Tooltip("Thickness of the track line in pixels.")]
    [Range(1, 10)] public int trackThickness = 3;
    [Tooltip("Thickness of the dark road border in pixels.")]
    [Range(1, 12)] public int borderThickness = 5;

    [Header("Colours")]
    public Color backgroundColor = new Color(0.02f, 0.03f, 0.05f, 0.85f);
    public Color trackColor = new Color(0.62f, 0.68f, 0.78f, 1f);
    public Color trackBorderColor = new Color(0.16f, 0.20f, 0.28f, 1f);
    public Color playerColor = new Color(0.40f, 0.90f, 1f, 1f);
    public Color aiColor = new Color(1f, 0.45f, 0.35f, 1f);
    public Color startColor = new Color(1f, 0.80f, 0.25f, 1f);

    [Header("Cars")]
    [Range(1, 6)] public int playerDotRadius = 4;
    [Range(1, 6)] public int aiDotRadius = 3;
    [Tooltip("Radius of the start / finish marker drawn under the cars.")]
    [Range(1, 6)] public int startDotRadius = 2;

    [Header("Layout")]
    [Tooltip("Inset of the actual map image inside this HUD rect (0-0.5).")]
    [Range(0f, 0.5f)] public float insetX = 0.04f;
    [Tooltip("Bottom inset of the map image (0-0.5).")]
    [Range(0f, 0.5f)] public float insetBottom = 0.04f;
    [Tooltip("Top inset of the map image - larger leaves room for the label (0-0.5).")]
    [Range(0f, 0.5f)] public float insetTop = 0.16f;

    RawImage image;
    Texture2D texture;
    Color32[] pixels;
    float timer;
    Vector2 mapOrigin;
    float mapScale;

    void Start()
    {
        CreateImage();
        CreateTexture();
    }

    void CreateImage()
    {
        image = GetComponentInChildren<RawImage>();
        if (image == null)
        {
            GameObject go = new GameObject("MinimapImage", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(insetX, insetBottom);
            rt.anchorMax = new Vector2(1f - insetX, 1f - insetTop);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            image = go.GetComponent<RawImage>();
        }
        image.raycastTarget = false;
    }

    void CreateTexture()
    {
        int size = Mathf.Clamp(textureSize, 64, 512);
        textureSize = size;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "MinimapTexture";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        image.texture = texture;
        pixels = new Color32[size * size];
        Color32 bg = backgroundColor;
        for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;
        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    void Update()
    {
        if (texture == null) return;
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = Mathf.Max(0.01f, updateInterval);
        Redraw();
    }

    void Redraw()
    {
        try
        {
            RedrawCore();
        }
        catch (System.Exception ex)
        {
            if (!_warned)
            {
                _warned = true;
                Debug.LogError("RaceMinimap: " + ex);
            }
        }
    }

    bool _warned;
    bool _loggedLive;

    void RedrawCore()
    {
        RaceManager rm = RaceManager.Instance;
        if (rm == null || rm.waypointPath == null || rm.waypointPath.waypoints == null || rm.waypointPath.waypoints.Length < 2)
        {
            if (!_warned)
            {
                _warned = true;
                Debug.Log("RaceMinimap: waiting for the track waypoints.");
            }
            return;
        }

        Transform[] wps = rm.waypointPath.waypoints;
        ComputeMapping(wps);

        Color32 bg = backgroundColor;
        for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

        // track outline (dark border then the light line)
        for (int pass = 0; pass < 2; pass++)
        {
            Color col = pass == 0 ? trackBorderColor : trackColor;
            int thickness = pass == 0 ? borderThickness : trackThickness;
            Color32 cc = col;
            for (int i = 0; i < wps.Length; i++)
            {
                if (wps[i] == null) continue;
                int j = (i + 1) % wps.Length;
                if (wps[j] == null) continue;
                Vector2 a = MapPoint(wps[i].position);
                Vector2 b = MapPoint(wps[j].position);
                Line(a, b, thickness, cc);
            }
        }

        // start / finish marker (drawn first, the cars cover it when they are there)
        Disc(MapPoint(wps[0].position), startDotRadius, startColor);

        // every car actually in the race
        int carCount = 0;
        if (rm.racers != null)
        {
            for (int i = 0; i < rm.racers.Length; i++)
            {
                RacerProgress racer = rm.racers[i];
                if (racer == null) continue;
                Vector2 p = MapPoint(racer.transform.position);
                if (racer.isPlayer) Disc(p, playerDotRadius, playerColor);
                else Disc(p, aiDotRadius, aiColor);
                carCount++;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);

        if (!_loggedLive)
        {
            _loggedLive = true;
            Debug.Log("RaceMinimap: live (" + carCount + " cars, " + wps.Length + " track points).");
        }
    }

    void ComputeMapping(Transform[] wps)
    {
        float minX = float.MaxValue, minZ = float.MaxValue;
        float maxX = float.MinValue, maxZ = float.MinValue;
        for (int i = 0; i < wps.Length; i++)
        {
            if (wps[i] == null) continue;
            Vector3 p = wps[i].position;
            if (p.x < minX) minX = p.x;
            if (p.z < minZ) minZ = p.z;
            if (p.x > maxX) maxX = p.x;
            if (p.z > maxZ) maxZ = p.z;
        }
        float spanX = Mathf.Max(1f, maxX - minX);
        float spanZ = Mathf.Max(1f, maxZ - minZ);
        float usable = textureSize - padding * 2f;
        mapScale = Mathf.Min(usable / spanX, usable / spanZ);
        mapOrigin = new Vector2(
            padding + (usable - spanX * mapScale) * 0.5f - minX * mapScale,
            padding + (usable - spanZ * mapScale) * 0.5f - minZ * mapScale);
    }

    Vector2 MapPoint(Vector3 world)
    {
        return new Vector2(world.x * mapScale + mapOrigin.x, world.z * mapScale + mapOrigin.y);
    }

    void Disc(Vector2 center, int radius, Color32 color)
    {
        int cx = Mathf.RoundToInt(center.x);
        int cy = Mathf.RoundToInt(center.y);
        int r2 = radius * radius;
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (dx * dx + dy * dy > r2) continue;
                int x = cx + dx;
                int y = cy + dy;
                if (x < 0 || y < 0 || x >= textureSize || y >= textureSize) continue;
                pixels[y * textureSize + x] = color;
            }
        }
    }

    void Line(Vector2 a, Vector2 b, int thickness, Color32 color)
    {
        float dist = Vector2.Distance(a, b);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dist * 2f));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
            Disc(p, Mathf.Max(1, thickness / 2), color);
        }
    }
}
