using UnityEngine;

public static class DevicePicker
{
    public static Inspectable Pick(Vector3 screenPosition, Camera camera)
    {
        if (camera == null)
        {
            return null;
        }

        Ray ray = camera.ScreenPointToRay(screenPosition);

        // The nearest collider decides: inspectable devices, locks and lamps are
        // selectable, anything else occludes.
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            return hit.collider.GetComponentInParent<Inspectable>();
        }

        return null;
    }
}
