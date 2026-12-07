using UnityEngine;

[DisallowMultipleComponent]
public class TopLockPulseRings : MonoBehaviour
{
    private const float PulsePeriod = 1.2f;
    private const float PulseLife = 0.8f;
    private const float Feather = 0.012f;

    private Renderer targetRenderer;
    private MaterialPropertyBlock propertyBlock;
    private float buttonRadius;
    private float ringThickness;
    private float maxRadius;
    private float elapsed;

    public void Configure(float radius, float thickness)
    {
        buttonRadius = Mathf.Max(0.0001f, radius);
        ringThickness = Mathf.Max(0.0001f, thickness);
        maxRadius = buttonRadius * 2.5f;

        transform.localScale = new Vector3(maxRadius * 2f, maxRadius * 2f, 1f);

        targetRenderer = GetComponent<Renderer>();
    }

    private void OnEnable()
    {
        elapsed = 0f;

        if (targetRenderer == null)
        {
            targetRenderer = GetComponent<Renderer>();
        }
    }

    private void Update()
    {
        if (targetRenderer == null)
        {
            return;
        }

        elapsed += Time.deltaTime;
        float phase = Mathf.Repeat(elapsed, PulsePeriod);

        if (phase >= PulseLife)
        {
            targetRenderer.enabled = false;
            return;
        }

        float progress = phase / PulseLife;
        float inner = buttonRadius + progress * buttonRadius;
        float outer = inner + ringThickness;
        float alpha = 1f - progress;

        if (propertyBlock == null)
        {
            propertyBlock = new MaterialPropertyBlock();
        }

        targetRenderer.enabled = true;
        targetRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_Color", new Color(1f, 1f, 1f, alpha));
        propertyBlock.SetFloat("_InnerRadius", inner / maxRadius);
        propertyBlock.SetFloat("_OuterRadius", outer / maxRadius);
        propertyBlock.SetFloat("_Feather", Feather);
        targetRenderer.SetPropertyBlock(propertyBlock);
    }
}
