using System.Collections.Generic;
using UnityEngine;

public static class EmitterMesh
{
    private const float LinerLocalZ = -0.05f;
    private const float BaseOuterRadius = 0.042f;
    private const float BaseInnerRadius = 0.016f;
    private const float BaseHalfDepth = 0.016f;
    private const float NeckRadius = 0.014f;
    private const float NeckTopZ = -0.006f;
    private const float BarrelRadius = 0.027f;
    private const float BarrelX0 = -0.020f;
    private const float BarrelX1 = 0.024f;
    private const float TorusCenterX = 0.026f;
    private const float TorusMajorRadius = 0.021f;
    private const float TorusTubeRadius = 0.006f;
    private const float NozzleRadius = 0.009f;
    private const float NozzleX0 = 0.020f;
    private const float MuzzleX = 0.033f;

    private const int RadialSegments = 40;
    private const int TorusMajorSegments = 40;
    private const int TorusMinorSegments = 16;

    public static Mesh Create(float scale, Vector3 localForward)
    {
        if (scale <= 1e-5f)
        {
            scale = 0.033f;
        }

        if (localForward.sqrMagnitude < 1e-8f)
        {
            localForward = Vector3.right;
        }

        var bodyVertices = new List<Vector3>(1536);
        var bodyTriangles = new List<int>(3072);
        var glowVertices = new List<Vector3>(1536);
        var glowTriangles = new List<int>(3072);

        BuildBase(bodyVertices, bodyTriangles);
        BuildNeck(bodyVertices, bodyTriangles);
        BuildBarrel(bodyVertices, bodyTriangles);
        BuildGlow(glowVertices, glowTriangles);

        float radians = Mathf.Atan2(localForward.y, localForward.x);
        Quaternion align = Quaternion.Euler(0f, 0f, radians * Mathf.Rad2Deg);

        int bodyCount = bodyVertices.Count;
        int total = bodyCount + glowVertices.Count;
        var vertices = new Vector3[total];
        var uvs = new Vector2[total];

        for (int i = 0; i < bodyCount; i++)
        {
            vertices[i] = align * bodyVertices[i] / scale;
        }

        for (int i = 0; i < glowVertices.Count; i++)
        {
            vertices[bodyCount + i] = align * glowVertices[i] / scale;
        }

        var glowTris = new List<int>(glowTriangles.Count);

        for (int i = 0; i < glowTriangles.Count; i++)
        {
            glowTris.Add(glowTriangles[i] + bodyCount);
        }

        var mesh = new Mesh { name = "EmitterStageLight" };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.subMeshCount = 2;
        mesh.SetTriangles(bodyTriangles, 0);
        mesh.SetTriangles(glowTris, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void BuildBase(List<Vector3> vertices, List<int> triangles)
    {
        float z0 = LinerLocalZ - BaseHalfDepth;
        float z1 = LinerLocalZ + BaseHalfDepth;

        for (int i = 0; i < RadialSegments; i++)
        {
            float a0 = Mathf.PI * 2f * i / RadialSegments;
            float a1 = Mathf.PI * 2f * (i + 1) / RadialSegments;

            Vector3 outer0 = RingPoint(BaseOuterRadius, a0, z0);
            Vector3 outer1 = RingPoint(BaseOuterRadius, a1, z0);
            Vector3 outer0Top = RingPoint(BaseOuterRadius, a0, z1);
            Vector3 outer1Top = RingPoint(BaseOuterRadius, a1, z1);
            Vector3 inner0 = RingPoint(BaseInnerRadius, a0, z0);
            Vector3 inner1 = RingPoint(BaseInnerRadius, a1, z0);
            Vector3 inner0Top = RingPoint(BaseInnerRadius, a0, z1);
            Vector3 inner1Top = RingPoint(BaseInnerRadius, a1, z1);

            AddQuad(vertices, triangles, outer0, outer1, outer1Top, outer0Top);
            AddQuad(vertices, triangles, inner1, inner0, inner0Top, inner1Top);
            AddQuad(vertices, triangles, outer0Top, outer1Top, inner1Top, inner0Top);
            AddQuad(vertices, triangles, inner0, inner1, outer1, outer0);
        }
    }

    private static void BuildNeck(List<Vector3> vertices, List<int> triangles)
    {
        BuildCylinderZ(vertices, triangles, NeckRadius, LinerLocalZ + BaseHalfDepth, NeckTopZ);
    }

    private static void BuildBarrel(List<Vector3> vertices, List<int> triangles)
    {
        BuildCylinderX(vertices, triangles, BarrelRadius, BarrelX0, BarrelX1);
    }

    private static void BuildGlow(List<Vector3> vertices, List<int> triangles)
    {
        BuildTorusX(
            vertices,
            triangles,
            TorusCenterX,
            TorusMajorRadius,
            TorusTubeRadius,
            TorusMajorSegments,
            TorusMinorSegments);
        BuildCylinderX(vertices, triangles, NozzleRadius, NozzleX0, MuzzleX);
    }

    private static void BuildCylinderX(
        List<Vector3> vertices,
        List<int> triangles,
        float radius,
        float x0,
        float x1)
    {
        for (int i = 0; i < RadialSegments; i++)
        {
            float a0 = Mathf.PI * 2f * i / RadialSegments;
            float a1 = Mathf.PI * 2f * (i + 1) / RadialSegments;

            Vector3 p00 = new Vector3(x0, Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius);
            Vector3 p01 = new Vector3(x0, Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius);
            Vector3 p10 = new Vector3(x1, Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius);
            Vector3 p11 = new Vector3(x1, Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius);

            AddQuad(vertices, triangles, p00, p10, p11, p01);
        }

        Vector3 center0 = new Vector3(x0, 0f, 0f);
        Vector3 center1 = new Vector3(x1, 0f, 0f);

        for (int i = 0; i < RadialSegments; i++)
        {
            float a0 = Mathf.PI * 2f * i / RadialSegments;
            float a1 = Mathf.PI * 2f * (i + 1) / RadialSegments;

            Vector3 back0 = new Vector3(x0, Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius);
            Vector3 back1 = new Vector3(x0, Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius);
            Vector3 front0 = new Vector3(x1, Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius);
            Vector3 front1 = new Vector3(x1, Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius);

            AddTriangle(vertices, triangles, center0, back1, back0);
            AddTriangle(vertices, triangles, center1, front0, front1);
        }
    }

    private static void BuildCylinderZ(
        List<Vector3> vertices,
        List<int> triangles,
        float radius,
        float z0,
        float z1)
    {
        for (int i = 0; i < RadialSegments; i++)
        {
            float a0 = Mathf.PI * 2f * i / RadialSegments;
            float a1 = Mathf.PI * 2f * (i + 1) / RadialSegments;

            Vector3 p00 = new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, z0);
            Vector3 p01 = new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, z0);
            Vector3 p10 = new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, z1);
            Vector3 p11 = new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, z1);

            AddQuad(vertices, triangles, p00, p10, p11, p01);
        }

        Vector3 center0 = new Vector3(0f, 0f, z0);
        Vector3 center1 = new Vector3(0f, 0f, z1);

        for (int i = 0; i < RadialSegments; i++)
        {
            float a0 = Mathf.PI * 2f * i / RadialSegments;
            float a1 = Mathf.PI * 2f * (i + 1) / RadialSegments;

            Vector3 bottom0 = new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, z0);
            Vector3 bottom1 = new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, z0);
            Vector3 top0 = new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, z1);
            Vector3 top1 = new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, z1);

            AddTriangle(vertices, triangles, center0, bottom1, bottom0);
            AddTriangle(vertices, triangles, center1, top0, top1);
        }
    }

    private static void BuildTorusX(
        List<Vector3> vertices,
        List<int> triangles,
        float centerX,
        float majorRadius,
        float tubeRadius,
        int majorSegments,
        int minorSegments)
    {
        for (int i = 0; i < majorSegments; i++)
        {
            float th0 = Mathf.PI * 2f * i / majorSegments;
            float th1 = Mathf.PI * 2f * (i + 1) / majorSegments;

            for (int j = 0; j < minorSegments; j++)
            {
                float ph0 = Mathf.PI * 2f * j / minorSegments;
                float ph1 = Mathf.PI * 2f * (j + 1) / minorSegments;

                Vector3 p00 = TorusPoint(centerX, majorRadius, tubeRadius, th0, ph0);
                Vector3 p10 = TorusPoint(centerX, majorRadius, tubeRadius, th1, ph0);
                Vector3 p11 = TorusPoint(centerX, majorRadius, tubeRadius, th1, ph1);
                Vector3 p01 = TorusPoint(centerX, majorRadius, tubeRadius, th0, ph1);

                AddQuad(vertices, triangles, p00, p10, p11, p01);
            }
        }
    }

    private static Vector3 RingPoint(float radius, float angle, float z)
    {
        return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);
    }

    private static Vector3 TorusPoint(
        float centerX,
        float majorRadius,
        float tubeRadius,
        float majorAngle,
        float minorAngle)
    {
        float radial = majorRadius + tubeRadius * Mathf.Cos(minorAngle);
        return new Vector3(
            centerX + tubeRadius * Mathf.Sin(minorAngle),
            radial * Mathf.Cos(majorAngle),
            radial * Mathf.Sin(majorAngle));
    }

    private static void AddQuad(
        List<Vector3> vertices,
        List<int> triangles,
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 d)
    {
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);
        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
        triangles.Add(start);
        triangles.Add(start + 2);
        triangles.Add(start + 3);
    }

    private static void AddTriangle(
        List<Vector3> vertices,
        List<int> triangles,
        Vector3 a,
        Vector3 b,
        Vector3 c)
    {
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
    }
}
