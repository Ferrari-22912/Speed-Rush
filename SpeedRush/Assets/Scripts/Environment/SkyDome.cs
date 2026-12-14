using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Large inward-facing sphere with a vertical sky gradient (ground -> horizon -> zenith).
/// It follows the camera so the horizon never runs out, giving each track a natural sky
/// instead of a flat clear colour.
/// </summary>
public class SkyDome : MonoBehaviour
{
    Transform follow;
    Material material;
    Texture2D gradient;

    public static SkyDome Create(EnvironmentTheme theme, Shader shader, Transform cameraTransform)
    {
        GameObject go = new GameObject("SkyDome");
        SkyDome dome = go.AddComponent<SkyDome>();
        dome.follow = cameraTransform;

        MeshFilter filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = BuildDomeMesh(48, 20, 800f);

        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        dome.material = BuildMaterial(shader);
        renderer.sharedMaterial = dome.material;
        dome.SetTheme(theme);

        if (cameraTransform != null) go.transform.position = cameraTransform.position;
        return dome;
    }

    /// <summary>Re-generates the sky gradient (used by the animated day / night switch).</summary>
    public void SetTheme(EnvironmentTheme theme)
    {
        if (material == null) return;
        Texture2D tex = BuildGradient(theme);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", tex);
        if (material.HasProperty("_EmissionMap"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", tex);
            material.SetColor("_EmissionColor", Color.white);
            if (material.HasProperty("_Color")) material.color = Color.black;
        }
        else if (material.HasProperty("_Color"))
        {
            material.color = theme.skyHorizon;
        }
        if (gradient != null) Object.Destroy(gradient);
        gradient = tex;
    }

    void LateUpdate()
    {
        if (follow != null) transform.position = follow.position;
    }

    static Mesh BuildDomeMesh(int segments, int rings, float radius)
    {
        Vector3[] verts = new Vector3[(segments + 1) * (rings + 1)];
        Vector2[] uvs = new Vector2[verts.Length];
        int[] tris = new int[segments * rings * 6];

        int v = 0;
        for (int y = 0; y <= rings; y++)
        {
            float fy = (float)y / rings;
            float phi = fy * Mathf.PI;
            float sy = Mathf.Sin(phi);
            float cy = -Mathf.Cos(phi);
            for (int x = 0; x <= segments; x++)
            {
                float fx = (float)x / segments;
                float ang = fx * Mathf.PI * 2f;
                verts[v] = new Vector3(sy * Mathf.Cos(ang), cy, sy * Mathf.Sin(ang)) * radius;
                uvs[v] = new Vector2(fx, fy);
                v++;
            }
        }

        int t = 0;
        for (int y = 0; y < rings; y++)
        {
            for (int x = 0; x < segments; x++)
            {
                int a = y * (segments + 1) + x;
                int b = a + 1;
                int c = a + segments + 2;
                int d = a + segments + 1;
                // inward-facing winding
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = a; tris[t++] = d; tris[t++] = c;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "SkyDome";
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Material BuildMaterial(Shader shader)
    {
        Material m = new Material(shader);
        m.name = "SkyGradient";
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        return m;
    }

    static Texture2D BuildGradient(EnvironmentTheme theme)
    {
        const int h = 256;
        Texture2D tex = new Texture2D(8, h, TextureFormat.RGBA32, false);
        tex.name = "SkyGradient";
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            float f = y / (float)(h - 1);
            Color c;
            if (f < 0.45f) c = Color.Lerp(theme.skyGround, theme.skyHorizon, f / 0.45f);
            else c = Color.Lerp(theme.skyHorizon, theme.skyTop, (f - 0.45f) / 0.55f);
            for (int x = 0; x < 8; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }
}
