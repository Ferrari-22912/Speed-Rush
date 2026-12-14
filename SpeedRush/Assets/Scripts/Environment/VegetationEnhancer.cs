using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Turns the simple primitive vegetation into more natural scenery:
/// layered pine trees on the mountain track, and extra rock clusters / cactus arms in the desert.
/// The originals are hidden (never destroyed) and replaced with merged procedural meshes.
/// </summary>
public static class VegetationEnhancer
{
    public static void Enhance(EnvironmentTheme theme, Shader shader)
    {
        Transform[] all = Object.FindObjectsOfType<Transform>();

        List<Transform> leaves = Collect(all, "TreeLeaves");
        if (leaves.Count > 0) EnhanceTrees(leaves, theme);

        if (theme.kind == ThemeKind.Desert) EnhanceDesert(all, theme, shader);
    }

    static List<Transform> Collect(Transform[] all, string name)
    {
        List<Transform> list = new List<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name != name) continue;
            if (all[i].GetComponent<Renderer>() == null) continue;
            list.Add(all[i]);
        }
        return list;
    }

    static void EnhanceTrees(List<Transform> leaves, EnvironmentTheme theme)
    {
        Material source = null;
        Renderer first = leaves[0].GetComponent<Renderer>();
        if (first != null) source = first.sharedMaterial;
        if (source == null) return;

        int variants = Mathf.Min(3, theme.foliage.Length);
        Material[] mats = new Material[variants];
        MeshBuilder[] builders = new MeshBuilder[variants];
        for (int i = 0; i < variants; i++)
        {
            mats[i] = new Material(source);
            mats[i].name = "Pine_" + i;
            if (mats[i].HasProperty("_Color")) mats[i].color = theme.foliage[i];
            builders[i] = new MeshBuilder();
        }

        for (int i = 0; i < leaves.Count; i++)
        {
            Renderer r = leaves[i].GetComponent<Renderer>();
            if (r == null) continue;
            Bounds b = r.bounds;
            r.enabled = false;

            float h = Mathf.Max(2f, b.size.y * 1.2f);
            float w = Mathf.Max(1.2f, Mathf.Max(b.size.x, b.size.z) * 0.95f);
            Vector3 basePos = new Vector3(b.center.x, b.min.y, b.center.z);
            MeshBuilder mb = builders[i % variants];

            mb.AddCone(basePos, Vector3.up, w * 0.55f, h * 0.48f, 9, true);
            mb.AddCone(basePos + Vector3.up * h * 0.26f, Vector3.up, w * 0.44f, h * 0.46f, 9, true);
            mb.AddCone(basePos + Vector3.up * h * 0.50f, Vector3.up, w * 0.33f, h * 0.50f, 9, true);
        }

        GameObject root = new GameObject("PineTrees");
        for (int i = 0; i < variants; i++)
            CreateMesh(root.transform, "Pine_" + i, builders[i].ToMesh("Pine_" + i), mats[i], true);

        Debug.Log("VegetationEnhancer: upgraded " + leaves.Count + " trees.");
    }

    static void EnhanceDesert(Transform[] all, EnvironmentTheme theme, Shader shader)
    {
        Material rockSource = null;
        Material cactusSource = null;
        List<Transform> rocks = Collect(all, "Rock");
        List<Transform> cacti = Collect(all, "Cactus");
        if (rocks.Count > 0)
        {
            Renderer r = rocks[0].GetComponent<Renderer>();
            if (r != null) rockSource = r.sharedMaterial;
        }
        if (cacti.Count > 0)
        {
            Renderer r = cacti[0].GetComponent<Renderer>();
            if (r != null) cactusSource = r.sharedMaterial;
        }

        if (rockSource != null)
        {
            MeshBuilder rocksMesh = new MeshBuilder();
            for (int i = 0; i < rocks.Count; i++)
            {
                Renderer r = rocks[i].GetComponent<Renderer>();
                if (r == null) continue;
                Bounds b = r.bounds;
                r.enabled = false;
                AddRock(rocksMesh, b.center + Vector3.down * b.extents.y * 0.7f, b.size * 1.25f, i * 17 + 3);
                if (i % 3 == 0)
                    AddRock(rocksMesh, b.center + new Vector3(b.extents.x * 1.4f, -b.extents.y * 0.8f, b.extents.z * 0.6f), b.size * 0.55f, i * 31 + 7);
            }
            Material mat = new Material(rockSource);
            mat.name = "DesertRockDetail";
            if (mat.HasProperty("_Color")) mat.color = new Color(0.56f, 0.44f, 0.33f);
            GameObject root = new GameObject("RockDetails");
            CreateMesh(root.transform, "Rocks", rocksMesh.ToMesh("Rocks"), mat, true);
        }

        if (cactusSource != null)
        {
            MeshBuilder cactusMesh = new MeshBuilder();
            for (int i = 0; i < cacti.Count; i++)
            {
                Renderer r = cacti[i].GetComponent<Renderer>();
                if (r == null) continue;
                Bounds b = r.bounds;
                float h = b.size.y;
                float rad = Mathf.Max(0.12f, b.size.x * 0.16f);
                float y = b.min.y + h * 0.55f;
                float side = (i % 2 == 0) ? 1f : -1f;
                float armLen = h * 0.28f;
                Vector3 elbow = new Vector3(b.center.x + side * rad * 2.2f, y, b.center.z);
                cactusMesh.AddCylinder(new Vector3(b.center.x + side * rad * 1.1f, y, b.center.z), Vector3.right * side, rad * 0.7f, rad * 1.1f, 7, true, true);
                cactusMesh.AddCylinder(elbow + Vector3.up * armLen * 0.5f, Vector3.up, rad * 0.7f, armLen * 0.5f, 7, true, true);
            }
            Material mat = new Material(cactusSource);
            mat.name = "CactusDetail";
            if (mat.HasProperty("_Color")) mat.color = new Color(0.24f, 0.42f, 0.18f);
            GameObject root = new GameObject("CactusDetails");
            CreateMesh(root.transform, "Arms", cactusMesh.ToMesh("CactusArms"), mat, true);
        }
    }

    static void AddRock(MeshBuilder b, Vector3 center, Vector3 size, int seed)
    {
        const int seg = 8;
        const int rings = 6;
        Vector3[] pts = new Vector3[(seg + 1) * (rings + 1)];
        for (int y = 0; y <= rings; y++)
        {
            float fy = (float)y / rings;
            float phi = fy * Mathf.PI;
            float sy = Mathf.Sin(phi);
            float cy = -Mathf.Cos(phi);
            for (int x = 0; x <= seg; x++)
            {
                float fx = (float)x / seg;
                float ang = fx * Mathf.PI * 2f;
                float n = 1f + 0.16f * Mathf.Sin(x * 1.7f + seed) * Mathf.Cos(y * 2.3f + seed * 0.6f);
                Vector3 dir = new Vector3(sy * Mathf.Cos(ang), cy, sy * Mathf.Sin(ang)) * n;
                pts[y * (seg + 1) + x] = center + Vector3.Scale(dir * 0.5f, size);
            }
        }
        for (int y = 0; y < rings; y++)
        {
            for (int x = 0; x < seg; x++)
            {
                int a = y * (seg + 1) + x;
                b.AddQuad(pts[a], pts[a + 1], pts[a + seg + 2], pts[a + seg + 1]);
            }
        }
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
        renderer.receiveShadows = true;
    }
}
