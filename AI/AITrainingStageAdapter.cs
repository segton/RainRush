using UnityEngine;

[DisallowMultipleComponent]
public class AITrainingStageAdapter : MonoBehaviour
{
    public AIArcadeCarController ai;

    [Header("Stage Progression")]
    public bool enableStage2Drift = false;
    public bool enableStage3DriftBoost = false;
    public bool enableStage4StraightBoost = false;

    [Header("Reference Use")]
    public bool useReferenceInCornersOnly = true;
    [Range(0f, 1f)] public float stage1ReferenceSteerBlend = 0.08f;
    [Range(0f, 1f)] public float stage1ReferenceLineBlend = 0.10f;
    [Range(0f, 1f)] public float driftStageReferenceSteerBlend = 0.16f;
    [Range(0f, 1f)] public float driftStageReferenceLineBlend = 0.20f;

    [Header("Safety Bias")]
    public float stage1WidthSafetyMargin = 2.3f;
    public float laterStageWidthSafetyMargin = 1.7f;
    public float stage1WallDetectDistance = 10f;
    public float laterStageWallDetectDistance = 8f;
    public float stage1WallSideProbeDistance = 6.5f;
    public float laterStageWallSideProbeDistance = 5.5f;

    [Header("Stage Speed Policy")]
    public bool stage1PreferFullSpeedCornering = false;
    public bool laterStagePreferFullSpeedCornering = false;
    public bool stage1ForceThrottleWhileDrifting = false;
    public bool laterStageForceThrottleWhileDrifting = false;

    [Header("Stage Drift Policy")]
    public float driftStageStartAngle = 14f;
    public float driftStageVeryTightStartAngle = 12f;
    public float driftStageStopAngle = 8f;
    public float driftStageMinCornerSignificance = 0.16f;

    [Header("Stage Boost Policy")]
    public float driftBoostMinForwardDotStage3 = 0.92f;
    public float straightBoostMinForwardDotStage4 = 0.96f;
    public float straightBoostMaxAngleStage4 = 4f;
    public float straightBoostMaxSteerStage4 = 0.06f;

    [Header("Debug")]
    [SerializeField] private int resolvedStage = 1;

    public int CurrentStage
    {
        get
        {
            int stage = 1;
            if (enableStage2Drift) stage = 2;
            if (enableStage3DriftBoost) stage = 3;
            if (enableStage4StraightBoost) stage = 4;
            return stage;
        }
    }

    private void Reset()
    {
        ai = GetComponent<AIArcadeCarController>();
    }

    private void Awake()
    {
        if (ai == null)
            ai = GetComponent<AIArcadeCarController>();
    }

    private void Start()
    {
        ApplyCurrentStage();
    }

    [ContextMenu("Apply Current Stage")]
    public void ApplyCurrentStage()
    {
        if (ai == null)
            return;

        resolvedStage = CurrentStage;

        // Never let ghost fight the spline while training.
        ai.useGhostReference = false;
        ai.ghostSteerBlend = 0f;
        ai.ghostThrottleBlend = 0f;
        ai.ghostLineOffsetBlend = 0f;

        // Reference is only a hint.
        ai.usePlayerReference = true;
        ai.referenceThrottleBlend = 0f;
        ai.referenceBoostCornerAngleMax = 4f;

        bool driftEnabled = resolvedStage >= 2;
        bool driftBoostEnabled = resolvedStage >= 3;
        bool straightBoostEnabled = resolvedStage >= 4;

        ai.useDriftBoost = driftBoostEnabled;
        ai.useBoostOnStraights = straightBoostEnabled;

        ai.preferFullSpeedCornering = resolvedStage == 1
            ? stage1PreferFullSpeedCornering
            : laterStagePreferFullSpeedCornering;

        ai.forceThrottleWhileDrifting = resolvedStage == 1
            ? stage1ForceThrottleWhileDrifting
            : laterStageForceThrottleWhileDrifting;

        ai.widthSafetyMargin = resolvedStage == 1
            ? stage1WidthSafetyMargin
            : laterStageWidthSafetyMargin;

        ai.wallDetectDistance = resolvedStage == 1
            ? stage1WallDetectDistance
            : laterStageWallDetectDistance;

        ai.wallSideProbeDistance = resolvedStage == 1
            ? stage1WallSideProbeDistance
            : laterStageWallSideProbeDistance;

        if (resolvedStage == 1)
        {
            ai.referenceSteerBlend = stage1ReferenceSteerBlend;
            ai.referenceLineOffsetBlend = stage1ReferenceLineBlend;

            // Drift effectively disabled by making it hard to start.
            ai.aiDriftStartAngle = 999f;
            ai.aiVeryTightCornerStartAngle = 999f;
            ai.aiDriftStopAngle = 999f;
            ai.aiDriftMinCornerSignificance = 999f;
        }
        else
        {
            ai.referenceSteerBlend = driftStageReferenceSteerBlend;
            ai.referenceLineOffsetBlend = driftStageReferenceLineBlend;

            ai.aiDriftStartAngle = driftStageStartAngle;
            ai.aiVeryTightCornerStartAngle = driftStageVeryTightStartAngle;
            ai.aiDriftStopAngle = driftStageStopAngle;
            ai.aiDriftMinCornerSignificance = driftStageMinCornerSignificance;
        }

        if (resolvedStage >= 3)
        {
            ai.driftBoostMinForwardDot = driftBoostMinForwardDotStage3;
        }

        if (resolvedStage >= 4)
        {
            ai.minBoostForwardDot = straightBoostMinForwardDotStage4;
            ai.straightBoostMaxAngle = straightBoostMaxAngleStage4;
            ai.straightBoostMaxSteer = straightBoostMaxSteerStage4;
        }
    }
}