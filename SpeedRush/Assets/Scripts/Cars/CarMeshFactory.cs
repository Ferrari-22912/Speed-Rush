using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Small procedural mesh helper used by the car visual builder. It accumulates vertices and
/// triangles (boxes, cylinders, discs, lofted hulls) and turns them into a Unity Mesh.
/// </summary>
public class MeshBuilder
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<int> triangles = new List<int>();

    public bool IsEmpty { get { return triangles.Count == 0; } }

    void AddTriangle(Vector3 a, Vector3 b, Vector3 c)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
    }

    /// <summary>Adds a quad. Winding a-b-c-d must be counter-clockwise when seen from the outside.</summary>
    public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
    }

    /// <summary>Axis-aligned box.</summary>
    public void AddBox(Vector3 center, Vector3 size)
    {
        AddBox(center, size, Quaternion.identity);
    }

    /// <summary>Box rotated around its center.</summary>
    public void AddBox(Vector3 center, Vector3 size, Quaternion rotation)
    {
        Vector3 h = size * 0.5f;
        Vector3[] c = new Vector3[8];
        int n = 0;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                    c[n++] = center + rotation * new Vector3(h.x * x, h.y * y, h.z * z);

        // +X
        AddQuad(c[Corner(1, 0, 0)], c[Corner(1, 1, 0)], c[Corner(1, 1, 1)], c[Corner(1, 0, 1)]);
        // -X
        AddQuad(c[Corner(0, 0, 0)], c[Corner(0, 0, 1)], c[Corner(0, 1, 1)], c[Corner(0, 1, 0)]);
        // +Y
        AddQuad(c[Corner(0, 1, 0)], c[Corner(0, 1, 1)], c[Corner(1, 1, 1)], c[Corner(1, 1, 0)]);
        // -Y
        AddQuad(c[Corner(0, 0, 0)], c[Corner(1, 0, 0)], c[Corner(1, 0, 1)], c[Corner(0, 0, 1)]);
        // +Z
        AddQuad(c[Corner(0, 0, 1)], c[Corner(1, 0, 1)], c[Corner(1, 1, 1)], c[Corner(0, 1, 1)]);
        // -Z
        AddQuad(c[Corner(0, 0, 0)], c[Corner(0, 1, 0)], c[Corner(1, 1, 0)], c[Corner(1, 0, 0)]);
    }

    // corner index: x bit * 4 + y bit * 2 + z bit
    static int Corner(int x, int y, int z) { return x * 4 + y * 2 + z; }

    /// <summary>Cylinder along an arbitrary axis.</summary>
    public void AddCylinder(Vector3 center, Vector3 axis, float radius, float halfLength, int segments, bool capStart, bool capEnd)
    {
        axis = axis.normalized;
        Vector3 u = Vector3.Cross(axis, Vector3.up);
        if (u.sqrMagnitude < 0.0001f) u = Vector3.Cross(axis, Vector3.right);
        u.Normalize();
        Vector3 v = Vector3.Cross(axis, u);

        Vector3 a = center - axis * halfLength;
        Vector3 b = center + axis * halfLength;

        for (int i = 0; i < segments; i++)
        {
            float t0 = (float)i / segments * Mathf.PI * 2f;
            float t1 = (float)(i + 1) / segments * Mathf.PI * 2f;
            Vector3 r0 = u * Mathf.Cos(t0) + v * Mathf.Sin(t0);
            Vector3 r1 = u * Mathf.Cos(t1) + v * Mathf.Sin(t1);
            AddQuad(a + r0 * radius, a + r1 * radius, b + r1 * radius, b + r0 * radius);
        }

        if (capStart) AddDisc(a, -axis, radius, segments);
        if (capEnd) AddDisc(b, axis, radius, segments);
    }

    /// <summary>Cone with its base at baseCenter, pointing along axis.</summary>
    public void AddCone(Vector3 baseCenter, Vector3 axis, float radius, float height, int segments, bool capBase)
    {
        axis = axis.normalized;
        Vector3 u = Vector3.Cross(axis, Vector3.up);
        if (u.sqrMagnitude < 0.0001f) u = Vector3.Cross(axis, Vector3.right);
        u.Normalize();
        Vector3 v = Vector3.Cross(axis, u);
        Vector3 apex = baseCenter + axis * height;

        for (int i = 0; i < segments; i++)
        {
            float t0 = (float)i / segments * Mathf.PI * 2f;
            float t1 = (float)(i + 1) / segments * Mathf.PI * 2f;
            Vector3 r0 = u * Mathf.Cos(t0) + v * Mathf.Sin(t0);
            Vector3 r1 = u * Mathf.Cos(t1) + v * Mathf.Sin(t1);
            AddTriangle(baseCenter + r0 * radius, baseCenter + r1 * radius, apex);
        }
        if (capBase) AddDisc(baseCenter, -axis, radius, segments);
    }

    /// <summary>Flat disc facing the given normal.</summary>
    public void AddDisc(Vector3 center, Vector3 normal, float radius, int segments)
    {
        normal = normal.normalized;
        Vector3 u = Vector3.Cross(normal, Vector3.up);
        if (u.sqrMagnitude < 0.0001f) u = Vector3.Cross(normal, Vector3.right);
        u.Normalize();
        Vector3 v = Vector3.Cross(normal, u);

        int ci = vertices.Count;
        vertices.Add(center);
        int start = vertices.Count;
        for (int i = 0; i < segments; i++)
        {
            float t = (float)i / segments * Mathf.PI * 2f;
            vertices.Add(center + (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * radius);
        }
        for (int i = 0; i < segments; i++)
        {
            int i2 = (i + 1) % segments;
            triangles.Add(ci); triangles.Add(start + i); triangles.Add(start + i2);
        }
    }

    /// <summary>Flat annulus (ring) facing the given normal - used for wheel rims.</summary>
    public void AddRing(Vector3 center, Vector3 normal, float outerRadius, float innerRadius, int segments)
    {
        normal = normal.normalized;
        Vector3 u = Vector3.Cross(normal, Vector3.up);
        if (u.sqrMagnitude < 0.0001f) u = Vector3.Cross(normal, Vector3.right);
        u.Normalize();
        Vector3 v = Vector3.Cross(normal, u);

        for (int i = 0; i < segments; i++)
        {
            float t0 = (float)i / segments * Mathf.PI * 2f;
            float t1 = (float)(i + 1) / segments * Mathf.PI * 2f;
            Vector3 r0 = u * Mathf.Cos(t0) + v * Mathf.Sin(t0);
            Vector3 r1 = u * Mathf.Cos(t1) + v * Mathf.Sin(t1);
            AddQuad(center + r0 * innerRadius, center + r0 * outerRadius,
                    center + r1 * outerRadius, center + r1 * innerRadius);
        }
    }

    /// <summary>
    /// Lofts a list of closed rings (same point count per ring, ordered counter-clockwise seen from +Z).
    /// Used for the smooth car body and cabin shells.
    /// </summary>
    public void AddLoft(IList<Vector3[]> rings, bool capStart, bool capEnd)
    {
        if (rings == null || rings.Count < 2 || rings[0] == null || rings[0].Length < 3) return;
        int n = rings[0].Length;
        int baseIndex = vertices.Count;
        for (int r = 0; r < rings.Count; r++)
        {
            Vector3[] ring = rings[r];
            for (int i = 0; i < n; i++) vertices.Add(ring[i]);
        }

        for (int r = 0; r < rings.Count - 1; r++)
        {
            for (int i = 0; i < n; i++)
            {
                int i2 = (i + 1) % n;
                int a = baseIndex + r * n + i;
                int b = baseIndex + r * n + i2;
                int c = baseIndex + (r + 1) * n + i2;
                int d = baseIndex + (r + 1) * n + i;
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
            }
        }

        if (capStart) AddCap(rings[0], false);
        if (capEnd) AddCap(rings[rings.Count - 1], true);
    }

    void AddCap(Vector3[] ring, bool front)
    {
        Vector3 center = Vector3.zero;
        for (int i = 0; i < ring.Length; i++) center += ring[i];
        center /= ring.Length;

        int ci = vertices.Count;
        vertices.Add(center);
        int start = vertices.Count;
        for (int i = 0; i < ring.Length; i++) vertices.Add(ring[i]);

        for (int i = 0; i < ring.Length; i++)
        {
            int i2 = (i + 1) % ring.Length;
            if (front) { triangles.Add(ci); triangles.Add(start + i); triangles.Add(start + i2); }
            else { triangles.Add(ci); triangles.Add(start + i2); triangles.Add(start + i); }
        }
    }

    /// <summary>UV sphere with flat shading - used for foliage blobs and rocks.</summary>
    public void AddSphere(Vector3 center, float radius, int segments, int rings)
    {
        Vector3[] pts = new Vector3[(segments + 1) * (rings + 1)];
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
                pts[y * (segments + 1) + x] = center + new Vector3(sy * Mathf.Cos(ang), cy, sy * Mathf.Sin(ang)) * radius;
            }
        }
        for (int y = 0; y < rings; y++)
        {
            for (int x = 0; x < segments; x++)
            {
                int a = y * (segments + 1) + x;
                AddQuad(pts[a], pts[a + 1], pts[a + segments + 2], pts[a + segments + 1]);
            }
        }
    }

    public Mesh ToMesh(string name)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
