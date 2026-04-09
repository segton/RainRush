using System;
using UnityEngine;

[Serializable]
public class AIDriftTuning
{
    [Header("Pathing")]
    public float baseLookAheadDistance = 12f;
    public float lookAheadBySpeed = 0.30f;
    public float extraLookAheadAtHighSpeed = 8f;
    public float highSpeedLookAheadStart = 20f;
    public float steerResponse = 9f;
    public float pathPointSpacing = 5f;

    [Header("Future Corner Preview")]
    public int futureSampleCount = 5;
    public int futureSampleStepSpacing = 3;

    [Header("Racing Line")]
    public float preCornerOutsideBias = 0.72f;
    public float apexInsideBias = 0.88f;
    public float exitOutsideBias = 0.45f;
    public float lineBlendSpeed = 4.5f;
    public float widthSafetyMargin = 1.5f;

    [Header("Center Bias")]
    public float straightCenteringStrength = 5.5f;
    public float straightCenterMaxCornerAngle = 10f;
    public float exitCenterRecoverStrength = 4.5f;
    public float exitRecenteringAngle = 8f;

    [Header("Drift Assist")]
    public float aiMinDriftSteer = 0.50f;
    public float aiStrongDriftSteer = 0.92f;
    public float aiDriftHoldTime = 0.48f;
    public float aiDriftStartAngle = 12f;
    public float aiVeryTightCornerStartAngle = 10f;
    public float aiDriftStopAngle = 7f;
    public float aiDriftMinCornerSignificance = 0.12f;
    public bool forceThrottleWhileDrifting = true;

    [Header("Early Drift Timing")]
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

    public float driftAngleCorrectionStrength = 0.03f;
    public float maxDriftAngleCorrection = 0.18f;

    [Header("Speed Policy")]
    public bool preferFullSpeedCornering = true;
    public float emergencyWallBrakeFactor = 0.35f;

    [Header("Drift Boost")]
    public bool useDriftBoost = true;
    public int minDriftBoostStageToUse = 1;
    public int preferredDriftBoostStage = 2;
    public float driftBoostMinForwardDot = 0.86f;
    public float driftBoostExitAngle = 16f;
    public bool allowMidDriftBoost = true;
    public float boostTapCooldown = 0.35f;
    public float driftBoostWallBlockDistance = 7f;

    [Header("Straight Boost")]
    public bool useBoostOnStraights = true;
    public float straightBoostMaxAngle = 6f;
    public float straightBoostMaxSteer = 0.10f;
    public float minBoostForwardDot = 0.93f;

    [Header("Safety")]
    public float wallDetectDistance = 8f;
    public float wallSideProbeDistance = 5.5f;
    public float wallProbeSideOffset = 1.1f;
    public float wallAvoidSteerStrength = 0.90f;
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

    [Header("Drift Wall Safety")]
    public float minDriftCommitAtHighRisk = 0.55f;
    public float driftWallInwardOffsetStrength = 0.85f;
    public float driftOuterWallRiskStart = 0.20f;
    public float driftOuterWallRiskEnd = 0.90f;

    public AIDriftTuning Clone()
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
            emergencyWallBrakeFactor = emergencyWallBrakeFactor,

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
    public void ClampAndFix()
    {
        baseLookAheadDistance = Mathf.Clamp(baseLookAheadDistance, 2f, 80f);
        lookAheadBySpeed = Mathf.Clamp(lookAheadBySpeed, 0f, 2f);
        extraLookAheadAtHighSpeed = Mathf.Clamp(extraLookAheadAtHighSpeed, 0f, 40f);
        highSpeedLookAheadStart = Mathf.Clamp(highSpeedLookAheadStart, 0f, 200f);
        steerResponse = Mathf.Clamp(steerResponse, 0.1f, 40f);
        pathPointSpacing = Mathf.Clamp(pathPointSpacing, 0.25f, 25f);

        futureSampleCount = Mathf.Clamp(futureSampleCount, 1, 20);
        futureSampleStepSpacing = Mathf.Clamp(futureSampleStepSpacing, 1, 20);

        preCornerOutsideBias = Mathf.Clamp01(preCornerOutsideBias);
        apexInsideBias = Mathf.Clamp01(apexInsideBias);
        exitOutsideBias = Mathf.Clamp01(exitOutsideBias);
        lineBlendSpeed = Mathf.Clamp(lineBlendSpeed, 0.1f, 30f);
        widthSafetyMargin = Mathf.Clamp(widthSafetyMargin, 0f, 10f);

        straightCenteringStrength = Mathf.Clamp(straightCenteringStrength, 0f, 20f);
        straightCenterMaxCornerAngle = Mathf.Clamp(straightCenterMaxCornerAngle, 0f, 90f);
        exitCenterRecoverStrength = Mathf.Clamp(exitCenterRecoverStrength, 0f, 20f);
        exitRecenteringAngle = Mathf.Clamp(exitRecenteringAngle, 0f, 90f);

        aiMinDriftSteer = Mathf.Clamp01(aiMinDriftSteer);
        aiStrongDriftSteer = Mathf.Clamp01(aiStrongDriftSteer);
        aiDriftHoldTime = Mathf.Clamp(aiDriftHoldTime, 0f, 5f);
        aiDriftStartAngle = Mathf.Clamp(aiDriftStartAngle, 0f, 90f);
        aiVeryTightCornerStartAngle = Mathf.Clamp(aiVeryTightCornerStartAngle, 0f, 90f);
        aiDriftStopAngle = Mathf.Clamp(aiDriftStopAngle, 0f, 90f);
        aiDriftMinCornerSignificance = Mathf.Clamp01(aiDriftMinCornerSignificance);

        earlyDriftLookaheadAngle = Mathf.Clamp(earlyDriftLookaheadAngle, 0f, 90f);
        earlyDriftStrongAngle = Mathf.Clamp(earlyDriftStrongAngle, 0f, 90f);
        earlyDriftSteerThreshold = Mathf.Clamp01(earlyDriftSteerThreshold);
        earlyDriftExtraHoldTime = Mathf.Clamp(earlyDriftExtraHoldTime, 0f, 5f);

        tightCornerAngle = Mathf.Clamp(tightCornerAngle, 0f, 90f);
        veryTightCornerAngle = Mathf.Clamp(veryTightCornerAngle, 0f, 90f);
        tightCornerDriftSteerMultiplier = Mathf.Clamp(tightCornerDriftSteerMultiplier, 0.1f, 3f);
        veryTightCornerDriftSteerMultiplier = Mathf.Clamp(veryTightCornerDriftSteerMultiplier, 0.1f, 3f);
        tightCornerHoldBias = Mathf.Clamp(tightCornerHoldBias, 0f, 1f);

        mildCornerAngle = Mathf.Clamp(mildCornerAngle, 0f, 90f);
        mediumCornerAngle = Mathf.Clamp(mediumCornerAngle, 0f, 90f);
        sharpCornerAngle = Mathf.Clamp(sharpCornerAngle, 0f, 90f);

        mildTargetDriftAngle = Mathf.Clamp(mildTargetDriftAngle, 0f, 60f);
        mediumTargetDriftAngle = Mathf.Clamp(mediumTargetDriftAngle, 0f, 60f);
        sharpTargetDriftAngle = Mathf.Clamp(sharpTargetDriftAngle, 0f, 60f);

        driftAngleCorrectionStrength = Mathf.Clamp(driftAngleCorrectionStrength, 0f, 1f);
        maxDriftAngleCorrection = Mathf.Clamp(maxDriftAngleCorrection, 0f, 1f);

        emergencyWallBrakeFactor = Mathf.Clamp01(emergencyWallBrakeFactor);

        minDriftBoostStageToUse = Mathf.Clamp(minDriftBoostStageToUse, 0, 3);
        preferredDriftBoostStage = Mathf.Clamp(preferredDriftBoostStage, 0, 3);
        driftBoostMinForwardDot = Mathf.Clamp(driftBoostMinForwardDot, -1f, 1f);
        driftBoostExitAngle = Mathf.Clamp(driftBoostExitAngle, 0f, 90f);
        boostTapCooldown = Mathf.Clamp(boostTapCooldown, 0f, 10f);
        driftBoostWallBlockDistance = Mathf.Clamp(driftBoostWallBlockDistance, 0f, 50f);

        straightBoostMaxAngle = Mathf.Clamp(straightBoostMaxAngle, 0f, 90f);
        straightBoostMaxSteer = Mathf.Clamp01(straightBoostMaxSteer);
        minBoostForwardDot = Mathf.Clamp(minBoostForwardDot, -1f, 1f);

        wallDetectDistance = Mathf.Clamp(wallDetectDistance, 0f, 50f);
        wallSideProbeDistance = Mathf.Clamp(wallSideProbeDistance, 0f, 50f);
        wallProbeSideOffset = Mathf.Clamp(wallProbeSideOffset, 0f, 10f);
        wallAvoidSteerStrength = Mathf.Clamp(wallAvoidSteerStrength, 0f, 5f);
        stuckSpeedThreshold = Mathf.Clamp(stuckSpeedThreshold, 0f, 100f);
        stuckTimeThreshold = Mathf.Clamp(stuckTimeThreshold, 0f, 20f);
        facingBadThreshold = Mathf.Clamp(facingBadThreshold, -1f, 1f);

        predictionTimeShort = Mathf.Clamp(predictionTimeShort, 0f, 5f);
        predictionTimeMedium = Mathf.Clamp(predictionTimeMedium, 0f, 5f);
        predictionTimeLong = Mathf.Clamp(predictionTimeLong, 0f, 5f);
        futureWallAvoidStrength = Mathf.Clamp(futureWallAvoidStrength, 0f, 5f);
        futureWallAvoidCenterBlend = Mathf.Clamp01(futureWallAvoidCenterBlend);
        driftBlockPredictedRisk = Mathf.Clamp01(driftBlockPredictedRisk);
        driftCommitRiskReduction = Mathf.Clamp01(driftCommitRiskReduction);

        minDriftCommitAtHighRisk = Mathf.Clamp01(minDriftCommitAtHighRisk);
        driftWallInwardOffsetStrength = Mathf.Clamp(driftWallInwardOffsetStrength, 0f, 5f);
        driftOuterWallRiskStart = Mathf.Clamp01(driftOuterWallRiskStart);
        driftOuterWallRiskEnd = Mathf.Clamp01(driftOuterWallRiskEnd);

        if (aiStrongDriftSteer < aiMinDriftSteer)
            aiStrongDriftSteer = aiMinDriftSteer;

        if (aiVeryTightCornerStartAngle > aiDriftStartAngle)
            aiVeryTightCornerStartAngle = aiDriftStartAngle;

        if (aiDriftStopAngle > aiDriftStartAngle)
            aiDriftStopAngle = aiDriftStartAngle;

        if (mediumCornerAngle < mildCornerAngle)
            mediumCornerAngle = mildCornerAngle;

        if (sharpCornerAngle < mediumCornerAngle)
            sharpCornerAngle = mediumCornerAngle;

        if (mediumTargetDriftAngle < mildTargetDriftAngle)
            mediumTargetDriftAngle = mildTargetDriftAngle;

        if (sharpTargetDriftAngle < mediumTargetDriftAngle)
            sharpTargetDriftAngle = mediumTargetDriftAngle;

        if (preferredDriftBoostStage < minDriftBoostStageToUse)
            preferredDriftBoostStage = minDriftBoostStageToUse;

        if (predictionTimeMedium < predictionTimeShort)
            predictionTimeMedium = predictionTimeShort;

        if (predictionTimeLong < predictionTimeMedium)
            predictionTimeLong = predictionTimeMedium;

        if (driftOuterWallRiskEnd < driftOuterWallRiskStart)
            driftOuterWallRiskEnd = driftOuterWallRiskStart;
    }
}