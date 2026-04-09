using UnityEngine;

public class EnergyRingBurst : MonoBehaviour
{
    public float lifetime = 0.25f;
    public float startScale = 0.5f;
    public float endScale = 2.0f;
    public AnimationCurve alphaCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

    private float timer;
    private MaterialPropertyBlock mpb;
    private Renderer rend;

    private static readonly int ColorId = Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        rend = GetComponent<Renderer>();
        mpb = new MaterialPropertyBlock();
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / lifetime);

        float scale = Mathf.Lerp(startScale, endScale, t);
        transform.localScale = Vector3.one * scale;

        if (rend != null)
        {
            rend.GetPropertyBlock(mpb);
            Color c = Color.white;
            c.a = alphaCurve.Evaluate(t);
            mpb.SetColor(ColorId, c);
            rend.SetPropertyBlock(mpb);
        }

        if (t >= 1f)
            Destroy(gameObject);
    }
}