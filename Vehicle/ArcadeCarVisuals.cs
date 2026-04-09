using UnityEngine;

public class ArcadeCarVisuals : MonoBehaviour
{
    [Header("Drift Visual Exit")]
    public float driftVisualYawLowAngleThreshold = 10f;
    public float driftVisualYawHoldMin = 0.06f;
    public float driftVisualYawHoldMax = 0.18f;
    public float driftVisualYawRecoverSharpness = 4f;
    public float driftVisualSlipYawScale = 0.22f;
    public float driftVisualYawExitMinSlip = 8f;
    public float driftVisualYawExitMaxSlip = 40f;
    public float driftVisualYawExitInfluence = 1f;

    private float cachedExitSlipAbs;
    private float driftVisualYawHoldTimer;
    private float cachedExitBodyYaw;

    [Header("Source")]
    public ArcadeCarControllerBase car;
    public Rigidbody carRb;

    [Header("Body")]
    public Transform bodyMeshRoot;

    [Tooltip("Small body yaw during regular steering")]
    public float bodyYawNormal = 2f;

    [Tooltip("Extra visual yaw while drift is locked, even at shallow angle")]
    public float bodyYawDriftMin = 4f;

    [Tooltip("Extra visual yaw when drift carve is fully built")]
    public float bodyYawDriftMax = 14f;

    [Tooltip("Hard cap for visual-only body yaw")]
    public float maxVisualDriftYaw = 18f;

    [Tooltip("Normal body roll from steering")]
    public float bodyRollAmount = 5f;

    [Tooltip("Extra body roll added during drift")]
    public float driftBodyRollMin = 3f;

    [Tooltip("Extra body roll at full drift carve")]
    public float driftBodyRollMax = 9f;

    [Tooltip("Very small nose lift / settle during drift")]
    public float driftBodyPitchAmount = 1.5f;

    public float bodyPitchAccel = 2f;
    public float bodyPitchBrake = 3f;
    public float bodySharpness = 10f;

    [Header("Drift Exit Body Smoothing")]
    [Tooltip("How long the slower yaw/roll recovery lasts after releasing drift.")]
    public float driftExitBodyDuration = 0.45f;

    [Tooltip("Sharpness used for yaw and roll while the exit recovery is active. " +
             "Lower = smoother transition back to center.")]
    public float driftExitBodySharpness = 3.5f;

    [Header("Wheels")]
    public Transform frontLeftWheel;
    public Transform frontRightWheel;
    public Transform rearLeftWheel;
    public Transform rearRightWheel;

    public float maxFrontWheelSteerAngle = 28f;
    public float wheelSpinMultiplier = 1f;
    public float wheelVisualRadius = 0.34f;
    public float wheelSteerSharpness = 14f;

    private float wheelSpinAngle;
    private float currentWheelSteerAngle;
    private float currentBodyYaw;
    private float currentBodyRoll;
    private float currentBodyPitch;
    private Quaternion bodyInitialLocalRotation;

    // Drift exit smoothing state
    private bool wasDrifting;
    private float driftExitBodyTimer;

    private void Awake()
    {
        if (bodyMeshRoot == null)
            bodyMeshRoot = transform;

        bodyInitialLocalRotation = bodyMeshRoot.localRotation;
    }

    private void LateUpdate()
    {
        if (car == null || carRb == null)
            return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        UpdateWheelSteer(dt);
        UpdateWheelSpin(dt);
        UpdateBodyVisuals(dt);
    }

    private void UpdateWheelSteer(float dt)
    {
        float targetSteer;

        if (car.IsDrifting && car.DriftDirection != 0)
        {
            float lockedVisualSteer = Mathf.Lerp(0.2f, 0.75f, car.CurrentDriftCarve01);
            targetSteer = car.DriftDirection * lockedVisualSteer * maxFrontWheelSteerAngle;
        }
        else
        {
            targetSteer = (car.CurrentVisualSteerAngle / Mathf.Max(0.001f, car.maxVisualSteerAngle)) * maxFrontWheelSteerAngle;
        }

        currentWheelSteerAngle = Mathf.Lerp(
            currentWheelSteerAngle,
            targetSteer,
            1f - Mathf.Exp(-wheelSteerSharpness * dt)
        );
    }

    private void UpdateWheelSpin(float dt)
    {
        float speed = carRb.linearVelocity.magnitude;
        float circumference = 2f * Mathf.PI * Mathf.Max(0.01f, wheelVisualRadius);
        float revPerSecond = speed / circumference;
        float degPerSecond = revPerSecond * 360f * wheelSpinMultiplier;

        wheelSpinAngle += degPerSecond * dt;
        if (wheelSpinAngle > 360f)
            wheelSpinAngle -= 360f;

        ApplyWheelRotation(frontLeftWheel, currentWheelSteerAngle, wheelSpinAngle);
        ApplyWheelRotation(frontRightWheel, currentWheelSteerAngle, wheelSpinAngle);
        ApplyWheelRotation(rearLeftWheel, 0f, wheelSpinAngle);
        ApplyWheelRotation(rearRightWheel, 0f, wheelSpinAngle);
    }

    private void UpdateBodyVisuals(float dt)
    {
        float throttle = car.CurrentInput.throttle;
        float brake = car.CurrentInput.brake;

        bool nowDrifting = car.IsDrifting && car.DriftDirection != 0;

        // Detect the frame drift is released and start the smoothing window.
        if (wasDrifting && !nowDrifting)
        {
            driftExitBodyTimer = driftExitBodyDuration;
            cachedExitBodyYaw = currentBodyYaw;
            cachedExitSlipAbs = Mathf.Abs(car.DriftSlipAngle);
        }

        wasDrifting = nowDrifting;

        if (driftExitBodyTimer > 0f)
            driftExitBodyTimer = Mathf.Max(0f, driftExitBodyTimer - dt);

        float targetYaw;
        float targetRoll;
        float targetPitch = 0f;

        if (nowDrifting)
        {
            float carve01 = car.CurrentDriftCarve01;

            float builtYaw = Mathf.Lerp(bodyYawDriftMin, bodyYawDriftMax, carve01);
            float slipYaw = car.DriftSlipAngle * driftVisualSlipYawScale;
            targetYaw = car.DriftDirection * builtYaw + slipYaw;
            targetYaw = Mathf.Clamp(targetYaw, -maxVisualDriftYaw, maxVisualDriftYaw);

            float driftRoll = Mathf.Lerp(driftBodyRollMin, driftBodyRollMax, carve01);
            targetRoll = -car.DriftDirection * driftRoll;

            targetPitch -= driftBodyPitchAmount * Mathf.Lerp(0.35f, 1f, carve01);
        }
        else
        {
            float steer01 = car.maxVisualSteerAngle > 0.001f
                ? Mathf.Clamp(car.CurrentVisualSteerAngle / car.maxVisualSteerAngle, -1f, 1f)
                : 0f;

            float normalYaw = steer01 * bodyYawNormal;
            float normalRoll = -steer01 * bodyRollAmount;

            if (driftExitBodyTimer > 0f)
            {
                float timer01 = driftExitBodyDuration > 0.0001f
                    ? Mathf.Clamp01(driftExitBodyTimer / driftExitBodyDuration)
                    : 0f;

                float slip01 = Mathf.InverseLerp(
                    driftVisualYawExitMinSlip,
                    driftVisualYawExitMaxSlip,
                    cachedExitSlipAbs
                );

                float holdStrength = slip01 * driftVisualYawExitInfluence;

                // Wide exits keep more of the locked body yaw.
                // Shallow exits fall back to normal steering much sooner.
                targetYaw = Mathf.Lerp(normalYaw, cachedExitBodyYaw, holdStrength * timer01);

                // Roll can also fade out more gently, but less aggressively than yaw.
                targetRoll = Mathf.Lerp(normalRoll, currentBodyRoll, holdStrength * timer01 * 0.5f);
            }
            else
            {
                targetYaw = normalYaw;
                targetRoll = normalRoll;
            }
        }

        if (throttle > 0.01f)
            targetPitch -= throttle * bodyPitchAccel;

        if (brake > 0.01f)
            targetPitch += brake * bodyPitchBrake;

        // Yaw and roll use a gentler sharpness right after drift ends so the body
        // eases back to center rather than snapping. Pitch always uses full sharpness
        // since it's driven by throttle/brake and doesn't have the same jump issue.
        float yawRollSharpness = (driftExitBodyTimer > 0f)
            ? driftExitBodySharpness
            : bodySharpness;

        currentBodyYaw = Mathf.Lerp(
            currentBodyYaw,
            targetYaw,
            1f - Mathf.Exp(-yawRollSharpness * dt)
        );

        currentBodyRoll = Mathf.Lerp(
            currentBodyRoll,
            targetRoll,
            1f - Mathf.Exp(-yawRollSharpness * dt)
        );

        currentBodyPitch = Mathf.Lerp(
            currentBodyPitch,
            targetPitch,
            1f - Mathf.Exp(-bodySharpness * dt)
        );

        Quaternion targetLocalRot =
            bodyInitialLocalRotation *
            Quaternion.Euler(currentBodyPitch, currentBodyYaw, currentBodyRoll);

        bodyMeshRoot.localRotation = Quaternion.Slerp(
            bodyMeshRoot.localRotation,
            targetLocalRot,
            1f - Mathf.Exp(-bodySharpness * dt)
        );
    }

    private void ApplyWheelRotation(Transform wheel, float steerAngle, float spinAngle)
    {
        if (wheel == null)
            return;

        wheel.localRotation = Quaternion.Euler(spinAngle, steerAngle, 0f);
    }
}