using UnityEngine;

[DisallowMultipleComponent]
public class AIRaceStartGate : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AIArcadeCarController ai;
    [SerializeField] private RaceFlowManager raceFlowManager;

    [Header("Behavior")]
    [SerializeField] private bool disableAIOnAwake = true;
    [SerializeField] private bool disableAIWhenRaceFinishes = true;
    [SerializeField] private bool resetAIStateWhenEnabled = true;

    private void Reset()
    {
        ai = GetComponent<AIArcadeCarController>();

        if (raceFlowManager == null)
            raceFlowManager = FindAnyObjectByType<RaceFlowManager>();
    }

    private void Awake()
    {
        if (ai == null)
            ai = GetComponent<AIArcadeCarController>();

        if (raceFlowManager == null)
            raceFlowManager = FindAnyObjectByType<RaceFlowManager>();

        if (disableAIOnAwake && ai != null)
            DisableAI();
    }

    private void OnEnable()
    {
        if (raceFlowManager == null)
            raceFlowManager = FindAnyObjectByType<RaceFlowManager>();

        if (raceFlowManager != null)
        {
            raceFlowManager.OnRaceStarted += HandleRaceStarted;
            raceFlowManager.OnRaceFinished += HandleRaceFinished;
        }
    }

    private void OnDisable()
    {
        if (raceFlowManager != null)
        {
            raceFlowManager.OnRaceStarted -= HandleRaceStarted;
            raceFlowManager.OnRaceFinished -= HandleRaceFinished;
        }
    }

    private void HandleRaceStarted()
    {
        EnableAI();
    }

    private void HandleRaceFinished()
    {
        if (disableAIWhenRaceFinishes)
            DisableAI();
    }

    [ContextMenu("Enable AI")]
    public void EnableAI()
    {
        if (ai == null)
            return;

        ai.canDrive = true;

        if (resetAIStateWhenEnabled)
            ai.ResetAITransientState();
    }

    [ContextMenu("Disable AI")]
    public void DisableAI()
    {
        if (ai == null)
            return;

        ai.canDrive = false;
        ai.ResetAITransientState();
    }
}