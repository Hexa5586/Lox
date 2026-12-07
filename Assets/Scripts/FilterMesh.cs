using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the thin filter plate with small rounded edges. The mesh stays inside
/// the unit cube so the existing layout scale, optical slab test and bounds all
/// keep working; only the visible silhouette is rounded.
/// </summary>
public static class FilterMesh
{
    public const float DefaultCornerRadius = 0.0015f;

    private const int FilletSegments = 6;
    private const int FlatSegments = 2;

    /// <summary>
    /// Creates a unit-cube mesh whose corners are rounded by a world-space
    /// radius of <paramref name="worldRadius"/> once the object is scaled by
    /// <paramref name="size"/>.
    /// </summary>
    public static Mesh Create(Vector3 size, float worldRadius)
    {
        Vector3 half = new Vector3(
            Mathf.Abs(size.x) * 0.5f,
            Mathf.Abs(size.y) * 0.5f,
            Mathf.Abs(size.z) * 0.5f);

        if (half.x <= 1e-6f || half.y <= 1e-6f || half.z <= 1e-6f)
        {
            return BuiltinCube();
        }

        float minHalf = Mathf.Min(half.x, Mathf.Min(half.y, half.z));
        float radius = Mathf.Clamp(worldRadius, 1e-5f, minHalf * 0.49f);

        Vector3 radii = new Vector3(
            Mathf.Clamp(radius / half.x, 1e-5f, 0.49f),
            Mathf.Clamp(radius / half.y, 1e-5f, 0.49f),
            Mathf.Clamp(radius / half.z, 1e-5f, 0.49f));

        return BuildRoundedBox(radii);
    }

    private static Mesh BuildRoundedBox(Vector3 radii)
    {
        var inner = new Vector3(
            0.5f - radii.x,
            0.5f - radii.y,
            0.5f - radii.z);

        float[] samplesX = AxisSamples(inner.x, radii.x);
        float[] samplesY = AxisSamples(inner.y, radii.y);
        float[] samplesZ = AxisSamples(inner.z, radii.z);
        float[][] samples = { samplesX, samplesY, samplesZ };

        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();

        // Six warped grids: every point on the unit cube is projected onto the
        // rounded box surface, including the denser fillet strips near edges.
        AddFace(vertices, normals, triangles, samples, 0, -1f, inner, radii);
        AddFace(vertices, normals, triangles, samples, 0, 1f, inner, radii);
        AddFace(vertices, normals, triangles, samples, 1, -1f, inner, radii);
        AddFace(vertices, normals, triangles, samples, 1, 1f, inner, radii);
        AddFace(vertices, normals, triangles, samples, 2, -1f, inner, radii);
        AddFace(vertices, normals, triangles, samples, 2, 1f, inner, radii);

        FixTriangleWinding(vertices, normals, triangles);

        var mesh = new Mesh
        {
            name = "FilterRoundedPlate"
        };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddFace(
        List<Vector3> vertices,
        List<Vector3> normals,
        List<int> triangles,
        float[][] samples,
        int normalAxis,
        float normalSign,
        Vector3 inner,
        Vector3 radii)
    {
        int tangentA = normalAxis == 0 ? 1 : 0;
        int tangentB = normalAxis == 2 ? 1 : 2;
        float[] samplesA = samples[tangentA];
        float[] samplesB = samples[tangentB];
        int baseIndex = vertices.Count;
        int stride = samplesB.Length;

        for (int a = 0; a < samplesA.Length; a++)
        {
            for (int b = 0; b < samplesB.Length; b++)
            {
                var cubePoint = Vector3.zero;
                cubePoint[normalAxis] = normalSign * 0.5f;
                cubePoint[tangentA] = samplesA[a];
                cubePoint[tangentB] = samplesB[b];

                Project(cubePoint, inner, radii, out Vector3 position, out Vector3 normal);
                vertices.Add(position);
                normals.Add(normal);
            }
        }

        for (int a = 0; a < samplesA.Length - 1; a++)
        {
            for (int b = 0; b < samplesB.Length - 1; b++)
            {
                int i00 = baseIndex + a * stride + b;
                int i10 = baseIndex + (a + 1) * stride + b;
                int i11 = baseIndex + (a + 1) * stride + b + 1;
                int i01 = baseIndex + a * stride + b + 1;

                triangles.Add(i00);
                triangles.Add(i10);
                triangles.Add(i11);

                triangles.Add(i00);
                triangles.Add(i11);
                triangles.Add(i01);
            }
        }
    }

    private static void Project(
        Vector3 cubePoint,
        Vector3 inner,
        Vector3 radii,
        out Vector3 position,
        out Vector3 normal)
    {
        var nearest = new Vector3(
            Mathf.Clamp(cubePoint.x, -inner.x, inner.x),
            Mathf.Clamp(cubePoint.y, -inner.y, inner.y),
            Mathf.Clamp(cubePoint.z, -inner.z, inner.z));

        Vector3 delta = cubePoint - nearest;
        var scaled = new Vector3(
            delta.x / radii.x,
            delta.y / radii.y,
            delta.z / radii.z);
        float length = scaled.magnitude;

        if (length <= 1e-6f)
        {
            position = cubePoint;
            normal = Vector3.up;
            return;
        }

        position = nearest + new Vector3(
            scaled.x * radii.x,
            scaled.y * radii.y,
            scaled.z * radii.z) / length;

        normal = new Vector3(
            scaled.x / radii.x,
            scaled.y / radii.y,
            scaled.z / radii.z).normalized;
    }

    private static float[] AxisSamples(float innerHalf, float radius)
    {
        var samples = new List<float>();

        for (int i = 0; i <= FilletSegments; i++)
        {
            samples.Add(-0.5f + radius * i / FilletSegments);
        }

        for (int i = 1; i <= FlatSegments; i++)
        {
            samples.Add(-innerHalf + 2f * innerHalf * i / FlatSegments);
        }

        for (int i = 1; i <= FilletSegments; i++)
        {
            samples.Add(innerHalf + radius * i / FilletSegments);
        }

        return samples.ToArray();
    }

    private static void FixTriangleWinding(
        List<Vector3> vertices,
        List<Vector3> normals,
        List<int> triangles)
    {
        for (int i = 0; i < triangles.Count; i += 3)
        {
            int i0 = triangles[i];
            int i1 = triangles[i + 1];
            int i2 = triangles[i + 2];

            Vector3 edge1 = vertices[i1] - vertices[i0];
            Vector3 edge2 = vertices[i2] - vertices[i0];
            Vector3 faceNormal = Vector3.Cross(edge1, edge2);
            Vector3 smoothNormal = normals[i0] + normals[i1] + normals[i2];

            if (Vector3.Dot(faceNormal, smoothNormal) < 0f)
            {
                triangles[i + 1] = i2;
                triangles[i + 2] = i1;
            }
        }
    }

    private static Mesh BuiltinCube()
    {
        Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        return cube != null ? cube : new Mesh();
    }
}
