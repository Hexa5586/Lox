using UnityEngine;

[DisallowMultipleComponent]
public class TopLockEndButton : MonoBehaviour
{
    private void OnMouseUp()
    {
        if (!Input.GetMouseButtonUp(0))
        {
            return;
        }

        GameFlowUI flow = GameFlowUI.Instance;

        if (flow != null)
        {
            flow.ShowWinDialog();
        }
    }
}
