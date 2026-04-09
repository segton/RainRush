using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RaceHUD : MonoBehaviour
{
    [Header("Position Colors")]
    public bool colorizePositionText = true;
    public Color firstPlaceColor = new Color(1f, 0.84f, 0f, 1f);          // gold
    public Color secondPlaceColor = new Color(0.82f, 0.84f, 0.87f, 1f);   // silver
    public Color thirdPlaceColor = new Color(0.80f, 0.50f, 0.20f, 1f);    // bronze
    public Color otherPlaceColor = new Color(0.58f, 0.66f, 0.78f, 1f);    // bluish gray

    [Header("References")]
    public RaceTracker raceTracker;
    public RaceParticipant playerParticipant;
    public SimpleSplineRace raceSpline;

    [Header("Text UI")]
    public TMP_Text positionText;
    public TMP_Text lapText;
    public TMP_Text lapTimeText;
    public TMP_Text totalTimeText;
    public TMP_Text lastLapText;
    public TMP_Text wrongWayText;

    [Header("Lap Delta UI")]
    public TMP_Text lapDeltaText;
    public float lapDeltaShowDuration = 3f;
    public string lapDeltaFasterPrefix = "-";
    public string lapDeltaSlowerPrefix = "+";
    public Color lapDeltaFasterColor = Color.green;
    public Color lapDeltaSlowerColor = Color.red;
    public Color lapDeltaEqualColor = Color.white;
    public float lapDeltaEqualThreshold = 0.001f;

    [Header("Track Progress Bar")]
    public RectTransform trackBarRect;
    public RectTransform playerMarker;
    public RectTransform aiMarkerPrefab;
    public Image playerProgressFill;

    [Header("Track Marker Motion")]
    public bool smoothMarkers = true;
    public float markerLerpSpeed = 14f;

    [Header("Marker Colors")]
    public bool updateMarkerColorsEveryFrame = false;

    [Header("Wrong Way")]
    public bool showWrongWay = true;
    public float wrongWayMinSpeed = 4f;
    [Range(-1f, 1f)] public float wrongWayDotThreshold = -0.35f;
    public float wrongWayShowDelay = 0.35f;

    private readonly List<RaceParticipant> aiParticipants = new();
    private readonly List<RectTransform> aiMarkers = new();
    private readonly Dictionary<RaceParticipant, float> displayedProgress = new();

    private float displayedPlayerProgress;
    private float wrongWayTimer;

    private int lastSeenLapForDelta = -1;
    private float lastShownLapTime = -1f;
    private float lapDeltaHideTimer;

    private void Start()
    {
        BuildAIMarkers();
        ApplyMarkerColors();

        if (wrongWayText != null)
            wrongWayText.gameObject.SetActive(false);

        if (lapDeltaText != null)
            lapDeltaText.gameObject.SetActive(false);

        if (playerParticipant != null)
        {
            displayedPlayerProgress = Mathf.Repeat(playerParticipant.progress01, 1f);
            displayedProgress[playerParticipant] = displayedPlayerProgress;
            lastSeenLapForDelta = playerParticipant.currentLap;
        }

        RefreshAllInstant();
    }

    private void OnEnable()
    {
        RefreshAllInstant();
    }

    private void Update()
    {
        if (raceTracker == null || playerParticipant == null)
            return;

        UpdateTextHUD();
        UpdateLapDelta();
        UpdateTrackBar();
        UpdateWrongWay();

        if (updateMarkerColorsEveryFrame)
            ApplyMarkerColors();
    }

    [ContextMenu("Rebuild AI Markers")]
    public void RebuildMarkers()
    {
        BuildAIMarkers();
        ApplyMarkerColors();
        RefreshAllInstant();
    }

    [ContextMenu("Refresh Marker Colors")]
    public void RefreshMarkerColors()
    {
        ApplyMarkerColors();
    }

    private void BuildAIMarkers()
    {
        aiParticipants.Clear();

        foreach (RectTransform marker in aiMarkers)
        {
            if (marker != null)
                Destroy(marker.gameObject);
        }

        aiMarkers.Clear();
        displayedProgress.Clear();

        if (raceTracker == null || aiMarkerPrefab == null || trackBarRect == null)
            return;

        foreach (RaceParticipant participant in raceTracker.participants)
        {
            if (participant == null || participant == playerParticipant)
                continue;

            aiParticipants.Add(participant);

            RectTransform marker = Instantiate(aiMarkerPrefab, trackBarRect);
            marker.gameObject.SetActive(true);
            aiMarkers.Add(marker);

            displayedProgress[participant] = Mathf.Repeat(participant.progress01, 1f);
        }
    }

    private void ApplyMarkerColors()
    {
        if (playerParticipant != null && playerMarker != null)
        {
            Image playerImage = playerMarker.GetComponent<Image>();
            if (playerImage != null)
                playerImage.color = playerParticipant.indicatorColor;
        }

        int count = Mathf.Min(aiParticipants.Count, aiMarkers.Count);
        for (int i = 0; i < count; i++)
        {
            RaceParticipant ai = aiParticipants[i];
            RectTransform marker = aiMarkers[i];

            if (ai == null || marker == null)
                continue;

            Image img = marker.GetComponent<Image>();
            if (img != null)
                img.color = ai.indicatorColor;
        }
    }

    private void RefreshAllInstant()
    {
        UpdateTextHUD();
        UpdateLapDeltaInstant();
        UpdateTrackBarInstant();
        UpdateWrongWay();
        ApplyMarkerColors();
    }

    private Color GetPlacementColor(int place)
    {
        return place switch
        {
            1 => firstPlaceColor,
            2 => secondPlaceColor,
            3 => thirdPlaceColor,
            _ => otherPlaceColor
        };
    }

    private void UpdateTextHUD()
    {
        if (positionText != null)
        {
            positionText.text = Ordinal(playerParticipant.racePosition);

            if (colorizePositionText)
                positionText.color = GetPlacementColor(playerParticipant.racePosition);
        }

        if (lapText != null)
        {
            int displayLap = Mathf.Min(playerParticipant.currentLap + 1, raceTracker.totalLaps);
            lapText.text = $"LAP {displayLap}/{raceTracker.totalLaps}";
        }

        if (lapTimeText != null)
            lapTimeText.text = $"LAP TIME {raceTracker.FormatTime(playerParticipant.currentLapTime)}";

        if (totalTimeText != null)
            totalTimeText.text = $"TOTAL {raceTracker.FormatTime(playerParticipant.totalRaceTime)}";

        if (lastLapText != null)
        {
            if (playerParticipant.lastLapTime > 0f)
                lastLapText.text = $"LAST {raceTracker.FormatTime(playerParticipant.lastLapTime)}";
            else
                lastLapText.text = "LAST --:--.---";
        }
    }

    private void UpdateLapDelta()
    {
        if (lapDeltaText == null || playerParticipant == null)
            return;

        if (playerParticipant.currentLap > lastSeenLapForDelta)
        {
            TryShowLapDelta();
            lastSeenLapForDelta = playerParticipant.currentLap;
        }

        if (lapDeltaHideTimer > 0f)
        {
            lapDeltaHideTimer -= Time.deltaTime;

            if (lapDeltaHideTimer <= 0f)
                lapDeltaText.gameObject.SetActive(false);
        }
    }

    private void UpdateLapDeltaInstant()
    {
        if (lapDeltaText != null)
            lapDeltaText.gameObject.SetActive(false);

        lapDeltaHideTimer = 0f;

        if (playerParticipant != null)
            lastSeenLapForDelta = playerParticipant.currentLap;
    }

    private void TryShowLapDelta()
    {
        if (lapDeltaText == null || raceTracker == null || playerParticipant == null)
            return;

        float currentFinishedLapTime = playerParticipant.lastLapTime;

        if (currentFinishedLapTime <= 0f)
            return;

        if (lastShownLapTime <= 0f)
        {
            lastShownLapTime = currentFinishedLapTime;
            lapDeltaText.gameObject.SetActive(false);
            return;
        }

        float delta = currentFinishedLapTime - lastShownLapTime;
        lastShownLapTime = currentFinishedLapTime;

        lapDeltaText.gameObject.SetActive(true);
        lapDeltaHideTimer = lapDeltaShowDuration;

        if (Mathf.Abs(delta) <= lapDeltaEqualThreshold)
        {
            lapDeltaText.color = lapDeltaEqualColor;
            lapDeltaText.text = $"{raceTracker.FormatTime(0f)}";
            return;
        }

        bool slower = delta > 0f;
        float absDelta = Mathf.Abs(delta);

        lapDeltaText.color = slower ? lapDeltaSlowerColor : lapDeltaFasterColor;
        lapDeltaText.text = $"{(slower ? lapDeltaSlowerPrefix : lapDeltaFasterPrefix)}{raceTracker.FormatTime(absDelta)}";
    }

    private void UpdateTrackBar()
    {
        if (trackBarRect == null)
            return;

        float width = trackBarRect.rect.width;

        float targetPlayerProgress = Mathf.Repeat(playerParticipant.progress01, 1f);
        displayedPlayerProgress = smoothMarkers
            ? SmoothWrappedProgress(displayedPlayerProgress, targetPlayerProgress, markerLerpSpeed)
            : targetPlayerProgress;

        SetMarkerPosition(playerMarker, displayedPlayerProgress, width);

        if (playerProgressFill != null)
            playerProgressFill.fillAmount = displayedPlayerProgress;

        int markerCount = Mathf.Min(aiParticipants.Count, aiMarkers.Count);
        for (int i = 0; i < markerCount; i++)
        {
            RaceParticipant ai = aiParticipants[i];
            RectTransform marker = aiMarkers[i];

            if (ai == null || marker == null)
                continue;

            float targetProgress = Mathf.Repeat(ai.progress01, 1f);

            if (!displayedProgress.ContainsKey(ai))
                displayedProgress[ai] = targetProgress;

            float display = smoothMarkers
                ? SmoothWrappedProgress(displayedProgress[ai], targetProgress, markerLerpSpeed)
                : targetProgress;

            displayedProgress[ai] = display;
            SetMarkerPosition(marker, display, width);
        }
    }

    private void UpdateTrackBarInstant()
    {
        if (trackBarRect == null)
            return;

        float width = trackBarRect.rect.width;

        if (playerParticipant != null)
        {
            displayedPlayerProgress = Mathf.Repeat(playerParticipant.progress01, 1f);
            SetMarkerPosition(playerMarker, displayedPlayerProgress, width);

            if (playerProgressFill != null)
                playerProgressFill.fillAmount = displayedPlayerProgress;
        }

        int markerCount = Mathf.Min(aiParticipants.Count, aiMarkers.Count);
        for (int i = 0; i < markerCount; i++)
        {
            RaceParticipant ai = aiParticipants[i];
            RectTransform marker = aiMarkers[i];

            if (ai == null || marker == null)
                continue;

            float progress = Mathf.Repeat(ai.progress01, 1f);
            displayedProgress[ai] = progress;
            SetMarkerPosition(marker, progress, width);
        }
    }

    private void SetMarkerPosition(RectTransform marker, float progress01, float width)
    {
        if (marker == null)
            return;

        float x = Mathf.Lerp(0f, width, Mathf.Clamp01(progress01));
        Vector2 anchored = marker.anchoredPosition;
        anchored.x = x;
        marker.anchoredPosition = anchored;
    }

    private float SmoothWrappedProgress(float current, float target, float speed)
    {
        current = Mathf.Repeat(current, 1f);
        target = Mathf.Repeat(target, 1f);

        float delta = target - current;

        if (delta > 0.5f)
            delta -= 1f;
        else if (delta < -0.5f)
            delta += 1f;

        float next = current + delta * Mathf.Clamp01(Time.deltaTime * speed);
        return Mathf.Repeat(next, 1f);
    }

    private void UpdateWrongWay()
    {
        if (wrongWayText == null)
            return;

        if (!showWrongWay || raceSpline == null || playerParticipant == null || playerParticipant.finished)
        {
            wrongWayText.gameObject.SetActive(false);
            return;
        }

        Vector3 tangent = raceSpline.GetTangentFromDirectionalProgress(playerParticipant.progress01).normalized;
        Vector3 facing = playerParticipant.Target.forward;
        facing.y = 0f;
        facing.Normalize();

        float dot = Vector3.Dot(facing, tangent);

        bool wrongWay = dot < -0.5f;

        wrongWayText.gameObject.SetActive(wrongWay);

        if (wrongWay)
            wrongWayText.text = "WRONG WAY";

        Debug.Log($"WrongWay dot: {dot}");
    }

    private string Ordinal(int number)
    {
        if (number <= 0)
            return "-";

        int lastTwo = number % 100;
        if (lastTwo is 11 or 12 or 13)
            return number + "TH";

        return (number % 10) switch
        {
            1 => number + "ST",
            2 => number + "ND",
            3 => number + "RD",
            _ => number + "TH"
        };
    }
}