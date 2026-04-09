using UnityEngine;

public class SpeedEdgeDistortionController : MonoBehaviour
{
    [Header("Material")]
    public Material distortionMaterial;

    [Header("Car Source")]
    public ArcadeCarControllerBase targetCar;

    [Header("Camera")]
    public Camera targetCamera;
    public float baseFov = 60f;
    public float maxFov = 82f;

    [Header("Speed Range")]
    public float minSpeedKmh = 40f;
    public float maxSpeedKmh = 240f;

    [Header("Distortion")]
    public float maxStrength = 0.035f;
    public float maxEdgeTint = 0.05f;
    public float lerpSpeed = 6f;

    [Header("Optional Streak Controls")]
    public float maxShaderSpeedValue = 0.75f;
    public float maxLineBlend = 0.65f;

    [Header("Boost")]
    public float boostExtra = 0.18f;
    public float boostResponse = 10f;

    private float current01;
    private float boostBlend;

    private static readonly int StrengthId = Shader.PropertyToID("_DistortionStrength");
    private static readonly int EdgeTintId = Shader.PropertyToID("_Speed");
    private static readonly int ShaderSpeedId = Shader.PropertyToID("_ShaderSpeed");
    private static readonly int LineBlendId = Shader.PropertyToID("_LineBlend");

    private void LateUpdate()
    {
        if (distortionMaterial == null || targetCar == null)
            return;

        float speedKmh = targetCar.CurrentSpeedKmh;

        // Base speed mapping
        float speed01 = Mathf.InverseLerp(minSpeedKmh, maxSpeedKmh, speedKmh);

        // Softer curve than squaring at the end
        float shapedSpeed = Mathf.SmoothStep(0f, 1f, speed01);

        // Separate boost layer instead of multiplying speed
        float targetBoost = targetCar.IsBoosting ? 1f : 0f;
        boostBlend = Mathf.Lerp(boostBlend, targetBoost, Time.deltaTime * boostResponse);

        // FOV compensation
        float fov01 = 0f;
        if (targetCamera != null)
            fov01 = Mathf.InverseLerp(baseFov, maxFov, targetCamera.fieldOfView);

        // When FOV is already high, reduce distortion a bit
        float fovCompensation = Mathf.Lerp(1f, 0.72f, fov01);

        float target01 = (shapedSpeed + boostBlend * boostExtra) * fovCompensation;
        target01 = Mathf.Clamp01(target01);

        current01 = Mathf.Lerp(current01, target01, Time.deltaTime * lerpSpeed);

        distortionMaterial.SetFloat(StrengthId, maxStrength * current01);
        distortionMaterial.SetFloat(EdgeTintId, maxEdgeTint * current01);
        distortionMaterial.SetFloat(ShaderSpeedId, maxShaderSpeedValue * current01);
        distortionMaterial.SetFloat(LineBlendId, maxLineBlend * current01);
    }
}