using UnityEngine;

public class SpeedFXController : MonoBehaviour
{
    [Header("Target")]
    public Rigidbody targetRigidbody;
    public Transform speedReference; // optional, if you want forward speed only
    public bool useForwardSpeedOnly = true;

    [Header("Speed Range")]
    public float minSpeedForEffects = 20f;
    public float maxSpeedForEffects = 180f;

    [Header("FOV")]
    public Camera targetCamera;
    public float baseFOV = 70f;
    public float maxFOV = 92f;
    public float fovLerpSpeed = 8f;

    [Header("Speed Lines")]
    public ParticleSystem speedLines;
    public float minLineEmission = 0f;
    public float maxLineEmission = 220f;
    public float minLineSpeed = 8f;
    public float maxLineSpeed = 22f;

    [Header("Distortion")]
    public Material distortionMaterial;
    [Range(0f, 1f)] public float maxDistortionStrength = 0.08f;
    [Range(0.1f, 2f)] public float distortionLerpSpeed = 8f;

    [Header("Boost")]
    public bool isBoosting;
    public float boostFXMultiplier = 1.35f;

    private float currentFX01;

    private void Reset()
    {
        targetCamera = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (targetRigidbody == null)
            return;

        float speed = GetCurrentSpeed();
        float speed01 = Mathf.InverseLerp(minSpeedForEffects, maxSpeedForEffects, speed);

        if (isBoosting)
            speed01 = Mathf.Clamp01(speed01 * boostFXMultiplier);

        currentFX01 = Mathf.Lerp(currentFX01, speed01, Time.deltaTime * distortionLerpSpeed);

        UpdateFOV(currentFX01);
        UpdateSpeedLines(currentFX01);
        UpdateDistortion(currentFX01);
    }

    private float GetCurrentSpeed()
    {
        if (!useForwardSpeedOnly || speedReference == null)
            return targetRigidbody.linearVelocity.magnitude;

        Vector3 localVelocity = speedReference.InverseTransformDirection(targetRigidbody.linearVelocity);
        return Mathf.Abs(localVelocity.z);
    }

    private void UpdateFOV(float fx01)
    {
        if (targetCamera == null)
            return;

        float target = Mathf.Lerp(baseFOV, maxFOV, Mathf.SmoothStep(0f, 1f, fx01));
        targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, target, Time.deltaTime * fovLerpSpeed);
    }

    private void UpdateSpeedLines(float fx01)
    {
        if (speedLines == null)
            return;

        var emission = speedLines.emission;
        var main = speedLines.main;

        emission.rateOverTime = Mathf.Lerp(minLineEmission, maxLineEmission, fx01);

        float particleSpeed = Mathf.Lerp(minLineSpeed, maxLineSpeed, fx01);
        main.startSpeed = particleSpeed;
    }

    private void UpdateDistortion(float fx01)
    {
        if (distortionMaterial == null)
            return;

        float strength = maxDistortionStrength * fx01 * fx01;
        distortionMaterial.SetFloat("_Strength", strength);
    }

    public void SetBoosting(bool boosting)
    {
        isBoosting = boosting;
    }
}