using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class RaceTracker : MonoBehaviour
{
    [Header("Track")]
    public SimpleSplineRace raceSpline;

    [Header("Race")]
    [Min(1)] public int totalLaps = 3;
    public List<RaceParticipant> participants = new();

    [Header("Lap Detection")]
    [Tooltip("Progress must pass this near-end threshold before wrapping to count a new lap.")]
    [Range(0.7f, 0.99f)] public float lapArmThreshold = 0.92f;

    [Tooltip("After being armed, progress must wrap below this to count as crossing start/finish.")]
    [Range(0.01f, 0.3f)] public float lapTriggerThreshold = 0.08f;

    [Header("Runtime")]
    [SerializeField] private bool raceStarted = false;

    public event Action<RaceParticipant> OnParticipantFinished;
    public event Action<RaceParticipant> OnPlayerFinished;
    public event Action OnRaceStarted;

    [Header("Optional Player Reference")]
    [SerializeField] private RaceParticipant playerParticipant;

    private readonly HashSet<RaceParticipant> finishEventSent = new();

    public bool RaceStarted => raceStarted;

    private void Awake()
    {
        if (raceSpline != null)
            raceSpline.RebuildSamples();
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        for (int i = 0; i < participants.Count; i++)
        {
            RaceParticipant p = participants[i];
            if (p == null || p.finished)
                continue;

            // Always allow progress reading if you want HUD markers/placement to still exist,
            // but only advance timers and lap progression after race has started.
            if (raceSpline.TryGetDirectionalProgress(p.Target.position, out float progress01, out _))
            {
                p.previousProgress01 = p.progress01;
                p.progress01 = progress01;

                if (raceStarted)
                {
                    p.TickTimers(dt);
                    HandleLapLogic(p);
                    p.totalProgress = p.currentLap + p.progress01;
                }
                else
                {
                    // Before race start, keep everyone at lap 0 progress for standings/timer logic.
                    p.totalProgress = 0f;
                }
            }
        }

        UpdatePositions();
    }

    public void StartRace()
    {
        if (raceStarted)
            return;

        raceStarted = true;
        OnRaceStarted?.Invoke();
    }

    public void StopRace()
    {
        raceStarted = false;
    }

    private void HandleLapLogic(RaceParticipant p)
    {
        if (p.progress01 >= lapArmThreshold)
            p.lapArmed = true;

        bool wrappedToStart = p.lapArmed &&
                              p.previousProgress01 > lapArmThreshold &&
                              p.progress01 < lapTriggerThreshold;

        if (!wrappedToStart)
            return;

        p.lapArmed = false;
        p.CompleteLap();

        if (p.currentLap >= totalLaps)
        {
            p.finished = true;
            p.totalProgress = totalLaps;

            if (!finishEventSent.Contains(p))
            {
                finishEventSent.Add(p);
                OnParticipantFinished?.Invoke(p);

                if (p == playerParticipant)
                    OnPlayerFinished?.Invoke(p);
            }
        }
    }

    private void UpdatePositions()
    {
        List<RaceParticipant> valid = participants
            .Where(p => p != null)
            .OrderByDescending(p => p.finished ? totalLaps + 1f : p.totalProgress)
            .ThenBy(p => p.finished ? p.totalRaceTime : float.MaxValue)
            .ToList();

        for (int i = 0; i < valid.Count; i++)
            valid[i].racePosition = i + 1;
    }

    public float GetRemainingProgressToFinish(RaceParticipant p)
    {
        if (p == null || p.finished)
            return 0f;

        float lapsRemainingAfterCurrent = Mathf.Max(0, totalLaps - 1 - p.currentLap);
        return (1f - p.progress01) + lapsRemainingAfterCurrent;
    }

    public int GetLapsRemaining(RaceParticipant p)
    {
        if (p == null)
            return 0;

        return Mathf.Max(0, totalLaps - p.currentLap);
    }

    public string FormatTime(float timeSeconds)
    {
        int minutes = Mathf.FloorToInt(timeSeconds / 60f);
        float seconds = timeSeconds % 60f;
        return $"{minutes:00}:{seconds:00.000}";
    }
}