using UnityEngine;

public class AIArcadeCarController : ArcadeCarControllerBase
{
    [Header("Ghost Reference Learning")]
    public bool useGhostReference = true;
    public GhostReferenceDatabase ghostReferenceDatabase;

    [Range(0f, 1f)] public float ghostSteerBlend = 0.35f;
    [Range(0f, 1f)] public float ghostThrottleBlend = 0.20f;
    [Range(0f, 1f)] public float ghostLineOffsetBlend = 0.35f;

    public float ghostDriftCornerAngleThreshold = 12f;
    public float ghostBoostCornerAngleMax = 8f;

    [SerializeField] private bool debugUsingGhostReference;
    [SerializeField] private float debugGhostSteer;
    [SerializeField] private float debugGhostThrottle;
    [SerializeField] private bool debugGhostDrift;
    [SerializeField] private bool debugGhostBoost;
    [SerializeField] private float debugGhostOffset;

    [Header("AI Forward-Only Wall Recovery")]
    public bool useForwardOnlyWallRecovery = true;
    [Tooltip("Full throttle on recovery — car must be able to break friction off the wall immediately.")]
    public float wallRecoveryForwardThrottle = 1.0f;
    public float wallRecoveryReleaseSpeed = 10f;
    public float wallRecoveryMinDuration = 0.25f;
    [Tooltip("Hard cap so a prolonged wall contact never freezes the car indefinitely.")]
    public float wallRecoveryMaxDuration = 1.5f;
    public float wallRecoveryCenteringSteerWeight = 0.85f;
    public float wallRecoveryTrackAlignSteerWeight = 0.70f;

    [SerializeField] private bool debugForwardOnlyRecoveryActive;
    private float aiWallRecoveryOverrideTimer;
    private bool wasWallRecoveringLastFrame;

    [Header("AI Wall Recovery")]
    public bool preventReverseAfterWallHit = true;
    public float wallRecoveryMinSpeedToResumeNormal = 8f;
    public float wallRecoverySteerToCenterStrength = 0.85f;
    public float wallRecoverySteerToTrackStrength = 0.65f;

    [Header("Race State")]
    public bool canDrive = true;

    [Header("AI Pathing")]
    public float baseLookAheadDistance = 14f;
    public float lookAheadBySpeed = 0.34f;
    public float extraLookAheadAtHighSpeed = 8f;
    public float highSpeedLookAheadStart = 20f;
    public float steerResponse = 9f;
    public float pathPointSpacing = 5f;

    [Header("Future Corner Preview")]
    public int futureSampleCount = 6;
    public int futureSampleStepSpacing = 3;

    [Header("AI Racing Line")]
    public float preCornerOutsideBias = 0.85f;
    public float apexInsideBias = 0.82f;
    public float exitOutsideBias = 0.45f;
    public float lineBlendSpeed = 4.5f;
    public float widthSafetyMargin = 1.8f;

    [Header("Center Bias")]
    public float straightCenteringStrength = 5.5f;
    public float straightCenterMaxCornerAngle = 10f;
    public float exitCenterRecoverStrength = 4.5f;
    public float exitRecenteringAngle = 8f;

    [Header("AI Drift Assist")]
    public float aiMinDriftSteer = 0.45f;
    public float aiStrongDriftSteer = 0.90f;
    public float aiDriftHoldTime = 0.42f;
    public float aiDriftStartAngle = 12f;
    public float aiVeryTightCornerStartAngle = 10f;
    public float aiDriftStopAngle = 7f;
    public float aiDriftMinCornerSignificance = 0.12f;
    public bool forceThrottleWhileDrifting = true;

    [Header("AI Early Drift Timing")]
    public float earlyDriftLookaheadAngle = 9f;
    public float earlyDriftStrongAngle = 16f;
    public float earlyDriftSteerThreshold = 0.06f;
    public float earlyDriftExtraHoldTime = 0.20f;

    [Header("Tight Corner Drift")]
    public float tightCornerAngle = 30f;
    public float veryTightCornerAngle = 45f;
    public float tightCornerDriftSteerMultiplier = 1.12f;
    public float veryTightCornerDriftSteerMultiplier = 1.22f;
    public float tightCornerHoldBias = 0.10f;

    [Header("Target Drift Angle")]
    public float mildCornerAngle = 12f;
    public float mediumCornerAngle = 25f;
    public float sharpCornerAngle = 45f;

    public float mildTargetDriftAngle = 7f;
    public float mediumTargetDriftAngle = 13f;
    public float sharpTargetDriftAngle = 20f;

    [Tooltip("How strongly the AI corrects toward its desired drift angle.")]
    public float driftAngleCorrectionStrength = 0.03f;

    [Tooltip("Maximum correction added or removed from drift commit.")]
    public float maxDriftAngleCorrection = 0.18f;

    [Header("Drift Wall Safety")]
    [Tooltip("How much to reduce drift aggression when outer wall risk is high.")]
    public float minDriftCommitAtHighRisk = 0.55f;

    [Tooltip("How strongly desired line is pulled back toward center when outer wall risk rises.")]
    public float driftWallInwardOffsetStrength = 0.85f;

    [Tooltip("Risk value at which outer wall correction begins.")]
    public float driftOuterWallRiskStart = 0.20f;

    [Tooltip("Risk value at which outer wall correction reaches max.")]
    public float driftOuterWallRiskEnd = 0.90f;

    [Header("AI Speed Policy")]
    [Tooltip("If true, AI stays full throttle and avoids walls by line/steer, not braking.")]
    public bool preferFullSpeedCornering = true;

    [Header("AI Drift Boost")]
    public bool useDriftBoost = true;
    public int minDriftBoostStageToUse = 1;
    public int preferredDriftBoostStage = 2;
    public float driftBoostMinForwardDot = 0.86f;
    public float driftBoostExitAngle = 16f;
    public bool allowMidDriftBoost = true;
    public float boostTapCooldown = 0.35f;
    public float driftBoostWallBlockDistance = 7f;

    [Header("AI Straight Boost")]
    public bool useBoostOnStraights = true;
    public float straightBoostMaxAngle = 6f;
    public float straightBoostMaxSteer = 0.10f;
    public float minBoostForwardDot = 0.93f;

    [Header("AI Safety")]
    public float wallDetectDistance = 8f;
    public float wallSideProbeDistance = 5.5f;
    public float wallProbeSideOffset = 1.1f;
    public float wallAvoidSteerStrength = 0.9f;
    public float stuckSpeedThreshold = 3f;
    public float stuckTimeThreshold = 1.1f;
    public float facingBadThreshold = 0.15f;

    [Header("Predictive Wall Avoidance")]
    public float predictionTimeShort = 0.30f;
    public float predictionTimeMedium = 0.60f;
    public float predictionTimeLong = 0.90f;
    public float futureWallAvoidStrength = 0.80f;
    public float futureWallAvoidCenterBlend = 0.35f;
    public float driftBlockPredictedRisk = 0.82f;
    public float driftCommitRiskReduction = 0.35f;

    [Header("Player Reference Learning")]
    public bool usePlayerReference = true;
    public PlayerReferenceDatabase playerReferenceDatabase;

    [Range(0f, 1f)] public float referenceSteerBlend = 0.35f;
    [Range(0f, 1f)] public float referenceThrottleBlend = 0.20f;
    [Range(0f, 1f)] public float referenceLineOffsetBlend = 0.35f;

    public float referenceDriftCornerAngleThreshold = 12f;
    public float referenceBoostCornerAngleMax = 8f;

    [Header("Debug")]
    [SerializeField] private float debugCurrentCornerAngle;
    [SerializeField] private float debugSignedCorner;
    [SerializeField] private float debugCornerSignificance;
    [SerializeField] private float debugFarCornerAngle;
    [SerializeField] private float debugFarSignedCorner;
    [SerializeField] private float debugDesiredOffset;
    [SerializeField] private bool debugWallFront;
    [SerializeField] private bool debugWallLeft;
    [SerializeField] private bool debugWallRight;
    [SerializeField] private bool debugTightCorner;
    [SerializeField] private bool debugVeryTightCorner;
    [SerializeField] private bool debugQueuedDriftBoost;
    [SerializeField] private bool debugQueuedStraightBoost;
    [SerializeField] private bool debugEarlyCornerDetected;
    [SerializeField] private bool debugStrongEarlyCornerDetected;
    [SerializeField] private float debugPredictedSteerShort;
    [SerializeField] private float debugPredictedSteerMedium;
    [SerializeField] private float debugPredictedSteerLong;
    [SerializeField] private float debugPredictedRiskAbs;
    [SerializeField] private bool debugDriftBlockedByPrediction;

    [SerializeField] private bool debugUsingReference;
    [SerializeField] private float debugReferenceSteer;
    [SerializeField] private float debugReferenceThrottle;
    [SerializeField] private bool debugReferenceDrift;
    [SerializeField] private bool debugReferenceBoost;
    [SerializeField] private float debugReferenceOffset;

    [SerializeField] private float debugTargetDriftAngle;
    [SerializeField] private float debugCurrentDriftAngle;
    [SerializeField] private float debugDriftAngleError;
    [SerializeField] private float debugOuterWallRisk;
    [SerializeField] private float debugCenterBiasWeight;

    private float smoothedSteer;
    private bool driftLatched;
    private float driftHoldTimer;
    private float stuckTimer;
    private float desiredLineOffset;

    private float boostTapCooldownTimer;
    private bool boostPressedLastFrameByAI;

    private static ArcadeCarInput SafeInput(ArcadeCarInput input)
    {
        input.brake = 0f;
        return input;
    }

    public void ResetAITransientState()
    {
        aiWallRecoveryOverrideTimer = 0f;
        wasWallRecoveringLastFrame = false;

        smoothedSteer = 0f;
        driftLatched = false;
        driftHoldTimer = 0f;
        stuckTimer = 0f;
        desiredLineOffset = 0f;

        boostTapCooldownTimer = 0f;
        boostPressedLastFrameByAI = false;

        debugTargetDriftAngle = 0f;
        debugCurrentDriftAngle = 0f;
        debugDriftAngleError = 0f;
        debugOuterWallRisk = 0f;
        debugCenterBiasWeight = 0f;
    }

    protected override ArcadeCarInput GetInput()
    {
        ArcadeCarInput input = new ArcadeCarInput();

        if (!canDrive)
        {
            input.throttle = 0f;
            input.brake = 0f;
            input.steer = 0f;
            input.drift = false;
            input.boost = false;
            input.trick = false;
            return input;
        }

        if (track == null || track.Samples == null || track.Samples.Count == 0)
            return SafeInput(input);

        if (boostTapCooldownTimer > 0f)
            boostTapCooldownTimer -= Time.deltaTime;

        debugQueuedDriftBoost = false;
        debugQueuedStraightBoost = false;
        debugEarlyCornerDetected = false;
        debugStrongEarlyCornerDetected = false;
        debugDriftBlockedByPrediction = false;
        debugTargetDriftAngle = 0f;
        debugCurrentDriftAngle = 0f;
        debugDriftAngleError = 0f;
        debugOuterWallRisk = 0f;
        debugCenterBiasWeight = 0f;

        int nearest = track.GetClosestSampleIndex(transform.position);

        GhostReferenceDatabase.GhostFrame ghostFrame = null;
        bool hasGhostReference =
            useGhostReference &&
            ghostReferenceDatabase != null &&
            ghostReferenceDatabase.TryGetNearestFrame(nearest, out ghostFrame);

        debugUsingGhostReference = hasGhostReference;

        if (hasGhostReference)
        {
            debugGhostSteer = ghostFrame.steer;
            debugGhostThrottle = ghostFrame.throttle;
            debugGhostDrift = ghostFrame.drift;
            debugGhostBoost = ghostFrame.boost;
            debugGhostOffset = ghostFrame.trackOffset;
        }
        else
        {
            debugGhostSteer = 0f;
            debugGhostThrottle = 0f;
            debugGhostDrift = false;
            debugGhostBoost = false;
            debugGhostOffset = 0f;
        }

        var nearSample = track.GetSample(nearest);

        PlayerReferenceDatabase.Frame referenceFrame = null;
        bool hasReference =
            usePlayerReference &&
            playerReferenceDatabase != null &&
            playerReferenceDatabase.TryGetNearestFrame(nearest, out referenceFrame);

        debugUsingReference = hasReference;

        if (hasReference)
        {
            debugReferenceSteer = referenceFrame.steer;
            debugReferenceThrottle = referenceFrame.throttle;
            debugReferenceDrift = referenceFrame.drift;
            debugReferenceBoost = referenceFrame.boost;
            debugReferenceOffset = referenceFrame.trackOffset;
        }
        else
        {
            debugReferenceSteer = 0f;
            debugReferenceThrottle = 0f;
            debugReferenceDrift = false;
            debugReferenceBoost = false;
            debugReferenceOffset = 0f;
        }

        Vector3 upAxis = IsGrounded ? groundHit.normal : Vector3.up;

        float speed01 = Mathf.InverseLerp(highSpeedLookAheadStart, baseMaxSpeed, CurrentSpeed);
        float dynamicLookAhead =
            baseLookAheadDistance +
            CurrentSpeed * lookAheadBySpeed +
            speed01 * extraLookAheadAtHighSpeed;

        int lookAheadSteps = Mathf.Max(2, Mathf.RoundToInt(dynamicLookAhead / Mathf.Max(0.5f, pathPointSpacing)));

        Vector3 nearForward = Vector3.ProjectOnPlane(nearSample.forward, upAxis).normalized;
        if (nearForward.sqrMagnitude < 0.0001f)
            nearForward = Vector3.ProjectOnPlane(transform.forward, upAxis).normalized;

        float strongestSignedCorner = 0f;
        float strongestAbsCorner = 0f;
        float farSignedCorner = 0f;
        float farAbsCorner = 0f;

        for (int i = 0; i < futureSampleCount; i++)
        {
            int sampleIndex = nearest + lookAheadSteps + i * futureSampleStepSpacing;
            var futureSample = track.GetSample(sampleIndex);

            Vector3 futureForward = Vector3.ProjectOnPlane(futureSample.forward, upAxis).normalized;
            if (futureForward.sqrMagnitude < 0.0001f)
                continue;

            float signedAngle = Vector3.SignedAngle(nearForward, futureForward, upAxis);
            float absAngle = Mathf.Abs(signedAngle);

            if (absAngle > strongestAbsCorner)
            {
                strongestAbsCorner = absAngle;
                strongestSignedCorner = signedAngle;
            }

            if (i >= futureSampleCount / 2 && absAngle > farAbsCorner)
            {
                farAbsCorner = absAngle;
                farSignedCorner = signedAngle;
            }
        }

        float currentCornerAngle = strongestAbsCorner;
        float cornerSign = Mathf.Sign(strongestSignedCorner);
        float cornerSignificance = Mathf.Clamp01(currentCornerAngle / 35f);
        float farCornerAngle = farAbsCorner;
        float farCornerSign = Mathf.Sign(farSignedCorner);

        debugCurrentCornerAngle = currentCornerAngle;
        debugSignedCorner = strongestSignedCorner;
        debugCornerSignificance = cornerSignificance;
        debugFarCornerAngle = farCornerAngle;
        debugFarSignedCorner = farSignedCorner;

        bool tightCorner = currentCornerAngle >= tightCornerAngle;
        bool veryTightCorner = currentCornerAngle >= veryTightCornerAngle;

        debugTightCorner = tightCorner;
        debugVeryTightCorner = veryTightCorner;

        bool hasTrackAssist = track.TryGetTrackAssistData(
            transform.position,
            out Vector3 trackCenter,
            out Vector3 trackForward,
            out Vector3 trackRight,
            out Vector3 trackUp,
            out float halfWidth
        );

        trackForward = Vector3.ProjectOnPlane(trackForward, upAxis).normalized;
        trackRight = Vector3.ProjectOnPlane(trackRight, upAxis).normalized;

        if (!hasTrackAssist || trackForward.sqrMagnitude < 0.0001f || trackRight.sqrMagnitude < 0.0001f)
        {
            trackForward = nearForward;
            trackRight = Vector3.Cross(upAxis, trackForward).normalized;
            trackCenter = nearSample.position;
            halfWidth = 5f;
        }

        Vector3 toCenter = trackCenter - transform.position;
        float currentOffset = Vector3.Dot(toCenter, trackRight);

        float usableHalfWidth = Mathf.Max(0.5f, halfWidth - widthSafetyMargin);

        float cornerOffsetTarget = 0f;
        if (cornerSignificance > 0.05f && Mathf.Abs(cornerSign) > 0.001f)
        {
            float outside = -cornerSign * usableHalfWidth * preCornerOutsideBias;
            float apex = cornerSign * usableHalfWidth * apexInsideBias;
            float exit = -cornerSign * usableHalfWidth * exitOutsideBias;

            float facingTrack = Vector3.Dot(
                Vector3.ProjectOnPlane(transform.forward, upAxis).normalized,
                nearForward
            );

            bool onExitPhase = facingTrack < 0.92f && IsDrifting;

            if (onExitPhase)
                cornerOffsetTarget = Mathf.Lerp(apex, exit, 0.55f);
            else
                cornerOffsetTarget = Mathf.Lerp(outside, apex, Mathf.Clamp01(cornerSignificance * 1.15f));
        }

        float centerBiasWeight = 1f - Mathf.InverseLerp(0f, straightCenterMaxCornerAngle, farCornerAngle);
        debugCenterBiasWeight = centerBiasWeight;

        float desiredOffsetTarget = Mathf.Lerp(cornerOffsetTarget, 0f, centerBiasWeight);

        if (farCornerAngle <= exitRecenteringAngle)
        {
            desiredOffsetTarget = Mathf.Lerp(
                desiredOffsetTarget,
                0f,
                1f - Mathf.Exp(-exitCenterRecoverStrength * Time.deltaTime)
            );
        }

        if (hasReference)
        {
            desiredOffsetTarget = Mathf.Lerp(
                desiredOffsetTarget,
                referenceFrame.trackOffset,
                referenceLineOffsetBlend
            );
        }

        if (hasGhostReference)
        {
            desiredOffsetTarget = Mathf.Lerp(
                desiredOffsetTarget,
                ghostFrame.trackOffset,
                ghostLineOffsetBlend
            );
        }

        float straightCenterAlpha = centerBiasWeight * (1f - Mathf.Exp(-straightCenteringStrength * Time.deltaTime));
        desiredOffsetTarget = Mathf.Lerp(desiredOffsetTarget, 0f, straightCenterAlpha);

        desiredLineOffset = Mathf.Lerp(
            desiredLineOffset,
            desiredOffsetTarget,
            1f - Mathf.Exp(-lineBlendSpeed * Time.deltaTime)
        );

        debugDesiredOffset = desiredLineOffset;

        Vector3 desiredWorldPoint =
            trackCenter +
            trackRight * desiredLineOffset +
            trackForward * dynamicLookAhead;

        Vector3 desiredLocal = transform.InverseTransformPoint(desiredWorldPoint);

        float pathSteer = Mathf.Clamp(
            desiredLocal.x / Mathf.Max(0.001f, desiredLocal.magnitude),
            -1f, 1f
        );

        float alignmentSteer = Mathf.Clamp(Vector3.Dot(transform.right, nearForward), -1f, 1f);

        float rawSteer = Mathf.Clamp(
            pathSteer * 0.80f + alignmentSteer * 0.20f,
            -1f, 1f
        );

        if (hasReference)
            rawSteer = Mathf.Lerp(rawSteer, referenceFrame.steer, referenceSteerBlend);

        if (hasGhostReference)
            rawSteer = Mathf.Lerp(rawSteer, ghostFrame.steer, ghostSteerBlend);

        Vector3 rayOrigin = transform.position + transform.up * 0.5f;

        bool wallFront = Physics.Raycast(
            rayOrigin,
            transform.forward,
            wallDetectDistance,
            wallLayerMask
        );

        bool wallLeft = Physics.Raycast(
            rayOrigin - transform.right * wallProbeSideOffset,
            (transform.forward - transform.right * 0.35f).normalized,
            wallSideProbeDistance,
            wallLayerMask
        );

        bool wallRight = Physics.Raycast(
            rayOrigin + transform.right * wallProbeSideOffset,
            (transform.forward + transform.right * 0.35f).normalized,
            wallSideProbeDistance,
            wallLayerMask
        );

        debugWallFront = wallFront;
        debugWallLeft = wallLeft;
        debugWallRight = wallRight;

        float wallAvoid = 0f;

        if (wallLeft) wallAvoid += wallAvoidSteerStrength;
        if (wallRight) wallAvoid -= wallAvoidSteerStrength;

        if (wallFront)
        {
            float sideBias = Mathf.Clamp(-currentOffset / Mathf.Max(1f, usableHalfWidth), -1f, 1f);
            wallAvoid += sideBias * wallAvoidSteerStrength;
        }

        rawSteer = Mathf.Clamp(rawSteer + wallAvoid, -1f, 1f);

        float predictedSteerShort = ComputePredictedTrackRiskSteer(predictionTimeShort, upAxis);
        float predictedSteerMedium = ComputePredictedTrackRiskSteer(predictionTimeMedium, upAxis);
        float predictedSteerLong = ComputePredictedTrackRiskSteer(predictionTimeLong, upAxis);

        debugPredictedSteerShort = predictedSteerShort;
        debugPredictedSteerMedium = predictedSteerMedium;
        debugPredictedSteerLong = predictedSteerLong;

        float futureWallAvoidSteer =
            -(predictedSteerShort * 0.5f + predictedSteerMedium * 0.8f + predictedSteerLong * 1.0f);

        float predictedRiskAbs = Mathf.Max(
            Mathf.Abs(predictedSteerShort),
            Mathf.Max(Mathf.Abs(predictedSteerMedium), Mathf.Abs(predictedSteerLong))
        );

        debugPredictedRiskAbs = predictedRiskAbs;

        rawSteer = Mathf.Clamp(rawSteer + futureWallAvoidSteer * futureWallAvoidStrength, -1f, 1f);

        smoothedSteer = Mathf.Lerp(
            smoothedSteer,
            rawSteer,
            1f - Mathf.Exp(-steerResponse * Time.deltaTime)
        );

        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, upAxis).normalized;
        float forwardDot = Vector3.Dot(flatForward, nearForward);
        bool facingBadly = forwardDot < facingBadThreshold;

        float throttle = 1f;

        if (hasReference)
            throttle = Mathf.Lerp(throttle, Mathf.Clamp01(referenceFrame.throttle), referenceThrottleBlend);

        if (hasGhostReference)
            throttle = Mathf.Lerp(throttle, Mathf.Clamp01(ghostFrame.throttle), ghostThrottleBlend);

        throttle = Mathf.Clamp01(throttle);

        if (CurrentSpeed < stuckSpeedThreshold)
            stuckTimer += Time.deltaTime;
        else
            stuckTimer = 0f;

        bool isStuck = stuckTimer > stuckTimeThreshold;

        if (isStuck)
        {
            driftLatched = false;
            throttle = 1f;

            float recoverySteer = Mathf.Sign(Vector3.Dot(transform.right, nearForward));
            if (Mathf.Abs(recoverySteer) < 0.001f)
                recoverySteer = -Mathf.Sign(currentOffset);

            smoothedSteer = recoverySteer;
        }

        bool wallDanger = wallFront || wallLeft || wallRight;
        bool driftBlockedByPrediction = predictedRiskAbs > driftBlockPredictedRisk;
        debugDriftBlockedByPrediction = driftBlockedByPrediction;

        bool canDrift =
            IsGrounded &&
            CurrentSpeed >= driftMinSpeed &&
            !facingBadly &&
            !wallDanger &&
            !driftBlockedByPrediction &&
            cornerSignificance >= aiDriftMinCornerSignificance;

        float driftStartAngleUsed = veryTightCorner ? aiVeryTightCornerStartAngle : aiDriftStartAngle;

        bool earlyCornerDetected =
            farCornerAngle >= earlyDriftLookaheadAngle &&
            Mathf.Abs(farCornerSign) > 0.01f;

        bool strongEarlyCornerDetected =
            farCornerAngle >= earlyDriftStrongAngle &&
            Mathf.Abs(farCornerSign) > 0.01f;

        debugEarlyCornerDetected = earlyCornerDetected;
        debugStrongEarlyCornerDetected = strongEarlyCornerDetected;

        bool playerSuggestsDrift =
            hasReference &&
            referenceFrame.drift &&
            referenceFrame.cornerAngle >= referenceDriftCornerAngleThreshold;

        bool ghostSuggestsDrift =
            hasGhostReference &&
            ghostFrame.drift &&
            ghostFrame.cornerAngle >= ghostDriftCornerAngleThreshold;

        bool shouldStartDrift =
            canDrift &&
            (
                currentCornerAngle >= driftStartAngleUsed ||
                (earlyCornerDetected && Mathf.Abs(smoothedSteer) >= earlyDriftSteerThreshold) ||
                playerSuggestsDrift ||
                ghostSuggestsDrift
            );

        bool shouldStopDrift =
            !canDrift ||
            currentCornerAngle <= aiDriftStopAngle;

        if (!driftLatched && shouldStartDrift)
        {
            driftLatched = true;
            driftHoldTimer = aiDriftHoldTime + (strongEarlyCornerDetected ? earlyDriftExtraHoldTime : 0f);
        }
        else if (driftLatched)
        {
            if (driftHoldTimer > 0f)
                driftHoldTimer -= Time.deltaTime;

            if (shouldStopDrift && driftHoldTimer <= 0f)
                driftLatched = false;
        }

        bool aiWantsDrift = driftLatched;

        float centerRecoverySteer = Mathf.Clamp(-currentOffset / Mathf.Max(1f, usableHalfWidth), -1f, 1f);

        if (predictedRiskAbs > 0.01f)
        {
            smoothedSteer = Mathf.Lerp(
                smoothedSteer,
                centerRecoverySteer,
                predictedRiskAbs * futureWallAvoidCenterBlend
            );
        }

        if (aiWantsDrift)
        {
            float driftDirectionSign = Mathf.Abs(farCornerSign) > 0.01f ? farCornerSign : cornerSign;
            if (Mathf.Abs(driftDirectionSign) < 0.001f)
                driftDirectionSign = Mathf.Sign(smoothedSteer);

            float previewAngleForCommit = Mathf.Max(currentCornerAngle, farCornerAngle);

            float driftCommit = Mathf.Lerp(
                aiMinDriftSteer,
                aiStrongDriftSteer,
                Mathf.InverseLerp(10f, 70f, previewAngleForCommit)
            );

            if (previewAngleForCommit >= veryTightCornerAngle)
                driftCommit *= veryTightCornerDriftSteerMultiplier;
            else if (previewAngleForCommit >= tightCornerAngle)
                driftCommit *= tightCornerDriftSteerMultiplier;

            bool preEntryPhase = farCornerAngle > currentCornerAngle;
            if (preEntryPhase)
                driftCommit = Mathf.Min(1f, driftCommit + tightCornerHoldBias);

            if (Mathf.Sign(currentOffset) != Mathf.Sign(driftDirectionSign))
                driftCommit = Mathf.Min(1f, driftCommit + 0.08f);

            float targetDriftAngle = GetTargetDriftAngle(previewAngleForCommit);
            float currentDriftAngle = EstimateCurrentDriftAngle(upAxis);
            float driftAngleError = targetDriftAngle - currentDriftAngle;

            debugTargetDriftAngle = targetDriftAngle;
            debugCurrentDriftAngle = currentDriftAngle;
            debugDriftAngleError = driftAngleError;

            float driftAngleCorrection = Mathf.Clamp(
                driftAngleError * driftAngleCorrectionStrength,
                -maxDriftAngleCorrection,
                maxDriftAngleCorrection
            );

            driftCommit += driftAngleCorrection;

            float outerWallRisk = 0f;
            if (driftDirectionSign > 0f)
            {
                float immediate = wallRight ? 1f : 0f;
                float predictive = Mathf.Clamp01(predictedSteerLong);
                outerWallRisk = Mathf.Max(immediate, predictive);
            }
            else if (driftDirectionSign < 0f)
            {
                float immediate = wallLeft ? 1f : 0f;
                float predictive = Mathf.Clamp01(-predictedSteerLong);
                outerWallRisk = Mathf.Max(immediate, predictive);
            }

            outerWallRisk = Mathf.InverseLerp(driftOuterWallRiskStart, driftOuterWallRiskEnd, outerWallRisk);
            debugOuterWallRisk = outerWallRisk;

            if (outerWallRisk > 0f)
            {
                driftCommit *= Mathf.Lerp(1f, minDriftCommitAtHighRisk, outerWallRisk);

                float inwardOffsetTarget = Mathf.Lerp(desiredLineOffset, 0f, outerWallRisk * driftWallInwardOffsetStrength);
                desiredLineOffset = Mathf.Lerp(
                    desiredLineOffset,
                    inwardOffsetTarget,
                    1f - Mathf.Exp(-lineBlendSpeed * Time.deltaTime)
                );

                if (!forceThrottleWhileDrifting)
                    throttle = Mathf.Lerp(throttle, 0.85f, outerWallRisk * 0.65f);
            }

            driftCommit *= Mathf.Lerp(1f, 1f - driftCommitRiskReduction, predictedRiskAbs);
            driftCommit = Mathf.Clamp01(driftCommit);

            float forcedDriftSteer = driftDirectionSign * driftCommit;

            if (Mathf.Abs(smoothedSteer) < Mathf.Abs(forcedDriftSteer) ||
                Mathf.Sign(smoothedSteer) != Mathf.Sign(driftDirectionSign))
            {
                smoothedSteer = forcedDriftSteer;
            }

            smoothedSteer = Mathf.Lerp(
                smoothedSteer,
                centerRecoverySteer,
                predictedRiskAbs * (futureWallAvoidCenterBlend + 0.10f)
            );

            if (forceThrottleWhileDrifting)
                throttle = 1f;
        }

        bool boostBlockedByWall = Physics.Raycast(
            rayOrigin,
            transform.forward,
            driftBoostWallBlockDistance,
            wallLayerMask
        );

        bool canTapBoost = boostTapCooldownTimer <= 0f && !boostPressedLastFrameByAI;

        bool wantsDriftBoost = false;
        bool wantsStraightBoost = false;

        bool ghostSuggestsBoost =
            hasGhostReference &&
            ghostFrame.boost &&
            currentCornerAngle <= ghostBoostCornerAngleMax;

        if (useDriftBoost && CurrentDriftCharge > 0.01f && canTapBoost)
        {
            bool stageGoodEnough = CurrentDriftChargeStage >= minDriftBoostStageToUse;
            bool preferredStageReached = CurrentDriftChargeStage >= preferredDriftBoostStage;

            bool safeToCashOut =
                !boostBlockedByWall &&
                !wallDanger &&
                predictedRiskAbs < 0.55f &&
                forwardDot >= driftBoostMinForwardDot;

            bool atCornerExit =
                currentCornerAngle <= driftBoostExitAngle ||
                (!aiWantsDrift && CurrentDriftChargeStage >= minDriftBoostStageToUse);

            bool okayMidDrift =
                allowMidDriftBoost &&
                aiWantsDrift &&
                preferredStageReached &&
                safeToCashOut &&
                Mathf.Abs(smoothedSteer) <= 0.65f;

            bool okayOnExit =
                stageGoodEnough &&
                safeToCashOut &&
                atCornerExit;

            if (okayMidDrift || okayOnExit)
            {
                wantsDriftBoost = true;
                debugQueuedDriftBoost = true;
            }
        }

        bool playerSuggestsBoost =
            hasReference &&
            referenceFrame.boost &&
            currentCornerAngle <= referenceBoostCornerAngleMax;

        if (!wantsDriftBoost && useBoostOnStraights && canTapBoost)
        {
            bool straightSafe =
                !wallDanger &&
                predictedRiskAbs < 0.45f &&
                currentCornerAngle <= straightBoostMaxAngle &&
                Mathf.Abs(smoothedSteer) <= straightBoostMaxSteer &&
                forwardDot >= minBoostForwardDot;

            if (straightSafe || (ghostSuggestsBoost && !wallDanger) || (playerSuggestsBoost && !wallDanger))
            {
                wantsStraightBoost = true;
                debugQueuedStraightBoost = true;
            }
        }

        bool boostThisFrame = wantsDriftBoost || wantsStraightBoost;

        if (boostThisFrame)
            boostTapCooldownTimer = boostTapCooldown;

        boostPressedLastFrameByAI = boostThisFrame;

        ArcadeCarInput forcedRecoveryInput = new ArcadeCarInput();

        if (TryApplyAIForwardOnlyWallRecovery(
            ref forcedRecoveryInput,
            nearForward,
            currentOffset,
            usableHalfWidth,
            upAxis))
        {
            return SafeInput(forcedRecoveryInput);
        }

        input.throttle = Mathf.Clamp01(throttle);
        input.brake = 0f;
        input.steer = Mathf.Clamp(smoothedSteer, -1f, 1f);
        input.drift = aiWantsDrift;
        input.boost = boostThisFrame;
        input.trick = false;

        return input;
    }
    public void ApplyTuning(AIDriftTuning t)
    {
        if (t == null)
            return;

        t.ClampAndFix();

        // Pathing
        baseLookAheadDistance = t.baseLookAheadDistance;
        lookAheadBySpeed = t.lookAheadBySpeed;
        extraLookAheadAtHighSpeed = t.extraLookAheadAtHighSpeed;
        highSpeedLookAheadStart = t.highSpeedLookAheadStart;
        steerResponse = t.steerResponse;
        pathPointSpacing = t.pathPointSpacing;

        // Future corner preview
        futureSampleCount = t.futureSampleCount;
        futureSampleStepSpacing = t.futureSampleStepSpacing;

        // Racing line
        preCornerOutsideBias = t.preCornerOutsideBias;
        apexInsideBias = t.apexInsideBias;
        exitOutsideBias = t.exitOutsideBias;
        lineBlendSpeed = t.lineBlendSpeed;
        widthSafetyMargin = t.widthSafetyMargin;

        // Center bias
        straightCenteringStrength = t.straightCenteringStrength;
        straightCenterMaxCornerAngle = t.straightCenterMaxCornerAngle;
        exitCenterRecoverStrength = t.exitCenterRecoverStrength;
        exitRecenteringAngle = t.exitRecenteringAngle;

        // Drift assist
        aiMinDriftSteer = t.aiMinDriftSteer;
        aiStrongDriftSteer = t.aiStrongDriftSteer;
        aiDriftHoldTime = t.aiDriftHoldTime;
        aiDriftStartAngle = t.aiDriftStartAngle;
        aiVeryTightCornerStartAngle = t.aiVeryTightCornerStartAngle;
        aiDriftStopAngle = t.aiDriftStopAngle;
        aiDriftMinCornerSignificance = t.aiDriftMinCornerSignificance;
        forceThrottleWhileDrifting = t.forceThrottleWhileDrifting;

        // Early drift timing
        earlyDriftLookaheadAngle = t.earlyDriftLookaheadAngle;
        earlyDriftStrongAngle = t.earlyDriftStrongAngle;
        earlyDriftSteerThreshold = t.earlyDriftSteerThreshold;
        earlyDriftExtraHoldTime = t.earlyDriftExtraHoldTime;

        // Tight corner drift
        tightCornerAngle = t.tightCornerAngle;
        veryTightCornerAngle = t.veryTightCornerAngle;
        tightCornerDriftSteerMultiplier = t.tightCornerDriftSteerMultiplier;
        veryTightCornerDriftSteerMultiplier = t.veryTightCornerDriftSteerMultiplier;
        tightCornerHoldBias = t.tightCornerHoldBias;

        // Target drift angle
        mildCornerAngle = t.mildCornerAngle;
        mediumCornerAngle = t.mediumCornerAngle;
        sharpCornerAngle = t.sharpCornerAngle;

        mildTargetDriftAngle = t.mildTargetDriftAngle;
        mediumTargetDriftAngle = t.mediumTargetDriftAngle;
        sharpTargetDriftAngle = t.sharpTargetDriftAngle;

        driftAngleCorrectionStrength = t.driftAngleCorrectionStrength;
        maxDriftAngleCorrection = t.maxDriftAngleCorrection;

        // Speed policy
        preferFullSpeedCornering = t.preferFullSpeedCornering;

        // Drift boost
        useDriftBoost = t.useDriftBoost;
        minDriftBoostStageToUse = t.minDriftBoostStageToUse;
        preferredDriftBoostStage = t.preferredDriftBoostStage;
        driftBoostMinForwardDot = t.driftBoostMinForwardDot;
        driftBoostExitAngle = t.driftBoostExitAngle;
        allowMidDriftBoost = t.allowMidDriftBoost;
        boostTapCooldown = t.boostTapCooldown;
        driftBoostWallBlockDistance = t.driftBoostWallBlockDistance;

        // Straight boost
        useBoostOnStraights = t.useBoostOnStraights;
        straightBoostMaxAngle = t.straightBoostMaxAngle;
        straightBoostMaxSteer = t.straightBoostMaxSteer;
        minBoostForwardDot = t.minBoostForwardDot;

        // Safety
        wallDetectDistance = t.wallDetectDistance;
        wallSideProbeDistance = t.wallSideProbeDistance;
        wallProbeSideOffset = t.wallProbeSideOffset;
        wallAvoidSteerStrength = t.wallAvoidSteerStrength;
        stuckSpeedThreshold = t.stuckSpeedThreshold;
        stuckTimeThreshold = t.stuckTimeThreshold;
        facingBadThreshold = t.facingBadThreshold;

        // Predictive wall avoidance
        predictionTimeShort = t.predictionTimeShort;
        predictionTimeMedium = t.predictionTimeMedium;
        predictionTimeLong = t.predictionTimeLong;
        futureWallAvoidStrength = t.futureWallAvoidStrength;
        futureWallAvoidCenterBlend = t.futureWallAvoidCenterBlend;
        driftBlockPredictedRisk = t.driftBlockPredictedRisk;
        driftCommitRiskReduction = t.driftCommitRiskReduction;

        // Drift wall safety
        minDriftCommitAtHighRisk = t.minDriftCommitAtHighRisk;
        driftWallInwardOffsetStrength = t.driftWallInwardOffsetStrength;
        driftOuterWallRiskStart = t.driftOuterWallRiskStart;
        driftOuterWallRiskEnd = t.driftOuterWallRiskEnd;
    }
    private float GetTargetDriftAngle(float previewAngleForCommit)
    {
        if (previewAngleForCommit <= mildCornerAngle)
            return mildTargetDriftAngle;

        if (previewAngleForCommit >= sharpCornerAngle)
            return sharpTargetDriftAngle;

        if (previewAngleForCommit <= mediumCornerAngle)
        {
            float t = Mathf.InverseLerp(mildCornerAngle, mediumCornerAngle, previewAngleForCommit);
            return Mathf.Lerp(mildTargetDriftAngle, mediumTargetDriftAngle, t);
        }

        float t2 = Mathf.InverseLerp(mediumCornerAngle, sharpCornerAngle, previewAngleForCommit);
        return Mathf.Lerp(mediumTargetDriftAngle, sharpTargetDriftAngle, t2);
    }

    private float EstimateCurrentDriftAngle(Vector3 upAxis)
    {
        if (rb == null)
            return 0f;

        Vector3 planarVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, upAxis);
        Vector3 planarForward = Vector3.ProjectOnPlane(transform.forward, upAxis).normalized;

        if (planarVelocity.sqrMagnitude < 0.01f || planarForward.sqrMagnitude < 0.01f)
            return 0f;

        return Vector3.Angle(planarForward, planarVelocity.normalized);
    }

    private float ComputePredictedTrackRiskSteer(float predictionTime, Vector3 upAxis)
    {
        if (track == null || rb == null)
            return 0f;

        Vector3 planarVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, upAxis);
        Vector3 predictedPos = transform.position + planarVelocity * predictionTime;

        if (!track.TryGetTrackAssistData(
            predictedPos,
            out Vector3 trackCenter,
            out Vector3 trackForward,
            out Vector3 trackRight,
            out Vector3 trackUp,
            out float halfWidth))
        {
            return 0f;
        }

        trackRight = Vector3.ProjectOnPlane(trackRight, upAxis).normalized;
        if (trackRight.sqrMagnitude < 0.0001f)
            return 0f;

        Vector3 toCenter = trackCenter - predictedPos;
        float offsetToCenter = Vector3.Dot(toCenter, trackRight);

        float usableHalfWidth = Mathf.Max(0.5f, halfWidth - widthSafetyMargin);
        if (usableHalfWidth <= 0.001f)
            return 0f;

        return Mathf.Clamp(-offsetToCenter / usableHalfWidth, -1f, 1f);
    }

    private bool TryApplyAIForwardOnlyWallRecovery(
        ref ArcadeCarInput input,
        Vector3 nearForward,
        float currentOffset,
        float usableHalfWidth,
        Vector3 upAxis)
    {
        if (!useForwardOnlyWallRecovery)
        {
            debugForwardOnlyRecoveryActive = false;
            return false;
        }

        bool shouldTrigger =
            IsGrounded &&
            preventReverseAfterWallHit &&
            HasWallContactLikeState(nearForward, upAxis);

        if (shouldTrigger && !wasWallRecoveringLastFrame)
        {
            aiWallRecoveryOverrideTimer = Mathf.Max(aiWallRecoveryOverrideTimer, wallRecoveryMinDuration);
        }

        wasWallRecoveringLastFrame = shouldTrigger;

        if (aiWallRecoveryOverrideTimer > 0f)
        {
            aiWallRecoveryOverrideTimer -= Time.deltaTime;
            aiWallRecoveryOverrideTimer = Mathf.Min(aiWallRecoveryOverrideTimer, wallRecoveryMaxDuration);

            float centerSteer = Mathf.Clamp(-currentOffset / Mathf.Max(1f, usableHalfWidth), -1f, 1f);
            float alignSteer = Mathf.Clamp(Vector3.Dot(transform.right, nearForward), -1f, 1f);

            float steer = Mathf.Clamp(
                centerSteer * wallRecoveryCenteringSteerWeight +
                alignSteer * wallRecoveryTrackAlignSteerWeight,
                -1f, 1f
            );

            input.throttle = wallRecoveryForwardThrottle;
            input.brake = 0f;
            input.steer = steer;
            input.drift = false;
            input.boost = false;
            input.trick = false;

            debugForwardOnlyRecoveryActive = true;

            if (CurrentSpeed >= wallRecoveryReleaseSpeed)
            {
                aiWallRecoveryOverrideTimer = 0f;
                debugForwardOnlyRecoveryActive = false;
                return false;
            }

            return true;
        }

        debugForwardOnlyRecoveryActive = false;
        return false;
    }

    public AIDriftTuning ExportCurrentTuning()
    {
        return new AIDriftTuning
        {
            // Pathing
            baseLookAheadDistance = baseLookAheadDistance,
            lookAheadBySpeed = lookAheadBySpeed,
            extraLookAheadAtHighSpeed = extraLookAheadAtHighSpeed,
            highSpeedLookAheadStart = highSpeedLookAheadStart,
            steerResponse = steerResponse,
            pathPointSpacing = pathPointSpacing,

            // Future corner preview
            futureSampleCount = futureSampleCount,
            futureSampleStepSpacing = futureSampleStepSpacing,

            // Racing line
            preCornerOutsideBias = preCornerOutsideBias,
            apexInsideBias = apexInsideBias,
            exitOutsideBias = exitOutsideBias,
            lineBlendSpeed = lineBlendSpeed,
            widthSafetyMargin = widthSafetyMargin,

            // Center bias
            straightCenteringStrength = straightCenteringStrength,
            straightCenterMaxCornerAngle = straightCenterMaxCornerAngle,
            exitCenterRecoverStrength = exitCenterRecoverStrength,
            exitRecenteringAngle = exitRecenteringAngle,

            // Drift assist
            aiMinDriftSteer = aiMinDriftSteer,
            aiStrongDriftSteer = aiStrongDriftSteer,
            aiDriftHoldTime = aiDriftHoldTime,
            aiDriftStartAngle = aiDriftStartAngle,
            aiVeryTightCornerStartAngle = aiVeryTightCornerStartAngle,
            aiDriftStopAngle = aiDriftStopAngle,
            aiDriftMinCornerSignificance = aiDriftMinCornerSignificance,
            forceThrottleWhileDrifting = forceThrottleWhileDrifting,

            // Early drift timing
            earlyDriftLookaheadAngle = earlyDriftLookaheadAngle,
            earlyDriftStrongAngle = earlyDriftStrongAngle,
            earlyDriftSteerThreshold = earlyDriftSteerThreshold,
            earlyDriftExtraHoldTime = earlyDriftExtraHoldTime,

            // Tight corner drift
            tightCornerAngle = tightCornerAngle,
            veryTightCornerAngle = veryTightCornerAngle,
            tightCornerDriftSteerMultiplier = tightCornerDriftSteerMultiplier,
            veryTightCornerDriftSteerMultiplier = veryTightCornerDriftSteerMultiplier,
            tightCornerHoldBias = tightCornerHoldBias,

            // Target drift angle
            mildCornerAngle = mildCornerAngle,
            mediumCornerAngle = mediumCornerAngle,
            sharpCornerAngle = sharpCornerAngle,

            mildTargetDriftAngle = mildTargetDriftAngle,
            mediumTargetDriftAngle = mediumTargetDriftAngle,
            sharpTargetDriftAngle = sharpTargetDriftAngle,

            driftAngleCorrectionStrength = driftAngleCorrectionStrength,
            maxDriftAngleCorrection = maxDriftAngleCorrection,

            // Speed policy
            preferFullSpeedCornering = preferFullSpeedCornering,
            emergencyWallBrakeFactor = 0.35f,

            // Drift boost
            useDriftBoost = useDriftBoost,
            minDriftBoostStageToUse = minDriftBoostStageToUse,
            preferredDriftBoostStage = preferredDriftBoostStage,
            driftBoostMinForwardDot = driftBoostMinForwardDot,
            driftBoostExitAngle = driftBoostExitAngle,
            allowMidDriftBoost = allowMidDriftBoost,
            boostTapCooldown = boostTapCooldown,
            driftBoostWallBlockDistance = driftBoostWallBlockDistance,

            // Straight boost
            useBoostOnStraights = useBoostOnStraights,
            straightBoostMaxAngle = straightBoostMaxAngle,
            straightBoostMaxSteer = straightBoostMaxSteer,
            minBoostForwardDot = minBoostForwardDot,

            // Safety
            wallDetectDistance = wallDetectDistance,
            wallSideProbeDistance = wallSideProbeDistance,
            wallProbeSideOffset = wallProbeSideOffset,
            wallAvoidSteerStrength = wallAvoidSteerStrength,
            stuckSpeedThreshold = stuckSpeedThreshold,
            stuckTimeThreshold = stuckTimeThreshold,
            facingBadThreshold = facingBadThreshold,

            // Predictive wall avoidance
            predictionTimeShort = predictionTimeShort,
            predictionTimeMedium = predictionTimeMedium,
            predictionTimeLong = predictionTimeLong,
            futureWallAvoidStrength = futureWallAvoidStrength,
            futureWallAvoidCenterBlend = futureWallAvoidCenterBlend,
            driftBlockPredictedRisk = driftBlockPredictedRisk,
            driftCommitRiskReduction = driftCommitRiskReduction,

            // Drift wall safety
            minDriftCommitAtHighRisk = minDriftCommitAtHighRisk,
            driftWallInwardOffsetStrength = driftWallInwardOffsetStrength,
            driftOuterWallRiskStart = driftOuterWallRiskStart,
            driftOuterWallRiskEnd = driftOuterWallRiskEnd
        };
    }
    private bool HasWallContactLikeState(Vector3 nearForward, Vector3 upAxis)
    {
        if (rb == null)
            return false;

        Vector3 planarVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, upAxis);
        float speed = planarVelocity.magnitude;

        if (speed < 0.25f)
            return false;

        Vector3 velDir = planarVelocity.normalized;
        float forwardDot = Vector3.Dot(velDir, nearForward);

        return forwardDot < 0.15f && CurrentSpeed < wallRecoveryMinSpeedToResumeNormal;
    }
}