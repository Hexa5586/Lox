using UnityEngine;

[DisallowMultipleComponent]
public class LaserConcaveMirror : MonoBehaviour
{
    [SerializeField] private float radius = 0.18f;
    [SerializeField] private float aperture = 0.2f;

    public void Configure(float curveRadius, float opening)
    {
        radius = Mathf.Max(0.01f, curveRadius);
        aperture = Mathf.Max(0.001f, opening);
    }

    public bool TryIntersect(
        Vector2 origin,
        Vector2 direction,
        out float distance,
        out Vector2 normal,
        out bool reflective)
    {
        distance = 0f;
        normal = Vector2.right;
        reflective = false;

        if (radius <= 1e-6f || aperture <= 1e-6f)
        {
            return false;
        }

        Quaternion inverseRotation = Quaternion.Inverse(transform.localRotation);
        Vector3 localOrigin3 = inverseRotation * (new Vector3(origin.x, origin.y, 0f) - transform.localPosition);
        Vector3 localDirection3 = inverseRotation * new Vector3(direction.x, direction.y, 0f);

        Vector2 localOrigin = new Vector2(localOrigin3.x, localOrigin3.y);
        Vector2 localDirection = new Vector2(localDirection3.x, localDirection3.y).normalized;
        Vector2 center = new Vector2(-radius, 0f);
        Vector2 toOrigin = localOrigin - center;

        float b = Vector2.Dot(toOrigin, localDirection);
        float c = toOrigin.sqrMagnitude - radius * radius;
        float discriminant = b * b - c;

        if (discriminant < 0f)
        {
            return false;
        }

        float root = Mathf.Sqrt(discriminant);
        float tMinus = -b - root;
        float tPlus = -b + root;
        float halfAperture = Mathf.Min(aperture * 0.5f, radius * 0.98f);
        float beta = Mathf.Asin(halfAperture / radius);
        float frontMinX = -radius + radius * Mathf.Cos(beta);

        bool found = false;
        float bestT = float.PositiveInfinity;
        Vector2 bestPoint = Vector2.zero;

        TryCandidate(localOrigin, localDirection, tMinus, frontMinX, halfAperture, ref found, ref bestT, ref bestPoint);
        TryCandidate(localOrigin, localDirection, tPlus, frontMinX, halfAperture, ref found, ref bestT, ref bestPoint);

        if (!found)
        {
            return false;
        }

        Vector2 point = bestPoint;
        distance = bestT;
        Vector2 localNormal = (center - point) / radius;
        Vector3 normal3 = transform.localRotation * new Vector3(localNormal.x, localNormal.y, 0f);
        normal = new Vector2(normal3.x, normal3.y).normalized;
        reflective = Vector2.Dot(direction, normal) < 0f;
        return true;
    }

    private static void TryCandidate(
        Vector2 origin,
        Vector2 direction,
        float t,
        float frontMinX,
        float halfAperture,
        ref bool found,
        ref float bestT,
        ref Vector2 point)
    {
        Vector2 candidate = origin + direction * t;

        // The mesh only covers the front arc from -beta to +beta. Points on the
        // complementary part of the circle are not visible mirror surface and must
        // not produce a reflection (or absorb the beam) in mid-air.
        if (t <= 0.0001f
            || Mathf.Abs(candidate.y) > halfAperture
            || candidate.x < frontMinX - 0.00001f)
        {
            return;
        }

        if (!found || t < bestT)
        {
            found = true;
            bestT = t;
            point = candidate;
        }
    }
}
