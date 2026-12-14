using UnityEngine;

public enum ThemeKind { City, Mountain, Desert }

/// <summary>
/// Per-track look and feel: sky gradient, fog, ambient light and the colours used by the
/// building / vegetation enhancers. One theme per gameplay scene (City, Mountain, Desert).
/// </summary>
public class EnvironmentTheme
{
    public ThemeKind kind;

    public Color sunColor = Color.white;
    public float sunIntensity = 1.2f;
    public Color ambient = Color.white;
    public Color fog = Color.grey;
    public float fogDensity = 0.001f;

    public Color skyTop;
    public Color skyHorizon;
    public Color skyGround;

    public Color[] buildingTints;
    public Color[] foliage;

    public static EnvironmentTheme ForScene(string sceneName)
    {
        string n = (sceneName ?? "").ToLowerInvariant();
        if (n.Contains("desert")) return Desert();
        if (n.Contains("mountain")) return Mountain();
        return City();
    }

    public static EnvironmentTheme City()
    {
        EnvironmentTheme t = new EnvironmentTheme();
        t.kind = ThemeKind.City;
        t.sunColor = new Color(1f, 0.95f, 0.86f);
        t.sunIntensity = 1.35f;
        t.ambient = new Color(0.58f, 0.64f, 0.72f);
        t.fog = new Color(0.74f, 0.80f, 0.86f);
        t.fogDensity = 0.0009f;
        t.skyTop = new Color(0.24f, 0.45f, 0.76f);
        t.skyHorizon = new Color(0.80f, 0.85f, 0.90f);
        t.skyGround = new Color(0.42f, 0.44f, 0.47f);
        t.buildingTints = new Color[]
        {
            new Color(0.82f, 0.80f, 0.76f), new Color(0.66f, 0.70f, 0.76f),
            new Color(0.76f, 0.66f, 0.58f), new Color(0.58f, 0.62f, 0.68f),
            new Color(0.86f, 0.84f, 0.80f), new Color(0.62f, 0.66f, 0.62f)
        };
        t.foliage = new Color[] { new Color(0.18f, 0.42f, 0.16f), new Color(0.24f, 0.50f, 0.20f), new Color(0.15f, 0.36f, 0.14f) };
        return t;
    }

    public static EnvironmentTheme Mountain()
    {
        EnvironmentTheme t = new EnvironmentTheme();
        t.kind = ThemeKind.Mountain;
        t.sunColor = new Color(0.98f, 0.97f, 0.92f);
        t.sunIntensity = 1.25f;
        t.ambient = new Color(0.56f, 0.64f, 0.72f);
        t.fog = new Color(0.70f, 0.80f, 0.90f);
        t.fogDensity = 0.0012f;
        t.skyTop = new Color(0.20f, 0.40f, 0.70f);
        t.skyHorizon = new Color(0.76f, 0.84f, 0.92f);
        t.skyGround = new Color(0.38f, 0.42f, 0.38f);
        t.buildingTints = new Color[] { new Color(0.72f, 0.70f, 0.66f) };
        t.foliage = new Color[] { new Color(0.13f, 0.34f, 0.16f), new Color(0.18f, 0.42f, 0.20f), new Color(0.10f, 0.28f, 0.13f) };
        return t;
    }

    public static EnvironmentTheme Desert()
    {
        EnvironmentTheme t = new EnvironmentTheme();
        t.kind = ThemeKind.Desert;
        t.sunColor = new Color(1f, 0.86f, 0.62f);
        t.sunIntensity = 1.45f;
        t.ambient = new Color(0.74f, 0.68f, 0.55f);
        t.fog = new Color(0.93f, 0.85f, 0.67f);
        t.fogDensity = 0.0014f;
        t.skyTop = new Color(0.26f, 0.48f, 0.78f);
        t.skyHorizon = new Color(0.96f, 0.88f, 0.70f);
        t.skyGround = new Color(0.62f, 0.52f, 0.36f);
        t.buildingTints = new Color[] { new Color(0.80f, 0.72f, 0.58f) };
        t.foliage = new Color[] { new Color(0.22f, 0.40f, 0.18f), new Color(0.28f, 0.46f, 0.22f) };
        return t;
    }

    public EnvironmentTheme Clone()
    {
        EnvironmentTheme t = new EnvironmentTheme();
        t.kind = kind;
        t.sunColor = sunColor;
        t.sunIntensity = sunIntensity;
        t.ambient = ambient;
        t.fog = fog;
        t.fogDensity = fogDensity;
        t.skyTop = skyTop;
        t.skyHorizon = skyHorizon;
        t.skyGround = skyGround;
        t.buildingTints = buildingTints;
        t.foliage = foliage;
        return t;
    }

    /// <summary>Returns a night version of this theme (blue moonlight, dark sky, cooler fog).</summary>
    public EnvironmentTheme Night()
    {
        EnvironmentTheme t = Clone();
        t.sunColor = new Color(0.65f, 0.75f, 1f);
        t.sunIntensity = 0.75f;
        t.ambient = new Color(0.38f, 0.42f, 0.55f);
        t.fog = kind == ThemeKind.Desert ? new Color(0.16f, 0.16f, 0.22f) : new Color(0.10f, 0.13f, 0.22f);
        t.fogDensity = fogDensity * 0.8f;
        t.skyTop = new Color(0.02f, 0.03f, 0.08f);
        t.skyHorizon = new Color(0.18f, 0.22f, 0.36f);
        t.skyGround = new Color(0.06f, 0.07f, 0.10f);
        return t;
    }

    public static EnvironmentTheme Lerp(EnvironmentTheme a, EnvironmentTheme b, float t)
    {
        EnvironmentTheme r = a.Clone();
        r.sunColor = Color.Lerp(a.sunColor, b.sunColor, t);
        r.sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t);
        r.ambient = Color.Lerp(a.ambient, b.ambient, t);
        r.fog = Color.Lerp(a.fog, b.fog, t);
        r.fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t);
        r.skyTop = Color.Lerp(a.skyTop, b.skyTop, t);
        r.skyHorizon = Color.Lerp(a.skyHorizon, b.skyHorizon, t);
        r.skyGround = Color.Lerp(a.skyGround, b.skyGround, t);
        return r;
    }
}

/// <summary>
/// A material whose emission is animated between a day and a night value
/// (building windows, neon signs, street lamps).
/// </summary>
public class EmissiveMaterial
{
    public Material material;
    public Color color;
    public float day;
    public float night;

    public EmissiveMaterial(Material material, Color color, float day, float night)
    {
        this.material = material;
        this.color = color;
        this.day = day;
        this.night = night;
    }

    public void Apply(float blend)
    {
        if (material == null || !material.HasProperty("_EmissionColor")) return;
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * Mathf.Lerp(day, night, blend));
    }
}
