using UnityEngine;

public class ArcadeCarEffects : MonoBehaviour
{
    [Header("Source")]
    public ArcadeCarControllerBase car;
    public Rigidbody carRb;

    [Header("Drift Effects")]
    public ParticleSystem leftTireSmoke;
    public ParticleSystem rightTireSmoke;
    public TrailRenderer leftDriftTrail;
    public TrailRenderer rightDriftTrail;
    public AudioSource tireScreechAudio;

    [Header("Boost Effects")]
    public ParticleSystem boostFlameLeft;
    public ParticleSystem boostFlameRight;

    [Header("Speed Effects")]
    public ParticleSystem speedLines;

    [Header("Thresholds")]
    public float driftMinSpeedKmh = 60f;
    public float screechSidewaysThreshold = 0.25f;
    public float speedLinesMinKmh = 140f;
    public float speedLinesMaxKmh = 700f;

    private void LateUpdate()
    {
        if (car == null || carRb == null)
            return;

        float speedKmh = car.CurrentSpeedKmh;
        Vector3 localVel = car.transform.InverseTransformDirection(carRb.linearVelocity);
        float sidewaysRatio = Mathf.Abs(localVel.x) / Mathf.Max(1f, Mathf.Abs(localVel.z));

        bool driftingHard = car.IsDrifting && speedKmh > driftMinSpeedKmh;
        bool screeching = driftingHard && sidewaysRatio > screechSidewaysThreshold;

        SetParticlePlaying(leftTireSmoke, screeching);
        SetParticlePlaying(rightTireSmoke, screeching);

        if (leftDriftTrail != null)
            leftDriftTrail.emitting = screeching;
        if (rightDriftTrail != null)
            rightDriftTrail.emitting = screeching;

        if (tireScreechAudio != null)
        {
            if (screeching)
            {
                if (!tireScreechAudio.isPlaying)
                    tireScreechAudio.Play();

                tireScreechAudio.volume = Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(sidewaysRatio));
                tireScreechAudio.pitch = Mathf.Lerp(0.9f, 1.2f, Mathf.Clamp01(speedKmh / 300f));
            }
            else
            {
                tireScreechAudio.volume = Mathf.Lerp(tireScreechAudio.volume, 0f, Time.deltaTime * 8f);
                if (tireScreechAudio.isPlaying && tireScreechAudio.volume < 0.02f)
                    tireScreechAudio.Stop();
            }
        }

        bool boosting = car.IsBoosting;
        SetParticlePlaying(boostFlameLeft, boosting);
        SetParticlePlaying(boostFlameRight, boosting);

        if (speedLines != null)
        {
            var emission = speedLines.emission;
            var main = speedLines.main;

            float t = Mathf.InverseLerp(speedLinesMinKmh, speedLinesMaxKmh, speedKmh);
            emission.rateOverTime = Mathf.Lerp(0f, 220f, t);
            main.startSpeed = Mathf.Lerp(10f, 85f, t);
            main.startSize = Mathf.Lerp(0.03f, 0.12f, t);

            SetParticlePlaying(speedLines, speedKmh >= speedLinesMinKmh);
        }
    }

    private void SetParticlePlaying(ParticleSystem ps, bool shouldPlay)
    {
        if (ps == null)
            return;

        if (shouldPlay)
        {
            if (!ps.isPlaying)
                ps.Play();
        }
        else
        {
            if (ps.isPlaying)
                ps.Stop();
        }
    }
}