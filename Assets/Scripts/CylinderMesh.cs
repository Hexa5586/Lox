using System.Collections.Generic;
using UnityEngine;

public static class CylinderMesh
{
    // Matches the built-in cylinder's dimensions while using enough radial
    // segments to read as a smooth cylinder.
    public const int Segments = 96;

    private const float FallbackRadius = 0.5f;
    private const float FallbackHalfHeight = 1f;

    private static Mesh unit;

    public static Mesh Unit
    {
        get
        {
            if (unit == null)
            {
                unit = CreateUnit();
            }

            return unit;
        }
    }

    private static Mesh CreateUnit()
    {
        Mesh builtin = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        float radius = FallbackRadius;
        float halfHeight = FallbackHalfHeight;

        if (builtin != null)
        {
            Bounds bounds = builtin.bounds;
            radius = Mathf.Max(0.001f, bounds.extents.x);
            halfHeight = Mathf.Max(0.001f, bounds.extents.y);
        }

        var vertices = new List<Vector3>((Segments + 1) * 4 + 2);
        var normals = new List<Vector3>((Segments + 1) * 4 + 2);
        var triangles = new List<int>(Segments * 12);

        int lowerBase = vertices.Count;

        for (int i = 0; i <= Segments; i++)
        {
            AddRingPoint(vertices, normals, i, -halfHeight, 0f, radius);
        }

        int upperBase = vertices.Count;

        for (int i = 0; i <= Segments; i++)
        {
            AddRingPoint(vertices, normals, i, halfHeight, 0f, radius);
        }

        for (int i = 0; i < Segments; i++)
        {
            int lower0 = lowerBase + i;
            int lower1 = lowerBase + i + 1;
            int upper0 = upperBase + i;
            int upper1 = upperBase + i + 1;

            triangles.Add(lower0);
            triangles.Add(upper0);
            triangles.Add(upper1);

            triangles.Add(lower0);
            triangles.Add(upper1);
            triangles.Add(lower1);
        }

        int topCenter = vertices.Count;
        vertices.Add(new Vector3(0f, halfHeight, 0f));
        normals.Add(Vector3.up);

        int topRing = vertices.Count;

        for (int i = 0; i < Segments; i++)
        {
            AddRingPoint(vertices, normals, i, halfHeight, 1f, radius);
        }

        for (int i = 0; i < Segments; i++)
        {
            int current = topRing + i;
            int next = topRing + (i + 1) % Segments;
            triangles.Add(topCenter);
            triangles.Add(next);
            triangles.Add(current);
        }

        int bottomCenter = vertices.Count;
        vertices.Add(new Vector3(0f, -halfHeight, 0f));
        normals.Add(Vector3.down);

        int bottomRing = vertices.Count;

        for (int i = 0; i < Segments; i++)
        {
            AddRingPoint(vertices, normals, i, -halfHeight, -1f, radius);
        }

        for (int i = 0; i < Segments; i++)
        {
            int current = bottomRing + i;
            int next = bottomRing + (i + 1) % Segments;
            triangles.Add(bottomCenter);
            triangles.Add(current);
            triangles.Add(next);
        }

        var mesh = new Mesh { name = "LockCylinder" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddRingPoint(
        List<Vector3> vertices,
        List<Vector3> normals,
        int index,
        float y,
        float verticalNormal,
        float radius)
    {
        float angle = Mathf.PI * 2f * index / Segments;
        float x = Mathf.Cos(angle) * radius;
        float z = Mathf.Sin(angle) * radius;

        vertices.Add(new Vector3(x, y, z));

        if (verticalNormal == 0f)
        {
            normals.Add(new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
        }
        else
        {
            normals.Add(new Vector3(0f, verticalNormal, 0f));
        }
    }
}
