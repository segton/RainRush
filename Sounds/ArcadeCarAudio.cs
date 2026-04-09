
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Standalone audio companion for ArcadeCarControllerBase.
/// Attach to the same GameObject as the car controller (or a child).
/// All clips are assigned in the Inspector — nothing is hardcoded here.
///
/// Each sound layer is fully self-contained: its own clip, volume envelope,
/// pitch range, fade rates, and optional mixer group override.
///
/// LAYER TYPES
///  Loop  — plays continuously while its condition is true, fades in/out.
///  Shoot — fires a one-shot on the frame its trigger fires; no fade-out.
///
/// BOOST NOTE
/// The boost "shoot" layer fires once at boost start and runs to completion.
/// It does NOT get blended down when the state changes — set its fadeOutRate
/// to 0 and give it a short, punchy clip.  The boost loop layer (if assigned)
/// fades in while boosting and fades out normally when boost ends.
/// </summary>
public class ArcadeCarAudio : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────────────
    // Serialisable layer types
    // ─────────────────────────────────────────────────────────────────────────

    public enum LayerType { Loop, Shoot }

    [System.Serializable]
    public class SoundLayer
    {
        [Tooltip("Label shown in the Inspector — has no runtime effect.")]
        public string label = "Layer";

        [Tooltip("Loop = plays while condition is active, fades in and out.\n" +
                 "Shoot = fires once when the condition becomes true; ignores fade-out.")]
        public LayerType type = LayerType.Loop;

        public AudioClip clip;

        [Tooltip("Override the global SFX mixer group for this layer only. " +
                 "Leave empty to use the global group.")]
        public AudioMixerGroup mixerGroupOverride;

        [Header("Volume")]
        [Range(0f, 1f)]
        [Tooltip("Peak volume this layer can reach (before any runtime scaling).")]
        public float baseVolume = 1f;

        [Tooltip("Seconds to reach full volume from silence (Loop only).")]
        public float fadeInTime = 0.1f;

        [Tooltip("Seconds to reach silence from full volume (Loop only). " +
                 "Set to 0 on the Boost Shoot layer so it always plays through.")]
        public float fadeOutTime = 0.2f;

        [Header("Pitch")]
        public float minPitch = 0.9f;
        public float maxPitch = 1.1f;

        [Tooltip("Optional AnimationCurve that maps a 0-1 drive value to pitch. " +
                 "Leave flat if you want the simple min/max lerp.")]
        public AnimationCurve pitchCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("Runtime (read-only debug)")]
        [Range(0f, 1f)] public float debugCurrentVolume;

        // ── Internal runtime state ─────────────────────────────────────
        [HideInInspector] public AudioSource source;
        [HideInInspector] public float currentVolume;   // 0-1, smoothly faded
        [HideInInspector] public bool lastTrigger;     // for edge detection on Shoot layers
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Inspector
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Car Reference")]
    public ArcadeCarControllerBase car;

    [Header("Global SFX Mixer Group")]
    [Tooltip("All layers route here unless they have their own mixerGroupOverride.")]
    public AudioMixerGroup sfxMixerGroup;

    // ── Sound layers ──────────────────────────────────────────────────────────

    [Header("Engine (Loop)")]
    [Tooltip("Idle/running engine — always audible while grounded and moving.")]
    public SoundLayer engine = new SoundLayer
    {
        label = "Engine",
        type = LayerType.Loop,
        baseVolume = 0.9f,
        fadeInTime = 0.3f,
        fadeOutTime = 0.5f,
        minPitch = 0.7f,
        maxPitch = 1.3f,
    };

    [Header("Throttle (Loop)")]
    [Tooltip("Extra engine whine or turbo intake — fades in while throttle is held.")]
    public SoundLayer throttle = new SoundLayer
    {
        label = "Throttle",
        type = LayerType.Loop,
        baseVolume = 0.55f,
        fadeInTime = 0.15f,
        fadeOutTime = 0.35f,
        minPitch = 0.85f,
        maxPitch = 1.25f,
    };

    [Header("Brake (Loop)")]
    [Tooltip("Tyre squeal while braking.")]
    public SoundLayer brake = new SoundLayer
    {
        label = "Brake",
        type = LayerType.Loop,
        baseVolume = 0.6f,
        fadeInTime = 0.05f,
        fadeOutTime = 0.25f,
        minPitch = 0.9f,
        maxPitch = 1.1f,
    };

    [Header("Drift (Loop)")]
    [Tooltip("Continuous tyre scrub while drifting. " +
             "Pitch and volume track carve amount.")]
    public SoundLayer drift = new SoundLayer
    {
        label = "Drift",
        type = LayerType.Loop,
        baseVolume = 0.8f,
        fadeInTime = 0.08f,
        fadeOutTime = 0.4f,
        minPitch = 0.8f,
        maxPitch = 1.2f,
    };

    [Header("Drift Charge Hum (Loop)")]
    [Tooltip("Low hum that builds as the blue bar fills. " +
             "Volume and pitch track charge stage (0-2).")]
    public SoundLayer driftChargeHum = new SoundLayer
    {
        label = "DriftChargeHum",
        type = LayerType.Loop,
        baseVolume = 0.5f,
        fadeInTime = 0.2f,
        fadeOutTime = 0.3f,
        minPitch = 0.7f,
        maxPitch = 1.1f,
    };

    [Header("Boost Shoot (one-shot on boost start)")]
    [Tooltip("Sharp, punchy sound fired once the instant boost is activated.\n" +
             "Set fadeOutTime = 0 so it is NEVER cut short. " +
             "Keep the clip short (< 0.5 s).")]
    public SoundLayer boostShoot = new SoundLayer
    {
        label = "BoostShoot",
        type = LayerType.Shoot,
        baseVolume = 1f,
        fadeInTime = 0f,
        fadeOutTime = 0f,   // intentionally no fade-out — plays through fully
        minPitch = 1f,
        maxPitch = 1f,
    };

    [Header("Boost Loop")]
    [Tooltip("Continuous whoosh/turbo sound while boosting.")]
    public SoundLayer boostLoop = new SoundLayer
    {
        label = "BoostLoop",
        type = LayerType.Loop,
        baseVolume = 0.7f,
        fadeInTime = 0.1f,
        fadeOutTime = 0.6f,   // intentionally slow fade-out so boost hangs in the air
        minPitch = 1.0f,
        maxPitch = 1.2f,
    };

    [Header("Drift Release (one-shot on drift end)")]
    [Tooltip("Short tyre squeal when the drift key is released.")]
    public SoundLayer driftRelease = new SoundLayer
    {
        label = "DriftRelease",
        type = LayerType.Shoot,
        baseVolume = 0.65f,
        fadeInTime = 0f,
        fadeOutTime = 0f,
        minPitch = 0.9f,
        maxPitch = 1.05f,
    };

    [Header("Drift Boost Release (one-shot when boost is consumed from blue bar)")]
    [Tooltip("Charged-up release pop when blue bar boost is spent.")]
    public SoundLayer driftBoostRelease = new SoundLayer
    {
        label = "DriftBoostRelease",
        type = LayerType.Shoot,
        baseVolume = 0.9f,
        fadeInTime = 0f,
        fadeOutTime = 0f,
        minPitch = 1.0f,
        maxPitch = 1.0f,
    };

    [Header("Wall Impact (one-shot on wall hit)")]
    [Tooltip("Impact hit sound fired when colliding with walls.")]
    public SoundLayer wallImpact = new SoundLayer
    {
        label = "WallImpact",
        type = LayerType.Shoot,
        baseVolume = 0.85f,
        fadeInTime = 0f,
        fadeOutTime = 0f,
        minPitch = 0.95f,
        maxPitch = 1.05f,
    };

    // ─────────────────────────────────────────────────────────────────────────
    // Runtime state (not shown in Inspector)
    // ─────────────────────────────────────────────────────────────────────────

    private bool prevDrifting;
    private bool prevBoosting;
    private bool prevBoostingFromCharge; // true if last boost was a blue-bar spend
    private int prevDriftCharge;        // used to detect charge spend

    // ─────────────────────────────────────────────────────────────────────────
    // Unity lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (car == null)
            car = GetComponentInParent<ArcadeCarControllerBase>();

        InitLayer(ref engine);
        InitLayer(ref throttle);
        InitLayer(ref brake);
        InitLayer(ref drift);
        InitLayer(ref driftChargeHum);
        InitLayer(ref boostShoot);
        InitLayer(ref boostLoop);
        InitLayer(ref driftRelease);
        InitLayer(ref driftBoostRelease);
        InitLayer(ref wallImpact);
    }

    private void Update()
    {
        if (car == null)
            return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        CollectState(
            out float speed01,
            out float throttleInput,
            out float brakeInput,
            out bool grounded,
            out bool nowDrifting,
            out float carve01,
            out float charge01,
            out bool nowBoosting,
            out bool boostJustStarted,
            out bool driftBoostJustReleased,
            out bool driftJustEnded
        );

        // ── Engine ────────────────────────────────────────────────────────────
        // Always active while grounded; pitch scales with speed.
        UpdateLoop(ref engine, grounded, speed01, dt);

        // ── Throttle ─────────────────────────────────────────────────────────
        float throttleDrive = grounded ? throttleInput * speed01 : 0f;
        UpdateLoop(ref throttle, grounded && throttleInput > 0.02f, throttleDrive, dt);

        // ── Brake ────────────────────────────────────────────────────────────
        float brakeDrive = grounded ? brakeInput * speed01 : 0f;
        UpdateLoop(ref brake, grounded && brakeInput > 0.02f && speed01 > 0.05f, brakeDrive, dt);

        // ── Drift ────────────────────────────────────────────────────────────
        // Pitch and volume track carve depth.
        UpdateLoop(ref drift, nowDrifting, carve01, dt);

        // ── Drift charge hum ─────────────────────────────────────────────────
        // Audible only once stage 1 is reached; intensity tracks charge01.
        bool chargeActive = nowDrifting && car.CurrentDriftChargeStage >= 1;
        float chargeDrive = chargeActive ? Mathf.Clamp01(charge01 * 1.5f - 0.35f) : 0f;
        UpdateLoop(ref driftChargeHum, chargeActive, chargeDrive, dt);

        // ── Boost loop ───────────────────────────────────────────────────────
        UpdateLoop(ref boostLoop, nowBoosting, speed01, dt);

        // ── One-shots ────────────────────────────────────────────────────────
        if (boostJustStarted)
            FireShoot(ref boostShoot);

        if (driftJustEnded)
            FireShoot(ref driftRelease);

        if (driftBoostJustReleased)
            FireShoot(ref driftBoostRelease);

        // ── Debug readback ───────────────────────────────────────────────────
        engine.debugCurrentVolume = engine.currentVolume;
        throttle.debugCurrentVolume = throttle.currentVolume;
        brake.debugCurrentVolume = brake.currentVolume;
        drift.debugCurrentVolume = drift.currentVolume;
        driftChargeHum.debugCurrentVolume = driftChargeHum.currentVolume;
        boostLoop.debugCurrentVolume = boostLoop.currentVolume;

        // ── Save previous states for next frame ──────────────────────────────
        prevDrifting = nowDrifting;
        prevBoosting = nowBoosting;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // State collection — all car reads go here
    // ─────────────────────────────────────────────────────────────────────────

    private void CollectState(
        out float speed01,
        out float throttleInput,
        out float brakeInput,
        out bool grounded,
        out bool nowDrifting,
        out float carve01,
        out float charge01,
        out bool nowBoosting,
        out bool boostJustStarted,
        out bool driftBoostJustReleased,
        out bool driftJustEnded)
    {
        float topSpeed = Mathf.Max(1f, car.baseMaxSpeed);
        speed01 = Mathf.Clamp01(car.CurrentSpeed / topSpeed);
        throttleInput = Mathf.Clamp01(car.CurrentInput.throttle);
        brakeInput = Mathf.Clamp01(car.CurrentInput.brake);
        grounded = car.IsGrounded;
        nowDrifting = car.IsDrifting && car.DriftLocked;
        carve01 = car.CurrentDriftCarve01;
        charge01 = Mathf.Clamp01(car.CurrentDriftCharge / Mathf.Max(1f, car.maxDriftCharge));
        nowBoosting = car.IsBoosting;

        // Boost just started this frame
        boostJustStarted = nowBoosting && !prevBoosting;

        // Drift boost spend: charge was > 0 last frame and is now 0 while boost just started
        // (a blue-bar release sounds different from a green-bar boost)
        int prevCharge = prevDriftCharge;
        prevDriftCharge = car.CurrentDriftChargeStage;
        driftBoostJustReleased = boostJustStarted && prevCharge > 0 && car.CurrentDriftCharge < 1f;

        // Drift just ended (was drifting last frame, not now)
        driftJustEnded = prevDrifting && !nowDrifting;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Layer helpers
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Updates a Loop-type layer: fades volume in or out, drives pitch from drive01.
    /// drive01 (0-1) controls both the pitch position and the volume scale while active.
    /// </summary>
    private void UpdateLoop(ref SoundLayer layer, bool active, float drive01, float dt)
    {
        if (layer.source == null || layer.clip == null)
            return;

        // Ensure the source is actually playing (it may have been stopped externally)
        if (!layer.source.isPlaying)
            layer.source.Play();

        // ── Volume fade ───────────────────────────────────────────────────────
        float targetVolume = active ? layer.baseVolume : 0f;
        float fadeRate = active
            ? (layer.fadeInTime > 0f ? 1f / layer.fadeInTime : float.MaxValue)
            : (layer.fadeOutTime > 0f ? 1f / layer.fadeOutTime : float.MaxValue);

        layer.currentVolume = Mathf.MoveTowards(layer.currentVolume, targetVolume, fadeRate * dt);
        layer.source.volume = layer.currentVolume;

        // ── Pitch ─────────────────────────────────────────────────────────────
        float curveSample = layer.pitchCurve.Evaluate(Mathf.Clamp01(drive01));
        layer.source.pitch = Mathf.Lerp(layer.minPitch, layer.maxPitch, curveSample);
    }

    /// <summary>
    /// Fires a one-shot for a Shoot-type layer. Volume is always baseVolume;
    /// fadeOutTime is intentionally ignored — the clip plays to its natural end.
    /// Pitch is randomised within the layer's min/max range for variety.
    /// </summary>
    private void FireShoot(ref SoundLayer layer)
    {
        if (layer.source == null || layer.clip == null)
            return;

        layer.source.pitch = Random.Range(layer.minPitch, layer.maxPitch);
        layer.source.volume = layer.baseVolume;
        layer.source.PlayOneShot(layer.clip, layer.baseVolume);
    }

    /// <summary>
    /// Creates a dedicated child AudioSource for a layer, routed to the
    /// appropriate mixer group.
    /// </summary>
    private void InitLayer(ref SoundLayer layer)
    {
        if (layer.clip == null)
            return;

        GameObject go = new GameObject($"CarAudio_{layer.label}");
        go.transform.SetParent(transform, false);

        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = layer.clip;
        src.loop = layer.type == LayerType.Loop;
        src.volume = 0f;
        src.pitch = layer.minPitch;
        src.playOnAwake = false;
        src.spatialBlend = 1f;   // 2D — set to 1 if you want positional audio

        // Mixer routing: per-layer override wins, otherwise use the global group.
        AudioMixerGroup group = layer.mixerGroupOverride != null
            ? layer.mixerGroupOverride
            : sfxMixerGroup;

        if (group != null)
            src.outputAudioMixerGroup = group;

        if (layer.type == LayerType.Loop)
            src.Play();

        layer.source = src;
        layer.currentVolume = 0f;
        layer.lastTrigger = false;
    }

    public void PlayWallImpact(float impact01)
    {
        if (wallImpact.source == null || wallImpact.clip == null)
            return;

        wallImpact.source.pitch = Random.Range(wallImpact.minPitch, wallImpact.maxPitch);

        float volume = Mathf.Lerp(
            wallImpact.baseVolume * 0.4f,
            wallImpact.baseVolume,
            impact01
        );

        wallImpact.source.volume = 1f;
        wallImpact.source.PlayOneShot(wallImpact.clip, volume);
    }
}