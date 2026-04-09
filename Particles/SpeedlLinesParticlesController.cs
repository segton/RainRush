using UnityEngine;

public class SpeedLinesParticleController : MonoBehaviour
{
    [Header("References")]
    public ArcadeCarControllerBase targetCar;
    public ParticleSystem speedLines;

    [Header("Speed Mapping")]
    public float minSpeedKmh = 40f;
    public float maxSpeedKmh = 220f;

    [Header("Emission")]
    public float minEmission = 0f;
    public float maxEmission = 220f;

    [Header("Particle Speed")]
    public float minParticleSpeed = 8f;
    public float maxParticleSpeed = 40f;

    [Header("Particle Lifetime")]
    public float minLifetime = 0.18f;
    public float maxLifetime = 0.45f;

    [Header("Boost")]
    public float boostEmissionMultiplier = 1.35f;
    public float boostSpeedMultiplier = 1.2f;

    [Header("Smoothing")]
    public float lerpSpeed = 8f;

    private float current01;

    private void LateUpdate()
    {
        if (targetCar == null || speedLines == null)
            return;

        float speed01 = Mathf.InverseLerp(minSpeedKmh, maxSpeedKmh, targetCar.CurrentSpeedKmh);

        if (targetCar.IsBoosting)
            speed01 = Mathf.Clamp01(speed01 * boostEmissionMultiplier);

        current01 = Mathf.Lerp(current01, speed01, Time.deltaTime * lerpSpeed);

        float emissionRate = Mathf.Lerp(minEmission, maxEmission, current01);
        float particleSpeed = Mathf.Lerp(minParticleSpeed, maxParticleSpeed, current01);
        float lifetime = Mathf.Lerp(minLifetime, maxLifetime, current01);

        if (targetCar.IsBoosting)
        {
            emissionRate *= boostEmissionMultiplier;
            particleSpeed *= boostSpeedMultiplier;
        }

        var emission = speedLines.emission;
        emission.rateOverTime = emissionRate;

        var main = speedLines.main;
        main.startSpeed = particleSpeed;
        main.startLifetime = lifetime;
    }
}