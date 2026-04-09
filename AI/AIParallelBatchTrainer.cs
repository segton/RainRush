using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class AIParallelBatchTrainer : MonoBehaviour
{
    [System.Serializable]
    public class TrainerSlot
    {
        public string label;
        public AIArcadeCarController ai;
        public AIDriftTrainingMetrics metrics;
        public Transform spawnPoint;
        public AITrainingStageAdapter stageAdapter;

        [HideInInspector] public AIDriftTuning assignedTuning;

        [HideInInspector] public bool finished;
        [HideInInspector] public bool failed;
        [HideInInspector] public bool warmingUp;

        [HideInInspector] public float finalScore;
        [HideInInspector] public float elapsed;
        [HideInInspector] public float noProgressTimer;
        [HideInInspector] public float lastProgress;
        // Trainer-exclusive accumulators (not covered by AIDriftTrainingMetrics)
        [HideInInspector] public float boostTime;   // seconds boosting
        [HideInInspector] public float driftTime;   // seconds drifting

        [HideInInspector] public float warmupTimer;



        [Header("Live Debug")]
        public float liveSpeed;
        public int liveWallHits;
        public float liveForwardProgress;
        public float liveReverseProgress;
        public bool liveBoosting;
        public bool liveDrifting;
        public float liveScoreEstimate;
    }

    [Header("Immediate Reset Policy")]
    public bool resetSlotImmediatelyOnWallHit = true;
    public bool resetSlotImmediatelyOnStuck = true;

    [Header("Auto Spawn")]
    public bool autoSpawnAgents = true;
    public GameObject aiPrefab;
    public Transform agentParent;
    public List<Transform> spawnPoints = new List<Transform>();
    public int agentCount = 4;

    [Header("Shared Scene References")]
    public SplineRoadMeshGenerator sharedTrack;
    public PlayerReferenceDatabase sharedPlayerReferenceDatabase;
    public GhostReferenceDatabase sharedGhostReferenceDatabase;

    [Header("Slots")]
    public List<TrainerSlot> slots = new List<TrainerSlot>();

    [Header("Training")]
    public bool runOnStart = false;
    public int generations = 20;
    public float runDuration = 15f;
    public float trainingTimeScale = 1.5f;
    public float mutationScale = 0.35f;
    public float mutationDecayPerGeneration = 0.97f;

    [Header("Reset / Warmup")]
    public float resetWarmupTime = 0.20f;

    [Header("Early Stop")]
    public bool enableEarlyStop = true;
    // Give the car time to recover from wall hits before killing the run.
    public float maxNoProgressTime = 6.0f;
    public int maxWallHitsBeforeStop = 5;
    public float maxStuckTimeBeforeStop = 5.0f;
    public float veryBadScoreThreshold = -1500f;

    [Header("Scoring")]
    // NOTE: progress, speed, wall hits, stuck time, and reverse are all already
    // accounted for inside AIDriftTrainingMetrics.GetScore(). The trainer only
    // adds terms that are NOT tracked by the metrics component.

    [Tooltip("Reward per second spent boosting (not tracked by metrics).")]
    public float boostUsageReward = 12f;

    [Tooltip("Reward per second spent drifting (not tracked by metrics).")]
    public float driftUsageReward = 4f;

    [Tooltip("Extra flat penalty when a run is cut short by early-stop. "
           + "Applied on top of whatever metrics.GetScore() already captured.")]
    public float failurePenalty = 400f;

    [Header("Persistence")]
    public string saveFileName = "best_ai_drift_tuning_parallel.json";
    public bool saveBestEachGeneration = true;

    [Header("Debug")]
    public bool logGenerationSummary = true;
    public AIDriftTuning bestTuning;
    public float bestScore = float.MinValue;

    private void Start()
    {
        if (autoSpawnAgents)
            BuildSlotsFromPrefab();

        if (runOnStart)
            StartCoroutine(RunTraining());
    }

    private void ResetSlotToSpawnAndFinish(TrainerSlot slot, bool failed)
    {
        slot.failed = failed;

        if (slot.spawnPoint != null)
            slot.ai.transform.SetPositionAndRotation(slot.spawnPoint.position, slot.spawnPoint.rotation);

        Rigidbody rb = slot.ai.Rigidbody;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
            rb.WakeUp();
        }

        FinishSlot(slot);
    }

    [ContextMenu("Build Slots From Prefab")]
    public void BuildSlotsFromPrefab()
    {
        if (aiPrefab == null)
        {
            Debug.LogError("AIParallelBatchTrainer: No aiPrefab assigned.");
            return;
        }

        if (spawnPoints == null || spawnPoints.Count == 0)
        {
            Debug.LogError("AIParallelBatchTrainer: No spawn points assigned.");
            return;
        }

        if (sharedTrack == null)
        {
            Debug.LogError("AIParallelBatchTrainer: sharedTrack is not assigned.");
            return;
        }

        ClearSpawnedAgents();
        slots.Clear();

        int count = Mathf.Min(agentCount, spawnPoints.Count);

        for (int i = 0; i < count; i++)
        {
            Transform sp = spawnPoints[i];
            GameObject go = Instantiate(aiPrefab, sp.position, sp.rotation, agentParent);
            go.name = $"TrainingAgent_{i:00}";

            AIArcadeCarController ai = go.GetComponent<AIArcadeCarController>();
            AIDriftTrainingMetrics metrics = go.GetComponent<AIDriftTrainingMetrics>();
            AITrainingStageAdapter stageAdapter = go.GetComponent<AITrainingStageAdapter>();

            if (ai == null)
            {
                Debug.LogError($"AIParallelBatchTrainer: {go.name} missing AIArcadeCarController.");
                continue;
            }

            if (metrics == null)
            {
                Debug.LogError($"AIParallelBatchTrainer: {go.name} missing AIDriftTrainingMetrics.");
                continue;
            }

            InjectSharedReferences(go, ai, metrics, stageAdapter);

            TrainerSlot slot = new TrainerSlot
            {
                label = go.name,
                ai = ai,
                metrics = metrics,
                spawnPoint = sp,
                stageAdapter = stageAdapter
            };

            slots.Add(slot);
        }

        Debug.Log($"AIParallelBatchTrainer: Spawned {slots.Count} agents.");
    }

    private void InjectSharedReferences(
        GameObject go,
        AIArcadeCarController ai,
        AIDriftTrainingMetrics metrics,
        AITrainingStageAdapter stageAdapter)
    {
        ai.track = sharedTrack;
        ai.playerReferenceDatabase = sharedPlayerReferenceDatabase;
        ai.ghostReferenceDatabase = sharedGhostReferenceDatabase;
        ai.canDrive = true;
        ai.controlsLocked = false;

        if (stageAdapter != null)
        {
            stageAdapter.ai = ai;
            stageAdapter.ApplyCurrentStage();
        }

        AITrackProgressScorer progressScorer = go.GetComponent<AITrackProgressScorer>();
        if (progressScorer != null)
        {
            progressScorer.ai = ai;
            progressScorer.track = sharedTrack;
        }

        if (metrics.progressScorer != null)
        {
            metrics.progressScorer.ai = ai;
            metrics.progressScorer.track = sharedTrack;
        }

        Rigidbody rb = ai.Rigidbody;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    [ContextMenu("Clear Spawned Agents")]
    public void ClearSpawnedAgents()
    {
        if (agentParent == null) return;

        List<GameObject> toDestroy = new List<GameObject>();
        for (int i = 0; i < agentParent.childCount; i++)
            toDestroy.Add(agentParent.GetChild(i).gameObject);

        foreach (GameObject go in toDestroy)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(go);
            else
#endif
                Destroy(go);
        }
    }

    [ContextMenu("Run Parallel Training")]
    public void StartParallelTraining()
    {
        StopAllCoroutines();
        StartCoroutine(RunTraining());
    }

    private IEnumerator RunTraining()
    {
        if (slots == null || slots.Count == 0)
        {
            Debug.LogError("AIParallelBatchTrainer: No slots assigned.");
            yield break;
        }

        float originalTimeScale = Time.timeScale;
        Time.timeScale = Mathf.Max(0.01f, trainingTimeScale);

        if (bestTuning == null && slots[0].ai != null)
            bestTuning = slots[0].ai.ExportCurrentTuning();

        bestTuning.ClampAndFix();
        float currentMutationScale = mutationScale;

        for (int generation = 0; generation < generations; generation++)
        {
            List<AIDriftTuning> candidates = BuildCandidateBatch(bestTuning, currentMutationScale, slots.Count);
            ResetAndApplyCandidates(candidates);

            bool allFinished = false;
            while (!allFinished)
            {
                allFinished = true;

                for (int i = 0; i < slots.Count; i++)
                {
                    TrainerSlot slot = slots[i];
                    if (slot.ai == null || slot.metrics == null || slot.finished)
                        continue;

                    allFinished = false;
                    StepSlot(slot);

                    if (resetSlotImmediatelyOnWallHit && slot.metrics.WallHitCount > 0)
                    {
                        ResetSlotToSpawnAndFinish(slot, true);
                    }
                    else if (resetSlotImmediatelyOnStuck && slot.metrics.StuckTime > maxStuckTimeBeforeStop)
                    {
                        ResetSlotToSpawnAndFinish(slot, true);
                    }
                    else if (ShouldStopSlot(slot))
                    {
                        ResetSlotToSpawnAndFinish(slot, true);
                    }
                    else if (slot.elapsed >= runDuration)
                    {
                        FinishSlot(slot);
                    }
                }

                yield return null;
            }

            slots.Sort((a, b) => b.finalScore.CompareTo(a.finalScore));

            if (slots[0].finalScore > bestScore)
            {
                bestScore = slots[0].finalScore;
                bestTuning = slots[0].assignedTuning.Clone();

                if (saveBestEachGeneration)
                    SaveBestTuning();
            }

            if (logGenerationSummary)
                Debug.Log($"Parallel gen {generation + 1} complete. Best score = {bestScore:F2}");

            currentMutationScale *= mutationDecayPerGeneration;
        }

        Time.timeScale = originalTimeScale;
    }

    private List<AIDriftTuning> BuildCandidateBatch(AIDriftTuning seed, float scale, int count)
    {
        List<AIDriftTuning> list = new List<AIDriftTuning>(count);
        list.Add(seed.Clone());   // always keep the current best unchanged

        while (list.Count < count)
        {
            AIDriftTuning t = seed.Clone();

            t.straightCenteringStrength += Random.Range(-0.8f * scale, 0.8f * scale);
            t.straightCenterMaxCornerAngle += Random.Range(-2.0f * scale, 2.0f * scale);
            t.exitCenterRecoverStrength += Random.Range(-0.8f * scale, 0.8f * scale);
            t.exitRecenteringAngle += Random.Range(-2.0f * scale, 2.0f * scale);

            t.tightCornerDriftSteerMultiplier += Random.Range(-0.08f * scale, 0.08f * scale);
            t.veryTightCornerDriftSteerMultiplier += Random.Range(-0.10f * scale, 0.10f * scale);
            t.tightCornerHoldBias += Random.Range(-0.03f * scale, 0.03f * scale);

            t.mildTargetDriftAngle += Random.Range(-1.2f * scale, 1.2f * scale);
            t.mediumTargetDriftAngle += Random.Range(-1.5f * scale, 1.5f * scale);
            t.sharpTargetDriftAngle += Random.Range(-2.0f * scale, 2.0f * scale);

            t.driftAngleCorrectionStrength += Random.Range(-0.01f * scale, 0.01f * scale);
            t.maxDriftAngleCorrection += Random.Range(-0.03f * scale, 0.03f * scale);

            t.minDriftCommitAtHighRisk += Random.Range(-0.06f * scale, 0.06f * scale);
            t.driftWallInwardOffsetStrength += Random.Range(-0.12f * scale, 0.12f * scale);
            t.driftOuterWallRiskStart += Random.Range(-0.04f * scale, 0.04f * scale);
            t.driftOuterWallRiskEnd += Random.Range(-0.04f * scale, 0.04f * scale);

            t.ClampAndFix();
            list.Add(t);
        }

        return list;
    }

    private void ResetAndApplyCandidates(List<AIDriftTuning> candidates)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            TrainerSlot slot = slots[i];
            if (slot.ai == null || slot.metrics == null)
                continue;

            slot.finished = false;
            slot.failed = false;
            slot.warmingUp = true;
            slot.warmupTimer = resetWarmupTime;

            slot.finalScore = 0f;
            slot.elapsed = 0f;
            slot.noProgressTimer = 0f;
            slot.lastProgress = 0f;
            slot.boostTime = 0f;
            slot.driftTime = 0f;

            slot.liveSpeed = 0f;
            slot.liveWallHits = 0;
            slot.liveForwardProgress = 0f;
            slot.liveReverseProgress = 0f;
            slot.liveBoosting = false;
            slot.liveDrifting = false;
            slot.liveScoreEstimate = 0f;

            if (slot.spawnPoint != null)
                slot.ai.transform.SetPositionAndRotation(slot.spawnPoint.position, slot.spawnPoint.rotation);

            Rigidbody rb = slot.ai.Rigidbody;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            slot.ai.track = sharedTrack;
            slot.ai.playerReferenceDatabase = sharedPlayerReferenceDatabase;
            slot.ai.ghostReferenceDatabase = sharedGhostReferenceDatabase;
            slot.ai.canDrive = false;
            slot.ai.controlsLocked = true;

            slot.assignedTuning = candidates[i].Clone();
            slot.ai.ApplyTuning(slot.assignedTuning);

            if (slot.stageAdapter != null)
                slot.stageAdapter.ApplyCurrentStage();

            if (slot.metrics.progressScorer != null)
            {
                slot.metrics.progressScorer.ai = slot.ai;
                slot.metrics.progressScorer.track = sharedTrack;
            }

            slot.metrics.ResetMetrics();
        }
    }

    private void StepSlot(TrainerSlot slot)
    {
        if (slot.warmingUp)
        {
            slot.warmupTimer -= Time.deltaTime;
            if (slot.warmupTimer <= 0f)
            {
                slot.warmingUp = false;
                slot.ai.controlsLocked = false;
                slot.ai.canDrive = true;
            }
            return;
        }

        slot.elapsed += Time.deltaTime;

        // boost/drift are tracked as seconds (trainer-exclusive rewards not in metrics)
        if (slot.ai.IsBoosting) slot.boostTime += Time.deltaTime;
        if (slot.ai.IsDrifting) slot.driftTime += Time.deltaTime;

        if (slot.metrics.progressScorer != null)
        {
            float progress = slot.metrics.progressScorer.TotalForwardProgressSamples;
            if (progress > slot.lastProgress + 0.01f)
            {
                slot.lastProgress = progress;
                slot.noProgressTimer = 0f;
            }
            else
            {
                slot.noProgressTimer += Time.deltaTime;
            }

            slot.liveForwardProgress = slot.metrics.progressScorer.TotalForwardProgressSamples;
            slot.liveReverseProgress = slot.metrics.progressScorer.TotalReverseProgressSamples;
        }

        slot.liveSpeed = slot.ai.CurrentSpeed;
        slot.liveWallHits = slot.metrics.WallHitCount;
        slot.liveBoosting = slot.ai.IsBoosting;
        slot.liveDrifting = slot.ai.IsDrifting;

        // metrics.GetScore() already includes: progress, speed, wall hits,
        // stuck time, reverse. Only add trainer-exclusive terms here.
        slot.liveScoreEstimate =
            slot.metrics.GetScore() +
            slot.boostTime * boostUsageReward +
            slot.driftTime * driftUsageReward;
    }

    private bool ShouldStopSlot(TrainerSlot slot)
    {
        if (!enableEarlyStop || slot.warmingUp)
            return false;

        if (slot.noProgressTimer > maxNoProgressTime)
            return true;

        if (slot.metrics.WallHitCount > maxWallHitsBeforeStop)
            return true;

        if (slot.metrics.StuckTime > maxStuckTimeBeforeStop)
            return true;

        if (slot.metrics.GetScore() < veryBadScoreThreshold)
            return true;

        return false;
    }
    private void RespawnSlot(TrainerSlot slot)
    {
        if (slot == null || slot.ai == null)
            return;

        Vector3 pos = slot.spawnPoint != null ? slot.spawnPoint.position : slot.ai.transform.position;
        Quaternion rot = slot.spawnPoint != null ? slot.spawnPoint.rotation : slot.ai.transform.rotation;

        slot.ai.transform.SetPositionAndRotation(pos, rot);

        Rigidbody rb = slot.ai.Rigidbody;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // reset trainer state
        slot.elapsed = 0f;
        slot.noProgressTimer = 0f;
        slot.lastProgress = 0f;
        slot.boostTime = 0f;
        slot.driftTime = 0f;
        slot.failed = false;
        slot.finished = false;

        if (slot.metrics != null)
            slot.metrics.ResetMetrics();

        // IMPORTANT: allow movement immediately
        slot.warmingUp = false;
        slot.warmupTimer = 0f;
        slot.ai.canDrive = true;
        slot.ai.controlsLocked = false;
    }
    private void FinishSlot(TrainerSlot slot)
    {
        // metrics.GetScore() is the single source of truth for:
        // speed, progress, wall hits, stuck time, reverse, drift distance, boosts.
        // The trainer only adds its own exclusive terms on top.
        slot.finalScore =
            slot.metrics.GetScore() +
            slot.boostTime * boostUsageReward +
            slot.driftTime * driftUsageReward;

        if (slot.failed)
            slot.finalScore -= failurePenalty;

        slot.ai.canDrive = false;
        slot.ai.controlsLocked = true;
        slot.finished = true;
    }

    private void SaveBestTuning()
    {
        if (bestTuning == null) return;

        string path = Path.Combine(Application.persistentDataPath, saveFileName);
        File.WriteAllText(path, JsonUtility.ToJson(bestTuning, true));
        Debug.Log($"Saved to: {path}");
    }
}