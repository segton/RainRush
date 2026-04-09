using UnityEngine;
using Unity.Cinemachine;

public class DriftCameraTilt : MonoBehaviour
{
    [Header("References")]
    public ArcadeCarControllerBase car;
    public CinemachineCamera cinemachineCamera;

    [Header("Tilt")]
    public float normalSteerTilt = 3f;
    public float driftTiltMin = 10f;
    public float driftTiltMax = 24f;
    public float tiltSharpness = 10f;

    [Header("Optional Extra Scaling")]
    public float driftTiltPower = 0.75f;   // lower = stronger earlier
    public float boostTiltBonus = 3f;

    private float currentDutch;

    private void LateUpdate()
    {
        if (car == null || cinemachineCamera == null)
            return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        float targetDutch;

        if (car.IsDrifting && car.DriftDirection != 0)
        {
            float carve01 = Mathf.Clamp01(car.CurrentDriftCarve01);

            // Makes tilt ramp up harder at low/mid carve
            float curvedCarve = Mathf.Pow(carve01, driftTiltPower);

            float driftTilt = Mathf.Lerp(driftTiltMin, driftTiltMax, curvedCarve);

            if (car.IsBoosting)
                driftTilt += boostTiltBonus;

            targetDutch = -car.DriftDirection * driftTilt;
        }
        else
        {
            float steer01 = 0f;

            if (car.maxVisualSteerAngle > 0.001f)
                steer01 = Mathf.Clamp(car.CurrentVisualSteerAngle / car.maxVisualSteerAngle, -1f, 1f);

            targetDutch = -steer01 * normalSteerTilt;
        }

        currentDutch = Mathf.Lerp(
            currentDutch,
            targetDutch,
            1f - Mathf.Exp(-tiltSharpness * dt)
        );

        var lens = cinemachineCamera.Lens;
        lens.Dutch = currentDutch;
        cinemachineCamera.Lens = lens;
    }
}