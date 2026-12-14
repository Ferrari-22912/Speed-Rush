using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Replaces the plain coloured cubes used as city buildings with windowed facades,
/// roof caps, rooftop props (AC units, antennas, tanks) and neon accents.
/// Everything is merged into a handful of meshes, so the extra detail stays cheap.
/// </summary>
public static class BuildingEnhancer
{
    const float TileWidth = 12f;    // 4 windows of 3 m
    const float TileHeight = 12.8f; // 4 floors of 3.2 m

    public static void Enhance(EnvironmentTheme theme, Shader shader, List<EmissiveMaterial> emissive)
    {
        List<Transform> buildings = new List<Transform>();
        Transform[] all = Object.FindObjectsOfType<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name != "Building") continue;
            if (all[i].GetComponent<Renderer>() == null) continue;
            buildings.Add(all[i]);
        }
        if (buildings.Count == 0) return;

        Texture2D facade, emission;
        CreateFacadeTextures(out facade, out emission);

        Color[] tints = theme.buildingTints;
        int variants = Mathf.Min(4, tints.Length);
        Material[] facadeMats = new Material[variants];
        UvMeshBuilder[] facades = new UvMeshBuilder[variants];
        for (int i = 0; i < variants; i++)
        {
            facadeMats[i] = MakeMaterial(shader, "Facade_" + i, tints[i], facade, emission, 0.15f, 0.45f);
            if (emissive != null) emissive.Add(new EmissiveMaterial(facadeMats[i], new Color(1f, 0.92f, 0.75f), 0.30f, 3.4f));
            facades[i] = new UvMeshBuilder();
        }

        Material roofMat = MakeMaterial(shader, "Roof", new Color(0.20f, 0.21f, 0.23f), null, null, 0.25f, 0.25f);
        Material propMat = MakeMaterial(shader, "RoofProps", new Color(0.38f, 0.39f, 0.41f), null, null, 0.55f, 0.35f);
        Material metalMat = MakeMaterial(shader, "RoofMetal", new Color(0.62f, 0.64f, 0.66f), null, null, 0.9f, 0.7f);
        Material neonMat = MakeMaterial(shader, "Neon", new Color(1f, 0.25f, 0.65f), null, null, 0.1f, 0.9f);
        if (neonMat.HasProperty("_EmissionColor"))
        {
            neonMat.EnableKeyword("_EMISSION");
            neonMat.SetColor("_EmissionColor", new Color(1f, 0.2f, 0.6f));
        }
        if (emissive != null) emissive.Add(new EmissiveMaterial(neonMat, new Color(1f, 0.2f, 0.6f), 0.35f, 2.4f));

        Material beaconMat = MakeMaterial(shader, "RoofBeacon", new Color(0.9f, 0.1f, 0.1f), null, null, 0.2f, 0.6f);
        if (beaconMat.HasProperty("_EmissionColor"))
        {
            beaconMat.EnableKeyword("_EMISSION");
            beaconMat.SetColor("_EmissionColor", new Color(1f, 0.1f, 0.1f));
        }
        if (emissive != null) emissive.Add(new EmissiveMaterial(beaconMat, new Color(1f, 0.12f, 0.1f), 0.15f, 1.6f));

        MeshBuilder roof = new MeshBuilder();
        MeshBuilder props = new MeshBuilder();
        MeshBuilder metal = new MeshBuilder();
        MeshBuilder neon = new MeshBuilder();
        MeshBuilder beacons = new MeshBuilder();
        System.Random rnd = new System.Random(4242);

        for (int i = 0; i < buildings.Count; i++)
        {
            Transform t = buildings[i];
            Renderer r = t.GetComponent<Renderer>();
            if (r == null) continue;
            r.enabled = false;

            Vector3 size = t.lossyScale;
            Matrix4x4 m = Matrix4x4.TRS(t.position, t.rotation, size);
            UvMeshBuilder fb = facades[i % variants];

            float ux = Mathf.Max(1f, Mathf.Round(size.z / TileWidth)); // faces looking along X
            float uz = Mathf.Max(1f, Mathf.Round(size.x / TileWidth)); // faces looking along Z
            float v = Mathf.Max(1f, Mathf.Round(size.y / TileHeight));

            // +X
            AddWall(fb, m, new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f), ux, v);
            // -X
            AddWall(fb, m, new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, -0.5f), ux, v);
            // +Z
            AddWall(fb, m, new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), uz, v);
            // -Z
            AddWall(fb, m, new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), uz, v);

            // roof
            roof.AddQuad(m.MultiplyPoint3x4(new Vector3(-0.5f, 0.5f, -0.5f)), m.MultiplyPoint3x4(new Vector3(-0.5f, 0.5f, 0.5f)),
                         m.MultiplyPoint3x4(new Vector3(0.5f, 0.5f, 0.5f)), m.MultiplyPoint3x4(new Vector3(0.5f, 0.5f, -0.5f)));

            Vector3 top = t.position + t.rotation * new Vector3(0f, size.y * 0.5f, 0f);
            Quaternion rot = t.rotation;

            // cornice / parapet band
            props.AddBox(top - t.rotation * new Vector3(0f, 0.4f, 0f), new Vector3(size.x + 0.8f, 0.8f, size.z + 0.8f), rot);

            // AC unit / roof access
            float ox = ((float)rnd.NextDouble() - 0.5f) * size.x * 0.5f;
            float oz = ((float)rnd.NextDouble() - 0.5f) * size.z * 0.5f;
            Vector3 propPos = top + t.rotation * new Vector3(ox, 0.7f, oz);
            props.AddBox(propPos, new Vector3(2.4f, 1.4f, 2.0f), rot);

            if (size.y > 22f)
            {
                Vector3 mastBase = top + t.rotation * new Vector3(-size.x * 0.25f, 0.8f, size.z * 0.25f);
                float mastH = 3f + (float)rnd.NextDouble() * 4f;
                metal.AddCylinder(mastBase + Vector3.up * mastH * 0.5f, Vector3.up, 0.10f, mastH * 0.5f, 6, false, false);
                metal.AddCylinder(mastBase + Vector3.up * (mastH + 0.2f), Vector3.up, 0.28f, 0.25f, 6, true, true);
            }

            if (size.y > 30f && rnd.NextDouble() < 0.5)
            {
                Vector3 tankPos = top + t.rotation * new Vector3(size.x * 0.22f, 1.8f, -size.z * 0.2f);
                props.AddCylinder(tankPos, Vector3.up, 1.6f, 1.8f, 10, true, true);
            }

            if (rnd.NextDouble() < 0.7)
            {
                float h = Mathf.Min(5f, size.y * 0.15f);
                Vector3 nPos = top + t.rotation * new Vector3(size.x * 0.5f + 0.15f, -h * 0.5f - 1.5f, 0f);
                neon.AddBox(nPos, new Vector3(0.18f, h, 0.5f), rot);
            }

            if (size.y > 25f)
            {
                Vector3 beaconPos = top + t.rotation * new Vector3(0f, 1.1f, 0f);
                beacons.AddCylinder(beaconPos, Vector3.up, 0.22f, 0.35f, 6, true, true);
            }
        }

        GameObject root = new GameObject("CityDetails");
        for (int i = 0; i < variants; i++)
            CreateMesh(root.transform, "Facade_" + i, facades[i].ToMesh("Facade_" + i), facadeMats[i], true);
        CreateMesh(root.transform, "Roofs", roof.ToMesh("Roofs"), roofMat, true);
        CreateMesh(root.transform, "RoofProps", props.ToMesh("RoofProps"), propMat, true);
        CreateMesh(root.transform, "RoofMetal", metal.ToMesh("RoofMetal"), metalMat, true);
        CreateMesh(root.transform, "Neon", neon.ToMesh("Neon"), neonMat, true);
        CreateMesh(root.transform, "RoofBeacons", beacons.ToMesh("RoofBeacons"), beaconMat, false);

        Debug.Log("BuildingEnhancer: detailed facades added to " + buildings.Count + " buildings.");
    }

    static void AddWall(UvMeshBuilder b, Matrix4x4 m, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u, float v)
    {
        b.AddQuad(m.MultiplyPoint3x4(p0), m.MultiplyPoint3x4(p1), m.MultiplyPoint3x4(p2), m.MultiplyPoint3x4(p3),
            new Vector2(0f, 0f), new Vector2(0f, v), new Vector2(u, v), new Vector2(u, 0f));
    }

    static void CreateFacadeTextures(out Texture2D facade, out Texture2D emission)
    {
        const int S = 256;
        const int cols = 4;
        const int rows = 4;
        int cell = S / cols;
        facade = new Texture2D(S, S, TextureFormat.RGBA32, true);
        facade.name = "FacadeWindows";
        emission = new Texture2D(S, S, TextureFormat.RGBA32, true);
        emission.name = "FacadeEmission";

        System.Random rnd = new System.Random(2024);
        bool[] lit = new bool[cols * rows];
        float[] brightness = new float[cols * rows];
        for (int i = 0; i < lit.Length; i++)
        {
            lit[i] = rnd.NextDouble() < 0.6;
            brightness[i] = 0.75f + (float)rnd.NextDouble() * 0.25f;
        }

        Color wall = new Color(0.80f, 0.80f, 0.82f);
        Color darkWindow = new Color(0.07f, 0.10f, 0.15f);
        Color litWindow = new Color(1f, 0.86f, 0.58f);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                int cx = x / cell;
                int cy = y / cell;
                int lx = x % cell;
                int ly = y % cell;
                bool window = lx >= 12 && lx <= cell - 12 && ly >= 14 && ly <= cell - 16;
                int cellIndex = cy * cols + cx;

                Color c;
                Color e = Color.black;
                if (window)
                {
                    if (lit[cellIndex])
                    {
                        c = litWindow * brightness[cellIndex];
                        e = litWindow * 0.85f;
                    }
                    else
                    {
                        float shade = 0.85f + 0.15f * Mathf.PerlinNoise(x * 0.13f, y * 0.13f);
                        c = darkWindow * shade;
                        e = new Color(0.015f, 0.02f, 0.03f);
                    }
                }
                else
                {
                    float n = 0.94f + 0.06f * Mathf.PerlinNoise(x * 0.25f, y * 0.25f);
                    c = wall * n;
                }
                facade.SetPixel(x, y, c);
                emission.SetPixel(x, y, e);
            }
        }
        facade.Apply();
        emission.Apply();
        facade.wrapMode = TextureWrapMode.Repeat;
        emission.wrapMode = TextureWrapMode.Repeat;
    }

    static Material MakeMaterial(Shader shader, string name, Color color, Texture2D main, Texture2D emission, float metallic, float smoothness)
    {
        Material m = new Material(shader);
        m.name = name;
        if (m.HasProperty("_Color")) m.color = color;
        if (main != null && m.HasProperty("_MainTex")) m.SetTexture("_MainTex", main);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (emission != null && m.HasProperty("_EmissionMap") && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", emission);
            m.SetColor("_EmissionColor", Color.white);
        }
        else if (emission != null && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 0.6f);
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

/// <summary>Mesh builder that also stores UV coordinates (used for the window facades).</summary>
public class UvMeshBuilder
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> triangles = new List<int>();

    public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
        triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
    }

    public Mesh ToMesh(string name)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
