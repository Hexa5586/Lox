using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class LevelBox : MonoBehaviour
{
    private readonly List<LaserReceiver> receivers = new List<LaserReceiver>();

    public void RegisterReceiver(LaserReceiver receiver)
    {
        if (receiver != null && !receivers.Contains(receiver))
        {
            receivers.Add(receiver);
        }
    }

    public void UnregisterReceiver(LaserReceiver receiver)
    {
        receivers.Remove(receiver);
    }

    public bool IsColorLit(string targetColorId)
    {
        for (int i = 0; i < receivers.Count; i++)
        {
            LaserReceiver receiver = receivers[i];

            if (receiver != null && receiver.IsReceiving && receiver.ColorId == targetColorId)
            {
                return true;
            }
        }

        return false;
    }
}
