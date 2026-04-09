using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class AIDriftAutoTuner : MonoBehaviour
{
    public enum RunMode
    {
        Train,
        TestCurrentValues
    }

    [Header("Training Reset Policy")]
    public bool resetImmediatelyOnWallHit = true;
    public bool resetImmediatelyOnStuck = true;
    public bool countResetAsFailure = true;

    [Header("References")]
    public AIArcadeCarController ai;
    public AIDriftTrainingMetrics metrics;
    public Transform spawnPoint;
    public AITrainingStageAdapter stageAdapter;

    [Header("Mode")]
    public RunMode runMode = RunMode.Train;
    public bool runOnStart = false;

    [Header("Training")]
    public int generations = 20;
    public int candidatesPerGeneration = 12;
    public float runDuration = 10f;
    public float trainingTimeScale = 2f;

    [Header("Testing")]
    public float testDuration = 10f;
    public float testTimeScale = 1f;

    [Header("Mutation")]
    public float mutationScale = 0.40f;
    public float mutationDecayPerGeneration = 0.97f;

    [Header("Early Stop")]
    public bool enableEarlyStop = true;
    public float maxNoProgressTime = 1.75f;
    public int maxWallHitsBeforeStop = 1;
    public float maxStuckTimeBeforeStop = 1.25f;
    public float veryBadScoreThreshold = -350f;

    [Header("Scoring")]
    public float progressWeight = 6f;
    public float averageSpeedWeight = 2.2f;
    public float boostUsageReward = 12f;
    public float driftUsageReward = 4f;
    public float wallHitPenalty = 600f;
    public float reversePenalty = 5f;
    public float stuckPenalty = 120f;

    [Header("Persistence")]
    public string saveFileName = "best_ai_drift_tuning.json";
    public bool saveBestAtEndOfEachGeneration = true;
    public bool saveToDiskDuringTraining = true;

    [Header("Debug")]
    public bool logEachCandidate = true;
    public bool logGenerationSummary = true;
    public bool logEarlyStopReasons = true;

    public AIDriftTuning bestTuning;
    public float bestScore = float.MinValue;
    private float scoreAccumulatedFailurePenalty;

    [SerializeField] private int currentGeneration;
    [SerializeField] private int currentCandidate;
    [SerializeField] private float currentCandidateScore;
    [SerializeField] private float currentMutationScale;
    [SerializeField] private int resolvedStage;

    private Vector3 savedSpawnPos;
    private Quaternion savedSpawnRot;

    private void Start()
    {
        CacheSpawn();

        if (runOnStart)
            StartRun();
    }

    private void CacheSpawn()
    {
        if (spawnPoint != null)
        {
            savedSpawnPos = spawnPoint.position;
            savedSpawnRot = spawnPoint.rotation;
        }
        else if (ai != null)
        {
            savedSpawnPos = ai.transform.position;
            savedSpawnRot = ai.transform.rotation;
        }
    }

    [ContextMenu("Start Run")]
    public void StartRun()
    {
        StopAllCoroutines();
        StartCoroutine(RunMain());
    }

    [ContextMenu("Run Training")]
    public void RunTrainingFromContextMenu()
    {
        runMode = RunMode.Train;
        StartRun();
    }

    [ContextMenu("Test Current Values")]
    public void TestCurrentValuesFromContextMenu()
    {
        runMode = RunMode.TestCurrentValues;
        StartRun();
    }

    [ContextMenu("Load Best Tuning From Disk")]
    public void LoadBestTuningFromDisk()
    {
        string path = GetSavePath();

        if (!File.Exists(path))
        {
            Debug.LogWarning($"AIDriftAutoTuner: No tuning file found at {path}");
            return;
        }

        string json = File.ReadAllText(path);
        bestTuning = JsonUtility.FromJson<AIDriftTuning>(json);

        if (bestTuning == null)
        {
            Debug.LogWarning("AIDriftAutoTuner: Failed to parse tuning JSON.");
            return;
        }

        bestTuning.ClampAndFix();
        ai.ApplyTuning(bestTuning);

        if (stageAdapter != null)
            stageAdapter.ApplyCurrentStage();

        Debug.Log($"AIDriftAutoTuner: Loaded tuning from {path}");
    }

    private IEnumerator RunMain()
    {
        if (ai == null || metrics == null)
        {
            Debug.LogError("AIDriftAutoTuner: Missing AI or metrics reference.");
            yield break;
        }

        if (stageAdapter != null)
            stageAdapter.ApplyCurrentStage();

        resolvedStage = stageAdapter != null ? stageAdapter.CurrentStage : 1;

        if (runMode == RunMode.TestCurrentValues)
            yield return StartCoroutine(RunTestMode());
        else
            yield return StartCoroutine(RunTrainingMode());
    }

    private IEnumerator RunTestMode()
    {
        float originalTimeScale = Time.timeScale;
        Time.timeScale = Mathf.Max(0.01f, testTimeScale);

        AIDriftTuning current = ai.ExportCurrentTuning();
        current.ClampAndFix();

        float score = 0f;
        yield return StartCoroutine(EvaluateCandidate(current, testDuration, s => score = s));

        currentCandidateScore = score;
        Time.timeScale = originalTimeScale;

        Debug.Log($"AIDriftAutoTuner TEST: stage={resolvedStage}, score={score:F2}");
    }

    private IEnumerator RunTrainingMode()
    {
        float originalTimeScale = Time.timeScale;
        Time.timeScale = Mathf.Max(0.01f, trainingTimeScale);

        currentMutationScale = mutationScale;

        if (bestTuning == null)
            bestTuning = ai.ExportCurrentTuning();

        bestTuning.ClampAndFix();

        for (int generation = 0; generation < generations; generation++)
        {
            currentGeneration = generation + 1;

            float generationBestScore = float.MinValue;
            AIDriftTuning generationBestTuning = null;

            for (int i = 0; i < candidatesPerGeneration; i++)
            {
                currentCandidate = i + 1;

                AIDriftTuning candidate =
                    (i == 0 && generation == 0)
                    ? bestTuning.Clone()
                    : MutateForStage(bestTuning, currentMutationScale, resolvedStage);

                candidate.ClampAndFix();

                float score = 0f;
                yield return StartCoroutine(EvaluateCandidate(candidate, runDuration, s => score = s));

                currentCandidateScore = score;

                if (logEachCandidate)
                    Debug.Log($"Stage {resolvedStage} | Gen {currentGeneration} | Candidate {currentCandidate} | Score {score:F2}");

                if (score > generationBestScore)
                {
                    generationBestScore = score;
                    generationBestTuning = candidate.Clone();
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestTuning = candidate.Clone();

                    if (saveToDiskDuringTraining)
                        SaveBestTuningToDisk();
                }
            }

            if (generationBestTuning != null)
                bestTuning = generationBestTuning.Clone();

            if (saveBestAtEndOfEachGeneration && bestTuning != null && saveToDiskDuringTraining)
                SaveBestTuningToDisk();

            currentMutationScale *= mutationDecayPerGeneration;

            if (logGenerationSummary)
                Debug.Log($"AIDriftAutoTuner: Stage {resolvedStage} generation {currentGeneration} complete. Best so far = {bestScore:F2}");
        }

        if (bestTuning != null)
            ai.ApplyTuning(bestTuning);

        if (stageAdapter != null)
            stageAdapter.ApplyCurrentStage();

        Time.timeScale = originalTimeScale;
        Debug.Log($"AIDriftAutoTuner: Training complete for stage {resolvedStage}");
    }

    private IEnumerator EvaluateCandidate(AIDriftTuning tuning, float duration, System.Action<float> onDone)
    {
        scoreAccumulatedFailurePenalty = 0f;

        ResetCarToSpawn();
        ai.ApplyTuning(tuning);

        if (stageAdapter != null)
            stageAdapter.ApplyCurrentStage();

        metrics.ResetMetrics();

        float elapsed = 0f;
        float noProgressTimer = 0f;
        float lastProgress = 0f;

        float speedAccum = 0f;
        int speedSamples = 0;
        int boostFrames = 0;
        int driftFrames = 0;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            speedAccum += ai.CurrentSpeed;
            speedSamples++;

            if (ai.IsBoosting)
                boostFrames++;

            if (ai.IsDrifting)
                driftFrames++;

            bool shouldResetNow = false;

            if (enableEarlyStop)
            {
                if (metrics.progressScorer != null)
                {
                    float progress = metrics.progressScorer.TotalForwardProgressSamples;
                    if (progress > lastProgress + 0.01f)
                    {
                        lastProgress = progress;
                        noProgressTimer = 0f;
                    }
                    else
                    {
                        noProgressTimer += Time.deltaTime;
                    }
                }

                if (resetImmediatelyOnWallHit && metrics.WallHitCount > 0)
                {
                    if (logEarlyStopReasons)
                        Debug.Log("Immediate reset - wall hit.");
                    shouldResetNow = true;
                }
                else if (resetImmediatelyOnStuck && metrics.StuckTime > maxStuckTimeBeforeStop)
                {
                    if (logEarlyStopReasons)
                        Debug.Log("Immediate reset - stuck too long.");
                    shouldResetNow = true;
                }
                else if (noProgressTimer > maxNoProgressTime)
                {
                    if (logEarlyStopReasons)
                        Debug.Log("Early stop - no progress.");
                    shouldResetNow = true;
                }
                else if (metrics.WallHitCount >= maxWallHitsBeforeStop)
                {
                    if (logEarlyStopReasons)
                        Debug.Log("Early stop - too many wall hits.");
                    shouldResetNow = true;
                }
                else if (metrics.GetScore() < veryBadScoreThreshold)
                {
                    if (logEarlyStopReasons)
                        Debug.Log("Early stop - score too low.");
                    shouldResetNow = true;
                }
            }

            if (shouldResetNow)
            {
                if (countResetAsFailure)
                    scoreAccumulatedFailurePenalty += wallHitPenalty;

                ResetCarToSpawn();
                break;
            }

            yield return null;
        }

        float avgSpeed = speedSamples > 0 ? (speedAccum / speedSamples) : 0f;
        float progressScore = metrics.progressScorer != null ? metrics.progressScorer.TotalForwardProgressSamples : 0f;
        float reverseScore = metrics.progressScorer != null ? metrics.progressScorer.TotalReverseProgressSamples : 0f;

        float score =
    metrics.GetScore() +
    progressScore * progressWeight +
    avgSpeed * averageSpeedWeight +
    boostFrames * boostUsageReward * Time.deltaTime +
    driftFrames * driftUsageReward * Time.deltaTime -
    reverseScore * reversePenalty -
    metrics.StuckTime * stuckPenalty -
    scoreAccumulatedFailurePenalty;

        if (logEachCandidate)
            Debug.Log($"Summary: {metrics.GetSummary()} | avgSpeed={avgSpeed:F2} | stage={resolvedStage}");

        onDone?.Invoke(score);
    }

    private void ResetCarToSpawn()
    {
        if (ai == null)
            return;

        Rigidbody rb = ai.Rigidbody;

        Vector3 pos = spawnPoint != null ? spawnPoint.position : savedSpawnPos;
        Quaternion rot = spawnPoint != null ? spawnPoint.rotation : savedSpawnRot;

        ai.transform.SetPositionAndRotation(pos, rot);

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        ai.canDrive = true;
        ai.controlsLocked = false;
        ai.ResetAITransientState();
    }

    private AIDriftTuning MutateForStage(AIDriftTuning source, float scale, int stage)
    {
        AIDriftTuning t = source.Clone();

        // Always keep pathing / safety tunable.
        t.lookAheadBySpeed = MutateFloat(t.lookAheadBySpeed, 0.03f * scale);
        t.extraLookAheadAtHighSpeed = MutateFloat(t.extraLookAheadAtHighSpeed, 0.8f * scale);
        t.steerResponse = MutateFloat(t.steerResponse, 0.8f * scale);
        t.pathPointSpacing = MutateFloat(t.pathPointSpacing, 0.35f * scale);
        t.futureSampleCount = MutateInt(t.futureSampleCount, 1);
        t.futureSampleStepSpacing = MutateInt(t.futureSampleStepSpacing, 1);

        t.preCornerOutsideBias = MutateFloat(t.preCornerOutsideBias, 0.05f * scale);
        t.apexInsideBias = MutateFloat(t.apexInsideBias, 0.05f * scale);
        t.exitOutsideBias = MutateFloat(t.exitOutsideBias, 0.05f * scale);
        t.lineBlendSpeed = MutateFloat(t.lineBlendSpeed, 0.5f * scale);
        t.widthSafetyMargin = MutateFloat(t.widthSafetyMargin, 0.18f * scale);

        t.wallDetectDistance = MutateFloat(t.wallDetectDistance, 0.45f * scale);
        t.wallSideProbeDistance = MutateFloat(t.wallSideProbeDistance, 0.35f * scale);
        t.wallProbeSideOffset = MutateFloat(t.wallProbeSideOffset, 0.10f * scale);
        t.wallAvoidSteerStrength = MutateFloat(t.wallAvoidSteerStrength, 0.08f * scale);
        t.stuckSpeedThreshold = MutateFloat(t.stuckSpeedThreshold, 0.25f * scale);
        t.stuckTimeThreshold = MutateFloat(t.stuckTimeThreshold, 0.10f * scale);
        t.facingBadThreshold = MutateFloat(t.facingBadThreshold, 0.03f * scale);

        if (stage >= 2)
        {
            t.aiMinDriftSteer = MutateFloat(t.aiMinDriftSteer, 0.05f * scale);
            t.aiStrongDriftSteer = MutateFloat(t.aiStrongDriftSteer, 0.05f * scale);
            t.aiDriftHoldTime = MutateFloat(t.aiDriftHoldTime, 0.06f * scale);
            t.aiDriftStartAngle = MutateFloat(t.aiDriftStartAngle, 1.2f * scale);
            t.aiVeryTightCornerStartAngle = MutateFloat(t.aiVeryTightCornerStartAngle, 1.0f * scale);
            t.aiDriftStopAngle = MutateFloat(t.aiDriftStopAngle, 0.8f * scale);
            t.aiDriftMinCornerSignificance = MutateFloat(t.aiDriftMinCornerSignificance, 0.02f * scale);

            t.earlyDriftLookaheadAngle = MutateFloat(t.earlyDriftLookaheadAngle, 1.0f * scale);
            t.earlyDriftStrongAngle = MutateFloat(t.earlyDriftStrongAngle, 1.2f * scale);
            t.earlyDriftSteerThreshold = MutateFloat(t.earlyDriftSteerThreshold, 0.02f * scale);
            t.earlyDriftExtraHoldTime = MutateFloat(t.earlyDriftExtraHoldTime, 0.05f * scale);
        }

        if (stage >= 3)
        {
            t.useDriftBoost = true;
            t.minDriftBoostStageToUse = Mathf.Clamp(t.minDriftBoostStageToUse + Random.Range(-1, 2), 1, 2);
            t.preferredDriftBoostStage = Mathf.Clamp(t.preferredDriftBoostStage + Random.Range(-1, 2), 1, 2);
            t.driftBoostMinForwardDot = MutateFloat(t.driftBoostMinForwardDot, 0.03f * scale);
            t.driftBoostExitAngle = MutateFloat(t.driftBoostExitAngle, 1.0f * scale);
            t.boostTapCooldown = MutateFloat(t.boostTapCooldown, 0.04f * scale);
            t.driftBoostWallBlockDistance = MutateFloat(t.driftBoostWallBlockDistance, 0.35f * scale);
        }
        else
        {
            t.useDriftBoost = false;
            t.useBoostOnStraights = false;
        }

        if (stage >= 4)
        {
            t.useBoostOnStraights = true;
            t.straightBoostMaxAngle = MutateFloat(t.straightBoostMaxAngle, 0.8f * scale);
            t.straightBoostMaxSteer = MutateFloat(t.straightBoostMaxSteer, 0.02f * scale);
            t.minBoostForwardDot = MutateFloat(t.minBoostForwardDot, 0.02f * scale);
        }
        else
        {
            t.useBoostOnStraights = false;
        }

        t.ClampAndFix();
        return t;
    }

    private float MutateFloat(float value, float amount)
    {
        return value + Random.Range(-amount, amount);
    }

    private int MutateInt(int value, int amount)
    {
        return value + Random.Range(-amount, amount + 1);
    }

    private void SaveBestTuningToDisk()
    {
        if (bestTuning == null)
            return;

        string path = GetSavePath();
        string json = JsonUtility.ToJson(bestTuning, true);
        File.WriteAllText(path, json);
    }

    private string GetSavePath()
    {
        return Path.Combine(Application.persistentDataPath, saveFileName);
    }
}