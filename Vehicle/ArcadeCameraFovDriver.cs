using UnityEngine;
using Unity.Cinemachine;

public class ArcadeCameraFovDriver : MonoBehaviour
{
    public ArcadeCarControllerBase car;
    public CinemachineCamera cinemachineCamera;

    [Header("FOV")]
    public float baseFov = 60f;
    public float maxFov = 82f;
    public float maxSpeedKmhForFov = 700f;
    public float fovSharpness = 6f;
    public float extraBoostFov = 4f;

    private void LateUpdate()
    {
        if (car == null || cinemachineCamera == null)
            return;

        float speedT = Mathf.Clamp01(car.CurrentSpeedKmh / Mathf.Max(1f, maxSpeedKmhForFov));
        float targetFov = Mathf.Lerp(baseFov, maxFov, speedT);

        if (car.IsBoosting)
            targetFov += extraBoostFov;

        LensSettings lens = cinemachineCamera.Lens;
        lens.FieldOfView = Mathf.Lerp(
            lens.FieldOfView,
            targetFov,
            1f - Mathf.Exp(-fovSharpness * Time.deltaTime)
        );

        cinemachineCamera.Lens = lens;
    }
}