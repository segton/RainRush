using UnityEngine;
using Unity.Cinemachine;
using TMPro;

public class SplinePanCameraRig : MonoBehaviour
{
    [Header("Spline")]
    [SerializeField] private SimpleSplineRace raceSpline;

    [Header("Targets")]
    [SerializeField] private Transform followTarget;
    [SerializeField] private Transform lookTarget;

    [Header("Cinemachine Cameras")]
    [SerializeField] private CinemachineCamera splineCamera;
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private int activePriority = 20;
    [SerializeField] private int inactivePriority = 0;

    [Header("Motion")]
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool loop = true;
    [SerializeField] private float progress01;
    [SerializeField] private float speed = 0.08f;

    [Header("Follow Offset")]
    [SerializeField] private float sideOffset = -10f;
    [SerializeField] private float heightOffset = 6f;
    [SerializeField] private float backOffset = -4f;

    [Header("Look Target")]
    [SerializeField] private float lookAheadProgress = 0.05f;
    [SerializeField] private float lookSideOffset = -2f;
    [SerializeField] private float lookHeightOffset = 1.5f;

    [Header("Smoothing")]
    [SerializeField] private bool smoothMotion = true;
    [SerializeField] private float positionLerpSpeed = 6f;

    [Header("Intro Blink Text")]
    [SerializeField] private GameObject introTextRoot;
    [SerializeField] private TMP_Text introText;
    [SerializeField] private string introMessage = "PRESS ANY KEY";
    [SerializeField] private bool blinkTextOnStartOnly = true;
    [SerializeField] private float blinkInterval = 0.35f;
    [SerializeField] private bool useUnscaledTime = true;

    private bool isPlaying;
    private bool introTextConsumed;
    private bool introBlinkVisible = true;
    private float introBlinkTimer;

    public float Progress01 => progress01;
    public bool IsActive => splineCamera != null && splineCamera.Priority >= activePriority;

    private void Start()
    {
        isPlaying = playOnStart;
        UpdateTargetsInstant();

        if (introText != null)
            introText.text = introMessage;

        if (playOnStart)
            ActivateSplineCamera();
        else
            DeactivateSplineCamera();

        RefreshIntroTextImmediate();
    }

    private void Update()
    {
        if (raceSpline == null)
            return;

        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        if (isPlaying)
        {
            progress01 += speed * dt;

            if (loop)
                progress01 = Mathf.Repeat(progress01, 1f);
            else
                progress01 = Mathf.Clamp01(progress01);
        }

        UpdateTargets();
        UpdateIntroBlink(dt);
    }

    public void ActivateSplineCamera(bool play = true)
    {
        isPlaying = play;

        if (splineCamera != null)
            splineCamera.Priority = activePriority;

        if (playerCamera != null)
            playerCamera.Priority = inactivePriority;

        RefreshIntroTextImmediate();

        Debug.Log($"ActivateSplineCamera | spline={splineCamera?.name} prio={splineCamera?.Priority} | player={playerCamera?.name} prio={playerCamera?.Priority}");
    }

    public void DeactivateSplineCamera()
    {
        isPlaying = false;

        if (splineCamera != null)
            splineCamera.Priority = inactivePriority;

        if (playerCamera != null)
            playerCamera.Priority = activePriority;

        if (blinkTextOnStartOnly)
            introTextConsumed = true;

        HideIntroTextImmediate();

        Debug.Log($"DeactivateSplineCamera | spline={splineCamera?.name} prio={splineCamera?.Priority} | player={playerCamera?.name} prio={playerCamera?.Priority}");
    }

    public void Play()
    {
        isPlaying = true;
    }

    public void Stop()
    {
        isPlaying = false;
    }

    public void SetProgress(float value, bool snapInstant = true)
    {
        progress01 = Mathf.Repeat(value, 1f);

        if (snapInstant)
            UpdateTargetsInstant();
    }

    public void SetFromWorldPosition(Transform target, bool snapInstant = true)
    {
        if (target == null || raceSpline == null)
            return;

        if (raceSpline.TryGetDirectionalProgress(target.position, out float progress, out _))
            SetProgress(progress, snapInstant);
    }

    private void UpdateTargets()
    {
        Vector3 followPos = GetFollowPosition(progress01);
        Vector3 lookPos = GetLookPosition(progress01);

        float t = 1f - Mathf.Exp(-positionLerpSpeed * Time.unscaledDeltaTime);

        if (followTarget != null)
        {
            followTarget.position = smoothMotion
                ? Vector3.Lerp(followTarget.position, followPos, t)
                : followPos;
        }

        if (lookTarget != null)
        {
            lookTarget.position = smoothMotion
                ? Vector3.Lerp(lookTarget.position, lookPos, t)
                : lookPos;
        }
    }

    private void UpdateTargetsInstant()
    {
        Vector3 followPos = GetFollowPosition(progress01);
        Vector3 lookPos = GetLookPosition(progress01);

        if (followTarget != null)
            followTarget.position = followPos;

        if (lookTarget != null)
            lookTarget.position = lookPos;
    }

    private Vector3 GetFollowPosition(float progress)
    {
        Vector3 point = raceSpline.GetPointFromDirectionalProgress(progress);
        Vector3 tangent = raceSpline.GetTangentFromDirectionalProgress(progress).normalized;

        Vector3 up = Vector3.up;
        Vector3 side = Vector3.Cross(up, tangent).normalized;

        return point + side * sideOffset + up * heightOffset + tangent * backOffset;
    }

    private Vector3 GetLookPosition(float progress)
    {
        float lookProgress = Mathf.Repeat(progress + lookAheadProgress, 1f);

        Vector3 point = raceSpline.GetPointFromDirectionalProgress(lookProgress);
        Vector3 tangent = raceSpline.GetTangentFromDirectionalProgress(lookProgress).normalized;

        Vector3 up = Vector3.up;
        Vector3 side = Vector3.Cross(up, tangent).normalized;

        return point + side * lookSideOffset + up * lookHeightOffset;
    }

    private void UpdateIntroBlink(float dt)
    {
        if (!ShouldShowIntroText())
        {
            HideIntroTextImmediate();
            return;
        }

        if (introTextRoot != null && !introTextRoot.activeSelf)
            introTextRoot.SetActive(true);

        introBlinkTimer += dt;

        if (introBlinkTimer >= blinkInterval)
        {
            introBlinkTimer = 0f;
            introBlinkVisible = !introBlinkVisible;

            if (introText != null)
                introText.enabled = introBlinkVisible;
        }
    }

    private bool ShouldShowIntroText()
    {
        if (introTextRoot == null && introText == null)
            return false;

        if (!IsActive)
            return false;

        if (blinkTextOnStartOnly && introTextConsumed)
            return false;

        return true;
    }

    private void RefreshIntroTextImmediate()
    {
        if (!ShouldShowIntroText())
        {
            HideIntroTextImmediate();
            return;
        }

        introBlinkTimer = 0f;
        introBlinkVisible = true;

        if (introTextRoot != null)
            introTextRoot.SetActive(true);

        if (introText != null)
        {
            introText.text = introMessage;
            introText.enabled = true;
        }
    }

    private void HideIntroTextImmediate()
    {
        introBlinkTimer = 0f;
        introBlinkVisible = false;

        if (introText != null)
            introText.enabled = false;

        if (introTextRoot != null)
            introTextRoot.SetActive(false);
    }
}