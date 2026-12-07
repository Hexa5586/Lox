using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class TopLockMechanism : MonoBehaviour
{
    private const int RingSegments = 96;

    private static Mesh symbolQuad;

    private TopLockLamp[] lamps;
    private GameObject lid;
    private GameObject buttonBase;
    private GameObject endButton;
    private Collider endButtonCollider;
    private Collider baseCollider;
    private bool open;

    public bool IsOpen => open;

    public void Configure(
        TopLockLamp[] goalLamps,
        GameObject lidObject,
        GameObject buttonBaseObject,
        GameObject endButtonObject,
        Collider buttonCollider,
        Collider lockBaseCollider)
    {
        lamps = goalLamps;
        lid = lidObject;
        buttonBase = buttonBaseObject;
        endButton = endButtonObject;
        endButtonCollider = buttonCollider;
        baseCollider = lockBaseCollider;

        if (buttonBase != null)
        {
            buttonBase.SetActive(false);
        }

        if (endButton != null)
        {
            endButton.SetActive(false);
        }

        if (endButtonCollider != null)
        {
            endButtonCollider.enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (open || lamps == null || lamps.Length == 0)
        {
            return;
        }

        for (int i = 0; i < lamps.Length; i++)
        {
            TopLockLamp lamp = lamps[i];

            if (lamp != null && lamp.IsLit)
            {
                return;
            }
        }

        Open();
    }

    private void Open()
    {
        open = true;

        if (lid != null)
        {
            lid.SetActive(false);
        }

        if (buttonBase != null)
        {
            buttonBase.SetActive(true);
        }

        if (endButton != null)
        {
            endButton.SetActive(true);
        }

        if (endButtonCollider != null)
        {
            endButtonCollider.enabled = true;
        }

        if (baseCollider != null)
        {
            baseCollider.enabled = false;
        }
    }

    public static Mesh CreateRoundedButtonMesh(
        float radius,
        float height,
        float bevel,
        int segments = 96,
        int bevelRings = 8)
    {
        float r = Mathf.Max(radius, 0.0001f);
        float h = Mathf.Max(height, 0.0002f);
        float b = Mathf.Clamp(bevel, 0.0001f, Mathf.Min(r * 0.45f, h * 0.45f));
        int ringCount = 2 + bevelRings * 2;
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();

        // Profile rings from the bottom face to the top face. Both rims use a
        // quarter-round so the button reads as moulded frosted plastic.
        var ringRadius = new List<float>(ringCount);
        var ringZ = new List<float>(ringCount);
        var ringNormal = new List<Vector3>(ringCount);

        ringRadius.Add(r - b);
        ringZ.Add(0f);
        ringNormal.Add(Vector3.back);

        for (int i = 1; i < bevelRings; i++)
        {
            float a = -Mathf.PI * 0.5f + Mathf.PI * 0.5f * i / bevelRings;
            ringRadius.Add(r - b + b * Mathf.Cos(a));
            ringZ.Add(b + b * Mathf.Sin(a));
            ringNormal.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
        }

        ringRadius.Add(r);
        ringZ.Add(b);
        ringNormal.Add(Vector3.right);

        ringRadius.Add(r);
        ringZ.Add(h - b);
        ringNormal.Add(Vector3.right);

        for (int i = 1; i < bevelRings; i++)
        {
            float a = Mathf.PI * 0.5f * i / bevelRings;
            ringRadius.Add(r - b + b * Mathf.Cos(a));
            ringZ.Add(h - b + b * Mathf.Sin(a));
            ringNormal.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
        }

        ringRadius.Add(r - b);
        ringZ.Add(h);
        ringNormal.Add(Vector3.forward);

        var ringStart = new int[ringCount];

        for (int ring = 0; ring < ringCount; ring++)
        {
            ringStart[ring] = vertices.Count;
            float ringR = ringRadius[ring];
            float z = ringZ[ring];
            Vector3 radial = ringNormal[ring];
            Vector3 radialNormal = new Vector3(radial.x, radial.y, 0f).normalized;

            for (int s = 0; s < segments; s++)
            {
                float angle = Mathf.PI * 2f * s / segments;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                vertices.Add(new Vector3(cos * ringR, sin * ringR, z));
                normals.Add(new Vector3(
                    radialNormal.x * cos,
                    radialNormal.x * sin,
                    radial.z).normalized);
            }
        }

        for (int ring = 0; ring < ringCount - 1; ring++)
        {
            int lower = ringStart[ring];
            int upper = ringStart[ring + 1];

            for (int s = 0; s < segments; s++)
            {
                int next = (s + 1) % segments;
                triangles.Add(lower + s);
                triangles.Add(upper + next);
                triangles.Add(upper + s);

                triangles.Add(lower + s);
                triangles.Add(lower + next);
                triangles.Add(upper + next);
            }
        }

        int bottomCenter = vertices.Count;
        vertices.Add(Vector3.zero);
        normals.Add(Vector3.back);
        int bottomRing = ringStart[0];

        for (int s = 0; s < segments; s++)
        {
            int next = (s + 1) % segments;
            triangles.Add(bottomCenter);
            triangles.Add(bottomRing + next);
            triangles.Add(bottomRing + s);
        }

        int topCenter = vertices.Count;
        vertices.Add(new Vector3(0f, 0f, h));
        normals.Add(Vector3.forward);
        int topRing = ringStart[ringCount - 1];

        for (int s = 0; s < segments; s++)
        {
            int next = (s + 1) % segments;
            triangles.Add(topCenter);
            triangles.Add(topRing + s);
            triangles.Add(topRing + next);
        }

        var mesh = new Mesh { name = "TopLockRoundedButton" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    public static Mesh CreateSymbolQuad()
    {
        if (symbolQuad != null)
        {
            return symbolQuad;
        }

        symbolQuad = new Mesh { name = "TopLockEndSymbol" };
        symbolQuad.SetVertices(new List<Vector3>
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f)
        });
        symbolQuad.SetUVs(0, new List<Vector2>
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        });
        symbolQuad.SetNormals(new List<Vector3>
        {
            Vector3.forward,
            Vector3.forward,
            Vector3.forward,
            Vector3.forward
        });
        symbolQuad.SetTriangles(new[] { 0, 1, 2, 2, 1, 3 }, 0);
        symbolQuad.RecalculateBounds();
        return symbolQuad;
    }

    public static Mesh CreateRingMesh(float outerRadius, float innerRadius, float height)
    {
        float outer = Mathf.Max(outerRadius, 0.0001f);
        float inner = Mathf.Clamp(innerRadius, 0.0001f, outer - 0.0001f);

        var vertices = new List<Vector3>(RingSegments * 16);
        var triangles = new List<int>(RingSegments * 24);
        float step = Mathf.PI * 2f / RingSegments;

        for (int i = 0; i < RingSegments; i++)
        {
            float a0 = i * step;
            float a1 = (i + 1) * step;

            Vector3 outer0 = new Vector3(Mathf.Cos(a0) * outer, Mathf.Sin(a0) * outer, 0f);
            Vector3 outer1 = new Vector3(Mathf.Cos(a1) * outer, Mathf.Sin(a1) * outer, 0f);
            Vector3 inner0 = new Vector3(Mathf.Cos(a0) * inner, Mathf.Sin(a0) * inner, 0f);
            Vector3 inner1 = new Vector3(Mathf.Cos(a1) * inner, Mathf.Sin(a1) * inner, 0f);

            Vector3 outer0Top = outer0 + Vector3.forward * height;
            Vector3 outer1Top = outer1 + Vector3.forward * height;
            Vector3 inner0Top = inner0 + Vector3.forward * height;
            Vector3 inner1Top = inner1 + Vector3.forward * height;

            AddQuad(vertices, triangles, outer0, outer1, outer1Top, outer0Top);
            AddQuad(vertices, triangles, inner1, inner0, inner0Top, inner1Top);
            AddQuad(vertices, triangles, outer0Top, outer1Top, inner1Top, inner0Top);
            AddQuad(vertices, triangles, inner0, inner1, outer1, outer0);
        }

        var mesh = new Mesh { name = "TopLockRing" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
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
}
