using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Audio;

public class RaceFlowManager : MonoBehaviour
{
    public enum RaceFlowState
    {
        CameraPan,
        Countdown,
        Racing,
        Finished
    }

    [Header("UI")]
    [SerializeField] private GameObject raceHudRoot;
    [SerializeField] private RaceEndScreenUI endScreenUI;

    [Header("References")]
    [SerializeField] private RaceTracker raceTracker;
    [SerializeField] private InputActionReference startRaceAction;
    [SerializeField] private SplinePanCameraRig splinePanCameraRig;

    [Header("Participants")]
    [SerializeField] private List<ArcadeCarControllerBase> participants = new();

    [Header("Start Lights")]
    [SerializeField] private GameObject[] redLights = new GameObject[4];
    [SerializeField] private GameObject[] greenLights;

    [Header("Countdown Audio")]
    [SerializeField] private AudioSource countdownAudioSource;
    [SerializeField] private AudioClip redLightSfx;
    [SerializeField] private AudioClip greenLightSfx;
    [SerializeField] private AudioMixerGroup sfxMixerGroup;
    [SerializeField] private float redLightSfxVolume = 1f;
    [SerializeField] private float greenLightSfxVolume = 1f;

    [Header("Timing")]
    [SerializeField] private float delayBeforeStartInputAllowed = 0.25f;
    [SerializeField] private float preCountdownDelay = 0.5f;
    [SerializeField] private float redLightStepDuration = 0.6f;
    [SerializeField] private float greenLightDuration = 0.8f;

    [Header("Optional End Logic")]
    [SerializeField] private bool lockControlsWhenRaceEnds = true;

    public RaceFlowState CurrentState { get; private set; } = RaceFlowState.CameraPan;
    public bool HasRaceStarted => CurrentState == RaceFlowState.Racing;
    public bool HasRaceFinished => CurrentState == RaceFlowState.Finished;

    public event Action OnCountdownStarted;
    public event Action OnRaceStarted;
    public event Action OnRaceFinished;

    private readonly Dictionary<ArcadeCarControllerBase, ControllerStoredValues> storedValues = new();
    private bool countdownRunning;
    private bool startInputAllowed;

    [Serializable]
    private struct ControllerStoredValues
    {
        public float baseAcceleration;
        public float baseMaxSpeed;
    }

    private void Awake()
    {
        CacheParticipantsIfNeeded();
        LockAllParticipants();
        SetAllLightsOff();
        SetupCountdownAudioSource();

        if (raceHudRoot != null)
            raceHudRoot.SetActive(false);

        SetPanModeActive(true);
    }

    private void OnEnable()
    {
        if (startRaceAction != null && startRaceAction.action != null)
        {
            startRaceAction.action.Enable();
            startRaceAction.action.performed += OnStartRacePerformed;
        }

        if (raceTracker != null)
            raceTracker.OnPlayerFinished += HandlePlayerFinished;
    }

    private void OnDisable()
    {
        if (startRaceAction != null && startRaceAction.action != null)
        {
            startRaceAction.action.performed -= OnStartRacePerformed;
            startRaceAction.action.Disable();
        }

        if (raceTracker != null)
            raceTracker.OnPlayerFinished -= HandlePlayerFinished;
    }

    private void Start()
    {
        StartCoroutine(AllowStartInputAfterDelay());
    }

    private IEnumerator AllowStartInputAfterDelay()
    {
        startInputAllowed = false;
        yield return new WaitForSeconds(delayBeforeStartInputAllowed);
        startInputAllowed = true;
    }

    private void OnStartRacePerformed(InputAction.CallbackContext context)
    {
        if (!startInputAllowed)
            return;

        if (CurrentState != RaceFlowState.CameraPan)
            return;

        if (countdownRunning)
            return;

        StartCoroutine(BeginCountdownRoutine());
    }

    private IEnumerator BeginCountdownRoutine()
    {
        countdownRunning = true;
        CurrentState = RaceFlowState.Countdown;
        OnCountdownStarted?.Invoke();

        SetPanModeActive(false);

        if (raceHudRoot != null)
            raceHudRoot.SetActive(true);

        SetAllLightsOff();

        if (preCountdownDelay > 0f)
            yield return new WaitForSeconds(preCountdownDelay);

        for (int i = 0; i < redLights.Length; i++)
        {
            if (redLights[i] != null)
                redLights[i].SetActive(true);

            PlayCountdownSfx(redLightSfx, redLightSfxVolume);

            yield return new WaitForSeconds(redLightStepDuration);
        }

        SetGreenLights(true);
        PlayCountdownSfx(greenLightSfx, greenLightSfxVolume);

        if (raceTracker != null)
            raceTracker.StartRace();

        UnlockAllParticipants();

        CurrentState = RaceFlowState.Racing;
        OnRaceStarted?.Invoke();

        yield return new WaitForSeconds(greenLightDuration);

        SetAllLightsOff();
        countdownRunning = false;
    }

    private void LockSingleParticipant(ArcadeCarControllerBase controller)
    {
        if (controller == null)
            return;

        if (!storedValues.ContainsKey(controller))
        {
            storedValues.Add(controller, new ControllerStoredValues
            {
                baseAcceleration = controller.baseAcceleration,
                baseMaxSpeed = controller.baseMaxSpeed
            });
        }

        controller.SetControlsLocked(true);
        controller.baseAcceleration = 0f;
        controller.baseMaxSpeed = 0f;
    }

    private void HandlePlayerFinished(RaceParticipant player)
    {
        if (CurrentState == RaceFlowState.Finished)
            return;

        //CurrentState = RaceFlowState.Finished;
        // DO NOT change global race state
        // Keep race running for AI
        if (lockControlsWhenRaceEnds && player != null && player.Target != null)
        {
            ArcadeCarControllerBase finishedController = player.Target.GetComponent<ArcadeCarControllerBase>();
            if (finishedController != null)
                LockSingleParticipant(finishedController);
        }

        if (splinePanCameraRig != null && player != null && player.Target != null)
        {
            splinePanCameraRig.SetFromWorldPosition(player.Target, true);
            splinePanCameraRig.ActivateSplineCamera(true);
        }
        else
        {
            SetPanModeActive(true);
        }

        if (raceHudRoot != null)
            raceHudRoot.SetActive(false);

        if (endScreenUI != null)
            endScreenUI.ShowResults(raceTracker);

        OnRaceFinished?.Invoke();
    }

    private void CacheParticipantsIfNeeded()
    {
        if (participants == null)
            participants = new List<ArcadeCarControllerBase>();

        participants.RemoveAll(p => p == null);

        if (participants.Count == 0)
        {
            ArcadeCarControllerBase[] found = FindObjectsByType<ArcadeCarControllerBase>(FindObjectsSortMode.None);
            participants.AddRange(found);
        }

        storedValues.Clear();

        for (int i = 0; i < participants.Count; i++)
        {
            ArcadeCarControllerBase controller = participants[i];
            if (controller == null || storedValues.ContainsKey(controller))
                continue;

            storedValues.Add(controller, new ControllerStoredValues
            {
                baseAcceleration = controller.baseAcceleration,
                baseMaxSpeed = controller.baseMaxSpeed
            });
        }
    }

    private void LockAllParticipants()
    {
        for (int i = 0; i < participants.Count; i++)
        {
            ArcadeCarControllerBase controller = participants[i];
            if (controller == null)
                continue;

            controller.SetControlsLocked(true);

            if (!storedValues.ContainsKey(controller))
            {
                storedValues.Add(controller, new ControllerStoredValues
                {
                    baseAcceleration = controller.baseAcceleration,
                    baseMaxSpeed = controller.baseMaxSpeed
                });
            }

            controller.baseAcceleration = 0f;
            controller.baseMaxSpeed = 0f;
        }
    }

    private void UnlockAllParticipants()
    {
        for (int i = 0; i < participants.Count; i++)
        {
            ArcadeCarControllerBase controller = participants[i];
            if (controller == null)
                continue;

            if (!storedValues.TryGetValue(controller, out ControllerStoredValues values))
                continue;

            controller.baseAcceleration = values.baseAcceleration;
            controller.baseMaxSpeed = values.baseMaxSpeed;
            controller.SetControlsLocked(false);
        }
    }

    private void SetPanModeActive(bool active)
    {
        if (splinePanCameraRig != null)
        {
            if (active)
                splinePanCameraRig.ActivateSplineCamera(true);
            else
                splinePanCameraRig.DeactivateSplineCamera();
        }
    }

    private void SetAllLightsOff()
    {
        for (int i = 0; i < redLights.Length; i++)
        {
            if (redLights[i] != null)
                redLights[i].SetActive(false);
        }

        SetGreenLights(false);
    }

    private void SetGreenLights(bool active)
    {
        if (greenLights == null)
            return;

        for (int i = 0; i < greenLights.Length; i++)
        {
            if (greenLights[i] != null)
                greenLights[i].SetActive(active);
        }
    }

    private void SetupCountdownAudioSource()
    {
        if (countdownAudioSource == null)
        {
            countdownAudioSource = GetComponent<AudioSource>();
        }

        if (countdownAudioSource == null)
        {
            countdownAudioSource = gameObject.AddComponent<AudioSource>();
        }

        countdownAudioSource.playOnAwake = false;
        countdownAudioSource.loop = false;
        countdownAudioSource.spatialBlend = 0f;
        countdownAudioSource.ignoreListenerPause = true;

        if (sfxMixerGroup != null)
            countdownAudioSource.outputAudioMixerGroup = sfxMixerGroup;
    }

    private void PlayCountdownSfx(AudioClip clip, float volume)
    {
        if (countdownAudioSource == null || clip == null)
            return;

        countdownAudioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    public void ForceStartRace()
    {
        if (CurrentState != RaceFlowState.CameraPan || countdownRunning)
            return;

        StartCoroutine(BeginCountdownRoutine());
    }

    public void SetParticipants(List<ArcadeCarControllerBase> newParticipants)
    {
        participants = newParticipants ?? new List<ArcadeCarControllerBase>();
        CacheParticipantsIfNeeded();
    }
}