using UnityEngine;

public class AIDriftTrainingMetrics : MonoBehaviour
{
    [Header("References")]
    public AIArcadeCarController ai;
    public LayerMask wallLayerMask;
    public AITrackProgressScorer progressScorer;

    [Header("Progress")]
    public float forwardProgressWeight = 8f;
    public float reverseProgressPenalty = 2f;

    [Header("Speed / Distance")]
    public float averageSpeedWeight = 10f;
    public float distanceWeight = 0.5f;

    [Header("Drift Rewards")]
    public float cornerDriftDistanceWeight = 2.5f;
    public float cleanDriftDistanceWeight = 1.5f;
    public float driftBoostStage1Bonus = 75f;
    public float driftBoostStage2Bonus = 150f;
    public float cleanDriftBoostBonus = 100f;

    [Header("Wall Penalties")]
    public float wallHitPenalty = 800f;
    public float wallHitDuringDriftPenalty = 400f;
    public float wallHitRatePenalty = 800f;
    public float wallHitCooldown = 0.35f;

    [Header("Other Penalties")]
    public float stuckTimePenalty = 150f;
    public float offTrackTimePenalty = 120f;
    public float reversePenalty = 80f;

    [Header("Runtime Thresholds")]
    public float stuckSpeedThreshold = 3.0f;
    public float reverseDotThreshold = -0.15f;
    public float cornerAngleThreshold = 12f;
    public float cleanWindowAfterDriftBoost = 1.0f;

    [Header("Debug")]
    [SerializeField] private float totalDistance;
    [SerializeField] private float totalSpeedIntegral;
    [SerializeField] private float totalTime;
    [SerializeField] private float stuckTime;
    [SerializeField] private float offTrackTime;
    [SerializeField] private float reverseTime;
    [SerializeField] private float cornerDriftDistance;
    [SerializeField] private float cleanDriftDistance;
    [SerializeField] private int wallHitCount;
    [SerializeField] private int wallHitDuringDriftCount;
    [SerializeField] private int driftBoostStage1Count;
    [SerializeField] private int driftBoostStage2Count;
    [SerializeField] private int cleanDriftBoostCount;

    private Vector3 lastPosition;
    private bool lastBoosting;
    private int lastDriftChargeStage;
    private float wallHitCooldownTimer;
    private float cleanBoostTimer;
    private bool cleanBoostPending;

    public int WallHitCount => wallHitCount;
    public float StuckTime => stuckTime;
    public float OffTrackTime => offTrackTime;
    public float ReverseTime => reverseTime;
    public float TotalDistance => totalDistance;
    public float CornerDriftDistance => cornerDriftDistance;
    public float CleanDriftDistance => cleanDriftDistance;

    private void Awake()
    {
        if (ai == null)
            ai = GetComponent<AIArcadeCarController>();
    }

    private void OnEnable()
    {
        ResetMetrics();
    }

    public void ResetMetrics()
    {
        lastPosition = transform.position;

        totalDistance = 0f;
        totalSpeedIntegral = 0f;
        totalTime = 0f;
        stuckTime = 0f;
        offTrackTime = 0f;
        reverseTime = 0f;
        cornerDriftDistance = 0f;
        cleanDriftDistance = 0f;

        wallHitCount = 0;
        wallHitDuringDriftCount = 0;
        driftBoostStage1Count = 0;
        driftBoostStage2Count = 0;
        cleanDriftBoostCount = 0;

        lastBoosting = false;
        lastDriftChargeStage = 0;
        wallHitCooldownTimer = 0f;
        cleanBoostTimer = 0f;
        cleanBoostPending = false;

        if (progressScorer != null)
            progressScorer.ResetProgress();
    }

    private void Update()
    {
        if (ai == null)
            return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        if (wallHitCooldownTimer > 0f)
            wallHitCooldownTimer -= dt;

        if (cleanBoostPending)
        {
            cleanBoostTimer += dt;
            if (cleanBoostTimer >= cleanWindowAfterDriftBoost)
            {
                cleanDriftBoostCount++;
                cleanBoostPending = false;
                cleanBoostTimer = 0f;
            }
        }

        Vector3 currentPos = transform.position;
        float moved = Vector3.Distance(currentPos, lastPosition);

        totalDistance += moved;
        totalSpeedIntegral += ai.CurrentSpeed * dt;
        totalTime += dt;

        if (ai.CurrentSpeed < stuckSpeedThreshold)
            stuckTime += dt;

        if (!ai.IsGrounded)
            offTrackTime += dt;

        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 flatVelocity = Vector3.ProjectOnPlane(ai.Rigidbody.linearVelocity, Vector3.up);

        if (flatVelocity.sqrMagnitude > 0.01f)
        {
            float dot = Vector3.Dot(flatForward, flatVelocity.normalized);
            if (dot < reverseDotThreshold)
                reverseTime += dt;
        }

        bool inCorner = IsCurrentlyInCorner();

        if (ai.IsDrifting)
        {
            if (inCorner)
                cornerDriftDistance += moved;

            if (cleanBoostPending == false)
                cleanDriftDistance += moved;
        }

        bool boostStartedThisFrame = ai.IsBoosting && !lastBoosting;
        if (boostStartedThisFrame)
        {
            if (lastDriftChargeStage == 1)
            {
                driftBoostStage1Count++;
                cleanBoostPending = true;
                cleanBoostTimer = 0f;
            }
            else if (lastDriftChargeStage >= 2)
            {
                driftBoostStage2Count++;
                cleanBoostPending = true;
                cleanBoostTimer = 0f;
            }
        }

        lastBoosting = ai.IsBoosting;
        lastDriftChargeStage = ai.CurrentDriftChargeStage;
        lastPosition = currentPos;
    }

    private bool IsCurrentlyInCorner()
    {
        if (progressScorer == null || progressScorer.track == null || progressScorer.track.Samples == null || progressScorer.track.Samples.Count == 0)
            return false;

        int nearest = progressScorer.track.GetClosestSampleIndex(transform.position);
        var s0 = progressScorer.track.GetSample(nearest);
        var s1 = progressScorer.track.GetSample(nearest + 3);

        float angle = Vector3.Angle(s0.forward, s1.forward);
        return angle >= cornerAngleThreshold;
    }

    private void OnCollisionEnter(Collision collision)
    {
        int otherLayerMask = 1 << collision.gameObject.layer;
        if ((wallLayerMask.value & otherLayerMask) == 0)
            return;

        if (wallHitCooldownTimer > 0f)
            return;

        wallHitCooldownTimer = wallHitCooldown;
        wallHitCount++;

        if (ai != null && ai.IsDrifting)
            wallHitDuringDriftCount++;

        if (cleanBoostPending)
        {
            cleanBoostPending = false;
            cleanBoostTimer = 0f;
        }
    }

    public float GetScore()
    {
        float averageSpeed = totalTime > 0f ? totalSpeedIntegral / totalTime : 0f;

        float forwardProgress = progressScorer != null ? progressScorer.TotalForwardProgressSamples : 0f;
        float reverseProgress = progressScorer != null ? progressScorer.TotalReverseProgressSamples : 0f;

        float wallHitRate = 0f;
        if (forwardProgress > 1f)
            wallHitRate = wallHitCount / (forwardProgress / 100f);

        return
            averageSpeed * averageSpeedWeight +
            totalDistance * distanceWeight +
            forwardProgress * forwardProgressWeight +
            cornerDriftDistance * cornerDriftDistanceWeight +
            cleanDriftDistance * cleanDriftDistanceWeight +
            driftBoostStage1Count * driftBoostStage1Bonus +
            driftBoostStage2Count * driftBoostStage2Bonus +
            cleanDriftBoostCount * cleanDriftBoostBonus -
            reverseProgress * reverseProgressPenalty -
            wallHitCount * wallHitPenalty -
            wallHitDuringDriftCount * wallHitDuringDriftPenalty -
            wallHitRate * wallHitRatePenalty -
            stuckTime * stuckTimePenalty -
            offTrackTime * offTrackTimePenalty -
            reverseTime * reversePenalty;
    }

    public string GetSummary()
    {
        float averageSpeed = totalTime > 0f ? totalSpeedIntegral / totalTime : 0f;
        float forwardProgress = progressScorer != null ? progressScorer.TotalForwardProgressSamples : 0f;
        float reverseProgress = progressScorer != null ? progressScorer.TotalReverseProgressSamples : 0f;

        float wallHitRate = 0f;
        if (forwardProgress > 1f)
            wallHitRate = wallHitCount / (forwardProgress / 100f);

        return
            $"Score={GetScore():F2}, " +
            $"AvgSpeed={averageSpeed:F2}, " +
            $"Distance={totalDistance:F2}, " +
            $"ForwardProgress={forwardProgress:F2}, " +
            $"ReverseProgress={reverseProgress:F2}, " +
            $"CornerDriftDistance={cornerDriftDistance:F2}, " +
            $"CleanDriftDistance={cleanDriftDistance:F2}, " +
            $"WallHits={wallHitCount}, " +
            $"WallHitsDuringDrift={wallHitDuringDriftCount}, " +
            $"WallHitRate={wallHitRate:F2}, " +
            $"StuckTime={stuckTime:F2}, " +
            $"OffTrackTime={offTrackTime:F2}, " +
            $"ReverseTime={reverseTime:F2}, " +
            $"Stage1Boosts={driftBoostStage1Count}, " +
            $"Stage2Boosts={driftBoostStage2Count}, " +
            $"CleanDriftBoosts={cleanDriftBoostCount}";
    }
}