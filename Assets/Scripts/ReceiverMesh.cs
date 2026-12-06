using System.Collections.Generic;
using UnityEngine;

public static class ReceiverMesh
{
    private const float Radius = 0.5f;
    private const float HalfDepth = 0.5f;
    private const float InnerRadius = 0.30f;
    private const float OuterGlowRadius = 0.40f;

    public static Mesh CreateHalfCylinder(Vector2 pivot, float inwardDegrees, int segments = 16)
    {
        return Create(pivot, inwardDegrees - 90f, 180f, "ReceiverHalfCylinder", segments);
    }

    public static Mesh CreateQuarterCylinder(Vector2 pivot, float inwardDegrees, int segments = 12)
    {
        return Create(pivot, inwardDegrees - 45f, 90f, "ReceiverQuarterCylinder", segments);
    }

    public static Mesh CreateFullCylinder(int segments = 24)
    {
        segments = Mathf.Max(3, segments);

        int count = segments + 1;
        int frontCenter = count * 2;
        int backCenter = frontCenter + 1;
        int innerBase = backCenter + 1;
        int midBase = innerBase + count;

        var vertices = new List<Vector3>(count * 4 + 2);
        var body = new List<int>(segments * 24 + 18);
        var glow = new List<int>(segments * 6 + 6);

        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.PI * 2f * i / segments;
            float x = Mathf.Cos(angle) * Radius;
            float y = Mathf.Sin(angle) * Radius;
            vertices.Add(new Vector3(x, y, HalfDepth));
            vertices.Add(new Vector3(x, y, -HalfDepth));
        }

        vertices.Add(new Vector3(0f, 0f, HalfDepth));
        vertices.Add(new Vector3(0f, 0f, -HalfDepth));

        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.PI * 2f * i / segments;
            vertices.Add(new Vector3(
                Mathf.Cos(angle) * InnerRadius,
                Mathf.Sin(angle) * InnerRadius,
                HalfDepth));
        }

        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.PI * 2f * i / segments;
            vertices.Add(new Vector3(
                Mathf.Cos(angle) * OuterGlowRadius,
                Mathf.Sin(angle) * OuterGlowRadius,
                HalfDepth));
        }

        for (int i = 0; i < segments; i++)
        {
            int a = i * 2;
            int b = (i + 1) * 2;
            int ia = innerBase + i;
            int ib = innerBase + i + 1;
            int ma = midBase + i;
            int mb = midBase + i + 1;

            body.Add(frontCenter);
            body.Add(ia);
            body.Add(ib);

            glow.Add(ia);
            glow.Add(ma);
            glow.Add(mb);
            glow.Add(ia);
            glow.Add(mb);
            glow.Add(ib);

            body.Add(ma);
            body.Add(a);
            body.Add(b);
            body.Add(ma);
            body.Add(b);
            body.Add(mb);

            body.Add(backCenter);
            body.Add(b + 1);
            body.Add(a + 1);

            AddQuad(body, a, a + 1, b + 1, b);
        }

        return Build("ReceiverFullCylinder", vertices, body, glow);
    }

    private static Mesh Create(
        Vector2 pivot,
        float startDegrees,
        float sweepDegrees,
        string name,
        int segments)
    {
        segments = Mathf.Max(2, segments);

        int count = segments + 1;
        int frontPivot = count * 2;
        int backPivot = frontPivot + 1;
        int innerBase = backPivot + 1;
        int midBase = innerBase + count;

        var ring = new List<Vector2>(count);

        for (int i = 0; i <= segments; i++)
        {
            float angle = (startDegrees + sweepDegrees * i / segments) * Mathf.Deg2Rad;
            ring.Add(pivot + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius);
        }

        var vertices = new List<Vector3>(count * 4 + 2);
        var body = new List<int>(segments * 24 + 18);
        var glow = new List<int>(segments * 6 + 6);

        for (int i = 0; i < count; i++)
        {
            vertices.Add(new Vector3(ring[i].x, ring[i].y, HalfDepth));
            vertices.Add(new Vector3(ring[i].x, ring[i].y, -HalfDepth));
        }

        vertices.Add(new Vector3(pivot.x, pivot.y, HalfDepth));
        vertices.Add(new Vector3(pivot.x, pivot.y, -HalfDepth));

        for (int i = 0; i < count; i++)
        {
            float angle = (startDegrees + sweepDegrees * i / segments) * Mathf.Deg2Rad;
            var inner = pivot + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * InnerRadius;
            vertices.Add(new Vector3(inner.x, inner.y, HalfDepth));
        }

        for (int i = 0; i < count; i++)
        {
            float angle = (startDegrees + sweepDegrees * i / segments) * Mathf.Deg2Rad;
            var mid = pivot + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * OuterGlowRadius;
            vertices.Add(new Vector3(mid.x, mid.y, HalfDepth));
        }

        for (int i = 0; i < segments; i++)
        {
            int a = i * 2;
            int b = (i + 1) * 2;
            int ia = innerBase + i;
            int ib = innerBase + i + 1;
            int ma = midBase + i;
            int mb = midBase + i + 1;

            body.Add(frontPivot);
            body.Add(ia);
            body.Add(ib);

            glow.Add(ia);
            glow.Add(ma);
            glow.Add(mb);
            glow.Add(ia);
            glow.Add(mb);
            glow.Add(ib);

            body.Add(ma);
            body.Add(a);
            body.Add(b);
            body.Add(ma);
            body.Add(b);
            body.Add(mb);

            body.Add(backPivot);
            body.Add(b + 1);
            body.Add(a + 1);

            AddQuad(body, a, a + 1, b + 1, b);
        }

        AddQuad(body, (count - 1) * 2, (count - 1) * 2 + 1, backPivot, frontPivot);
        AddQuad(body, frontPivot, backPivot, 1, 0);

        return Build(name, vertices, body, glow);
    }

    private static Mesh Build(string name, List<Vector3> vertices, List<int> body, List<int> glow)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(body, 0);
        mesh.SetTriangles(glow, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddQuad(List<int> triangles, int a, int b, int c, int d)
    {
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
        triangles.Add(a);
        triangles.Add(c);
        triangles.Add(d);
    }
}
