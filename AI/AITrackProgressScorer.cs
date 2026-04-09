using UnityEngine;

public class AITrackProgressScorer : MonoBehaviour
{
    [Header("References")]
    public AIArcadeCarController ai;
    public SplineRoadMeshGenerator track;

    [Header("Settings")]
    public int minSampleDeltaToCount = 1;
    public bool treatTrackAsLoop = true;

    [Header("Debug")]
    [SerializeField] private int currentSampleIndex;
    [SerializeField] private float totalForwardProgressSamples;
    [SerializeField] private float totalReverseProgressSamples;

    private int lastSampleIndex;
    private bool initialized;

    public int CurrentSampleIndex => currentSampleIndex;
    public float TotalForwardProgressSamples => totalForwardProgressSamples;
    public float TotalReverseProgressSamples => totalReverseProgressSamples;

    private void Awake()
    {
        if (ai == null)
            ai = GetComponent<AIArcadeCarController>();
    }

    public void ResetProgress()
    {
        initialized = false;
        currentSampleIndex = 0;
        totalForwardProgressSamples = 0f;
        totalReverseProgressSamples = 0f;
        lastSampleIndex = 0;
    }

    private void OnEnable()
    {
        ResetProgress();
    }

    private void Update()
    {
        if (track == null || track.Samples == null || track.Samples.Count == 0)
            return;

        int sampleCount = track.Samples.Count;
        currentSampleIndex = track.GetClosestSampleIndex(transform.position);

        if (!initialized)
        {
            initialized = true;
            lastSampleIndex = currentSampleIndex;
            return;
        }

        int rawDelta = currentSampleIndex - lastSampleIndex;

        if (treatTrackAsLoop && sampleCount > 1)
        {
            int half = sampleCount / 2;

            if (rawDelta > half)
                rawDelta -= sampleCount;
            else if (rawDelta < -half)
                rawDelta += sampleCount;
        }

        int maxReasonableDelta = Mathf.Max(4, sampleCount / 10);
        if (Mathf.Abs(rawDelta) > maxReasonableDelta)
        {
            lastSampleIndex = currentSampleIndex;
            return;
        }

        if (rawDelta >= minSampleDeltaToCount)
            totalForwardProgressSamples += rawDelta;
        else if (rawDelta <= -minSampleDeltaToCount)
            totalReverseProgressSamples += -rawDelta;

        lastSampleIndex = currentSampleIndex;
    }
}