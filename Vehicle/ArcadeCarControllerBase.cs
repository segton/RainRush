using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public abstract class ArcadeCarControllerBase : MonoBehaviour
{
    [Header("Race State")]
    public bool controlsLocked = false;
    public bool freezeVelocityWhenLocked = true;


    [Header("References")]
    public SplineRoadMeshGenerator track;

    [Header("Collision Layers")]
    public LayerMask wallLayerMask;

    [Header("Optional Visual Wheels")]
    public Transform frontLeftWheelVisual;
    public Transform frontRightWheelVisual;
    public Transform rearLeftWheelVisual;
    public Transform rearRightWheelVisual;

    [Header("Track Assist")]
    public bool enableTrackAssist = true;
    public float trackHeadingAssist = 4f;
    public float trackCenteringStrength = 3f;
    public float trackCenteringMaxSpeed = 4f;
    public float trackAssistSteerFade = 0.45f;
    public float driftTrackAssistMultiplier = 0.2f;

    [SerializeField] protected float trackCenterOffset;
    [SerializeField] protected float trackAssistAmount;

    [Header("Input Ramp")]
    public float keyboardSteerBuildRate = 4.5f;
    public float keyboardSteerReleaseRate = 7f;

    [Header("Base Speed Model")]
    [Tooltip("Natural top speed from throttle only.")]
    public float baseMaxSpeed = 90f;

    [Tooltip("Low-speed acceleration strength.")]
    public float baseAcceleration = 72f;

    [Tooltip("Higher = acceleration falls off harder near base max speed.")]
    public float accelerationFalloffExponent = 2.25f;

    public float brakeStrength = 110f;
    public float coastDeceleration = 10f;
    public float dragOnGround = 0.01f;
    public float dragInAir = 0.05f;

    [Tooltip("Small speed scrub from steering at speed, outside drift.")]
    public float steeringSpeedScrub = 5.5f;

    [Header("Boost / Overcap")]
    [Tooltip("Temporary allowed speed ceiling during boost, before turbo bonuses.")]
    public float boostMaxSpeed = 128f;

    [Tooltip("Base boost acceleration before stage and speed scaling.")]
    public float boostAccelerationBonus = 80f;

    [Tooltip("How quickly speed above the allowed cap decays while throttle is held.")]
    public float overcapDecayWithThrottle = 5f;

    [Tooltip("How quickly speed above the allowed cap decays when throttle is not held.")]
    public float overcapDecayNoThrottle = 16f;

    [Tooltip("How quickly the allowed top speed returns to base max speed.")]
    public float allowedTopSpeedRelaxRate = 8f;

    [Tooltip("How quickly the allowed top speed rises toward boost speed.")]
    public float allowedTopSpeedBuildRate = 26f;

    [SerializeField] protected float currentAllowedTopSpeed;

    [Header("Reverse")]
    [Tooltip("Top speed while reversing.")]
    public float reverseMaxSpeed = 22f;

    [Tooltip("Acceleration strength while reversing.")]
    public float reverseAcceleration = 36f;

    [Tooltip("When forward speed is below this, brake can start engaging reverse.")]
    public float reverseEngageSpeedThreshold = 1.25f;

    [Tooltip("How quickly reverse speed returns to zero when brake is released.")]
    public float reverseCoastDeceleration = 14f;

    [Header("Turning")]
    public float lowSpeedYawRate = 170f;
    public float highSpeedYawRate = 82f;
    public float nearZeroSpeedTurnAssist = 110f;
    public float headingAlignSharpness = 7f;
    public float minTurnFactorAtTopSpeed = 0.55f;

    [Tooltip("How much wider drift yaw can go vs normal turning at full carve. 1 = same as normal, 2 = twice as wide.")]
    public float driftMaxYawMultiplier = 3.8f;

    [Tooltip("How quickly the drift yaw accumulates into lockedDriftForward when carve builds.")]
    public float driftYawBuildSharpness = 3.5f;

    [Header("Grip")]
    public float normalSideGrip = 16f;
    public float highSpeedGripBoost = 4f;

    [Header("Drift Lock / Slide")]
    [Tooltip("Minimum speed required to engage drift.")]
    public float driftMinSpeed = 18f;

    [Tooltip("While drift is held, steer above this threshold locks drift direction.")]
    public float driftEngageSteerThreshold = 0.08f;

    [Tooltip("Base shallow locked drift amount.")]
    [Range(0f, 1f)] public float lockedDriftAmount = 0.28f;

    [Tooltip("Forward speed preserved during shallow drift.")]
    public float shallowDriftForwardPreserve = 0.998f;

    [Tooltip("Initial body/slip angle when drift locks.")]
    public float driftEntrySlipAngle = 5.5f;

    [Tooltip("Maximum body/slip angle when carve is built.")]
    public float maxDriftSlipAngle = 60f;

    [Tooltip("How fast the body slip moves toward target while drifting.")]
    public float driftSlipSharpness = 10f;

    [Tooltip("How fast body slip angle returns to zero after drift ends, in degrees per second. Raise for snappier recovery, lower for a longer tail-out.")]
    public float driftRecoverySharpness = 35f;

    [Tooltip("How fast true carve builds if steer is kept held in drift direction.")]
    public float driftCarveBuildRate = 0.65f;

    [Tooltip("How fast carve dies when steer is released.")]
    public float driftCarveReleaseRate = 6.5f;

    [Tooltip("Base shallow lateral slide speed while drift is locked.")]
    public float driftLateralSpeed = 1.15f;

    [Tooltip("How tightly side speed follows drift slide target.")]
    public float driftSideGrip = 5.25f;

    [Tooltip("Tiny constant scrub for maintaining shallow drift.")]
    public float driftSpeedScrub = 0.35f;

    [Tooltip("Extra speed scrub only when carve builds.")]
    public float driftCarveSpeedScrub = 2.25f;

    [Tooltip("Tiny yaw factor while locked drift is active. Keeps drift from behaving like a normal turn.")]
    public float lockedDriftYawFactor = 0.035f;

    [Tooltip("Base lateral factor before carve adds more side movement.")]
    public float lockedDriftLateralFactor = 0.18f;

    [Header("Drift Exit Blend")]
    public float driftExitBlendTime = 0.30f;
    public float driftExitSideGripMultiplier = 0.55f;
    public float driftExitSlipRecoveryMultiplier = 0.65f;

    [SerializeField] protected float driftExitBlendTimer;
    [SerializeField] protected Vector3 driftExitForward;
    [SerializeField] protected float driftExitSideSpeed;

    [Header("Drift Exit Retention (unused  exit is handled by natural grip recovery)")]
    [HideInInspector] public float driftExitRetentionTime = 0f;
    [HideInInspector] public float driftExitSideDecay = 0f;
    [HideInInspector] public float driftExitSlipDecay = 0f;

    [SerializeField] protected float driftExitTimer;

    [Header("Drift Charge / Blue Bar")]
    public float maxDriftCharge = 100f;

    [Tooltip("Blue bar fills rapidly while drift stays active.")]
    public float driftChargeRate = 42f;

    [Tooltip("Small extra charge rate if steer is still being held.")]
    public float driftChargeStrongSteerBonus = 1.15f;

    public float driftChargeStage1 = 35f;
    public float driftChargeStage2 = 75f;

    [Header("Energy / Green Boost")]
    public float maxGreenEnergy = 100f;
    public float greenEnergyStart = 100f;
    public float greenBoostCost = 25f;
    public float greenBoostDuration = 1f;
    public float greenBoostCooldown = 2.5f;
    public float greenRegenDelay = 1.5f;
    public float greenRegenRate = 10f;

    [Header("Green Energy Gain")]
    public float greenGainRateWhileDrifting = 6f;
    public float greenGainRateWhileDriftCarving = 10f;
    public float greenGainOnDriftBoostUse = 12f;
    public float greenGainOnNormalBoostUse = 4f;

    [Header("Drift Boost Stage Multipliers")]
    public float driftBoostStage0Multiplier = 1f;
    public float driftBoostStage1Multiplier = 1.35f;
    public float driftBoostStage2Multiplier = 1.75f;

    [Tooltip("Extra allowed top speed granted by high stage drift boost.")]
    public float driftBoostStageTopSpeedBonus = 10f;

    [Tooltip("Boost is stronger at low speed and weaker at high speed.")]
    public float lowSpeedBoostExponent = 1.4f;

    [Header("Turbo Meter (Yellow Bar)")]
    public float maxTurboMeter = 100f;
    public float turboGainRate = 18f;
    public float turboDecayRate = 4f;
    public float turboTopSpeedBonus = 18f;
    public float turboAccelerationBonus = 22f;

    [Range(0.1f, 1f)]
    public float turboOvercapDecayMultiplier = 0.55f;

    [SerializeField] protected float currentTurboMeter;

    [Header("Grounding")]
    public float trackDetectDistance = 3f;
    public LayerMask trackMask = ~0;
    public float uprightAirStability = 2.5f;
    [Header("Ground Stick / Stability")]
    public float groundDownforceMin = 8f;
    public float groundDownforceMax = 60f;
    public float boostExtraDownforce = 30f;

    [Tooltip("Extra snap force that keeps the car pressed to the road when very close to it.")]
    public float groundSnapForce = 35f;

    [Tooltip("Only snap if the car is within this extra distance from the road.")]
    public float groundSnapDistance = 1.2f;



    [Header("Collision / Damage")]
    public float collisionSpeedLossMultiplier = 0.92f;
    public float collisionPushStrength = 1.2f;
    public float maxAngularVelocity = 1.2f;
    public float collisionGreenEnergyLoss = 10f;
    public float wallFrontSpeedLossMultiplier = 0.45f;
    public float wallInwardPushStrength = 7.5f;

    [Header("Wall Recovery Assist")]
    public float wallRecoveryAssistDuration = 0.45f;
    public float wallRecoveryHeadingAssist = 10f;
    public float wallRecoveryCenteringStrength = 8f;
    public float wallRecoverySteerOverrideStrength = 6f;
    public float wallBounceVelocity = 4.5f;
    public float wallBounceUpwardVelocity = 0.5f;
    [Tooltip("Reduce wall bounce so impacts slide instead of launching upward.")]
    public float wallVerticalVelocityDamping = 0.15f;
    protected bool wallContactActive;
    protected Vector3 wallContactInwardDir;
    protected float wallContactTimer;
    public float wallContactHoldTime = 0.08f;
    public float wallScrapeInwardForce = 14f;
    public float wallScrapeForwardAlign = 7f;
    public float wallScrapeSideDamping = 10f;
    public float wallScrapeMinForwardPreserve = 0.92f;

    [SerializeField] protected float wallRecoveryTimer;
    [SerializeField] protected Vector3 lastWallInwardDir;

    [Range(0f, 1f)]
    public float wallFrontImpactDotThreshold = 0.45f;

    [Header("Visual Steering")]
    public float maxVisualSteerAngle = 36f;
    public float visualSteerSharpness = 10f;

    [Header("Debug State")]
    [SerializeField] protected float currentSteerAmount;
    [SerializeField] protected float currentSpeed;
    [SerializeField] protected bool isGrounded;
    [SerializeField] protected bool isDrifting;
    [SerializeField] protected bool driftLocked;
    [SerializeField] protected bool isBoosting;
    [SerializeField] protected bool greenBoostActive;
    [SerializeField] protected float currentSlipAngle;
    [SerializeField] protected float currentVisualSteerAngle;
    [SerializeField] protected int driftDirection;
    [SerializeField] protected float currentDriftCarve01;
    [SerializeField] protected float currentDriftCharge;
    [SerializeField] protected int currentDriftChargeStage;
    [SerializeField] protected float currentGreenEnergy;
    [SerializeField] protected bool respawnRequested;
    [SerializeField] protected float greenBoostTimer;
    [SerializeField] protected float greenBoostCooldownTimer;
    [SerializeField] protected float greenRegenDelayTimer;
    [SerializeField] protected float currentBoostStageMultiplier = 1f;

    protected Rigidbody rb;
    protected ArcadeCarInput currentInput;
    protected RaycastHit groundHit;
    protected bool lastBoostInput;
    protected bool recentlyWallCrashed;
    protected Vector3 driftExitMoveDirection;
    protected float driftExitSlipAngleTarget;

    public bool IsGrounded => isGrounded;
    public bool IsDrifting => isDrifting;
    public bool DriftLocked => driftLocked;
    public bool IsBoosting => isBoosting;
    public float CurrentSpeed => currentSpeed;
    public float CurrentSpeedKmh => currentSpeed * 3.6f;
    public float DriftSlipAngle => currentSlipAngle;
    public float CurrentGreenEnergy => currentGreenEnergy;
    public float CurrentDriftCharge => currentDriftCharge;
    public int CurrentDriftChargeStage => currentDriftChargeStage;
    public float CurrentTurboMeter => currentTurboMeter;
    public bool RespawnRequested => respawnRequested;
    public ArcadeCarInput CurrentInput => currentInput;
    public Rigidbody Rigidbody => rb;
    public int DriftDirection => driftDirection;
    public float CurrentDriftCarve01 => currentDriftCarve01;
    public float CurrentVisualSteerAngle => currentVisualSteerAngle;
    public float CurrentBoostStageMultiplier => currentBoostStageMultiplier;
    public float CurrentAllowedTopSpeed => currentAllowedTopSpeed;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        rb.linearDamping = dragOnGround;
        rb.angularDamping = 0.5f;
        rb.centerOfMass = new Vector3(0f, -0.45f, 0f);

        currentGreenEnergy = Mathf.Clamp(greenEnergyStart, 0f, maxGreenEnergy);
        currentAllowedTopSpeed = baseMaxSpeed;
        currentTurboMeter = 0f;
        currentDriftCharge = 0f;
        currentDriftChargeStage = 0;
        currentBoostStageMultiplier = driftBoostStage0Multiplier;

        greenBoostActive = false;
        greenBoostTimer = 0f;
        greenBoostCooldownTimer = 0f;
        greenRegenDelayTimer = 0f;
        driftExitTimer = 0f;
        lastBoostInput = false;
        recentlyWallCrashed = false;
    }
    public virtual void SetControlsLocked(bool locked)
    {
        controlsLocked = locked;

        if (locked && freezeVelocityWhenLocked && rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
    protected virtual void Update()
    {
        currentInput = GetInput();
        UpdateVisualSteering();
        UpdateWheelVisuals();
    }

    protected virtual void FixedUpdate()
    {
        UpdateGrounding();

        

        UpdateSteeringInputFixed();
        UpdateDriftStateFixed();
        UpdateBoostAndEnergyFixed();

        if (wallRecoveryTimer > 0f)
            wallRecoveryTimer = Mathf.Max(0f, wallRecoveryTimer - Time.fixedDeltaTime);

        if (wallContactTimer > 0f)
            wallContactTimer = Mathf.Max(0f, wallContactTimer - Time.fixedDeltaTime);
        else
            wallContactActive = false;

        SimulateCarFixed();

        ApplyWallScrapeAssist();

        ApplyGroundStickForces();
        ApplyGroundSnap();
        ClampAngularVelocity();
        if (controlsLocked)
        {
            if (wallRecoveryTimer > 0f)
                wallRecoveryTimer = Mathf.Max(0f, wallRecoveryTimer - Time.fixedDeltaTime);

            ClampAngularVelocity();
            CheckRespawn();
            return;
        }
        CheckRespawn();
    }

    protected abstract ArcadeCarInput GetInput();

    protected virtual void UpdateGrounding()
    {
        Vector3 origin = transform.position + transform.up * 0.6f;

        isGrounded = Physics.Raycast(
            origin,
            -transform.up,
            out groundHit,
            trackDetectDistance,
            trackMask,
            QueryTriggerInteraction.Ignore
        );

        rb.linearDamping = isGrounded ? dragOnGround : dragInAir;
    }

    // Separate smoothed input used only inside locked drift  does not affect normal turning.
    protected float driftCarveSteer;
    protected Vector3 lockedDriftForward;
    protected Vector3 driftExitVelocity;   // raw planar velocity captured at drift exit frame
    protected bool driftJustExited;        // true for exactly one FixedUpdate after drift ends

    protected virtual void UpdateSteeringInputFixed()
    {
        float targetSteer = Mathf.Clamp(currentInput.steer, -1f, 1f);

        // While drift is locked we freeze the normal steer ramp so it cannot
        // bleed into normal-turn yaw or grip code.  The visual wheel still
        // reads currentSteerAmount for non-drift look, so we leave it at its
        // last pre-drift value rather than zeroing it.
        if (!isDrifting || !driftLocked)
        {
            float rate = Mathf.Abs(targetSteer) > Mathf.Abs(currentSteerAmount)
                ? keyboardSteerBuildRate
                : keyboardSteerReleaseRate;

            currentSteerAmount = Mathf.MoveTowards(
                currentSteerAmount,
                targetSteer,
                rate * Time.fixedDeltaTime
            );
        }

        // Always update the drift-specific carve steer (used only in the locked
        // drift branch).  It ramps smoothly so tap-steering feels intentional.
        {
            float rate = Mathf.Abs(targetSteer) > Mathf.Abs(driftCarveSteer)
                ? keyboardSteerBuildRate
                : keyboardSteerReleaseRate;

            driftCarveSteer = Mathf.MoveTowards(
                driftCarveSteer,
                targetSteer,
                rate * Time.fixedDeltaTime
            );
        }
        if (wallRecoveryTimer > 0f && track != null && isGrounded)
        {
            if (track.TryGetTrackAssistData(
                transform.position,
                out Vector3 trackCenter,
                out Vector3 trackForward,
                out Vector3 trackRight,
                out Vector3 trackUp,
                out float halfWidth))
            {
                Vector3 upAxis = groundHit.normal;
                trackForward = Vector3.ProjectOnPlane(trackForward, upAxis).normalized;
                trackRight = Vector3.ProjectOnPlane(trackRight, upAxis).normalized;

                if (trackForward.sqrMagnitude > 0.0001f && trackRight.sqrMagnitude > 0.0001f)
                {
                    float forwardDotRight = Vector3.Dot(transform.forward, trackRight);

                    // If car nose points away from road heading, bias steer back toward alignment.
                    float steerCorrection = Mathf.Clamp(-forwardDotRight, -1f, 1f);

                    float recovery01 = Mathf.Clamp01(wallRecoveryTimer / Mathf.Max(0.0001f, wallRecoveryAssistDuration));
                    currentSteerAmount = Mathf.Lerp(
                        currentSteerAmount,
                        steerCorrection,
                        1f - Mathf.Exp(-wallRecoverySteerOverrideStrength * recovery01 * Time.fixedDeltaTime)
                    );
                }
            }
        }
    }

    protected virtual void UpdateDriftStateFixed()
    {
        bool driftHeld = currentInput.drift;
        float steer = currentSteerAmount;
        float absSteer = Mathf.Abs(steer);

        // Use driftCarveSteer for the engage check  it ramps as soon as the steer
        // key is touched, so it's more reliable than currentSteerAmount at the exact
        // frame the drift key is pressed.
        float absCarveSteer = Mathf.Abs(driftCarveSteer);

        bool canStartDrift =
            isGrounded &&
            currentSpeed >= driftMinSpeed &&
            driftHeld &&
            absCarveSteer >= driftEngageSteerThreshold;

        if (!isDrifting)
        {
            if (canStartDrift)
            {
                isDrifting = true;
                driftLocked = true;
                driftDirection = driftCarveSteer >= 0f ? 1 : -1;
                currentDriftCarve01 = 0f;
                currentSlipAngle = driftDirection * 1.5f; // start at idle slip angle
                driftExitTimer = 0f;

                // Snapshot the heading at entry  used as the fixed physics axis
                // during drift so transform.forward rotation doesn't feed back in.
                Vector3 up = isGrounded ? groundHit.normal : Vector3.up;
                lockedDriftForward = Vector3.ProjectOnPlane(transform.forward, up).normalized;
                if (lockedDriftForward.sqrMagnitude < 0.0001f)
                    lockedDriftForward = transform.forward;
            }
            else
            {
                driftLocked = false;
                currentDriftCarve01 = Mathf.MoveTowards(
                    currentDriftCarve01,
                    0f,
                    driftCarveReleaseRate * Time.fixedDeltaTime
                );

                // During the exit blend window, ease toward the idle slip angle first;
                // once the window expires, ease the rest of the way to zero.
                // MoveTowards gives a constant degrees/sec rate so wide-angle exits
                // unwind at the same speed as shallow ones  no sudden forward push.
                float slipTarget = 0f;
                float recoveryRate = driftRecoverySharpness;

                if (driftExitBlendTimer > 0f)
                {
                    // First stage: unwind toward the small idle angle, slower rate.
                    slipTarget = driftExitSlipAngleTarget;
                    recoveryRate *= driftExitSlipRecoveryMultiplier;
                }

                currentSlipAngle = Mathf.MoveTowards(
                    currentSlipAngle,
                    slipTarget,
                    recoveryRate * Time.fixedDeltaTime
                );
            }

            UpdateDriftChargeFixed(absSteer);
            return;
        }

        // Drop-out guard: use raw forwardSpeed (currentSpeed) not total planar speed.
        // Also require drift key held AND grounded; speed check uses a low floor so
        // normal speed scrub during the slide doesn't accidentally kill the drift.
        bool stillValid =
            driftHeld &&
            isGrounded &&
            currentSpeed >= driftMinSpeed * 0.35f;

        if (!stillValid)
        {
            currentDriftCharge = 0f;
            currentDriftChargeStage = 0;

            // Capture the actual world velocity RIGHT NOW before any axis switch
            // happens. SimulateCarFixed will write this back verbatim on the exit
            // frame instead of reprojecting onto the new (misaligned) axis.
            Vector3 exitUp = isGrounded ? groundHit.normal : Vector3.up;
            driftExitVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, exitUp);

            driftExitMoveDirection = driftExitVelocity.normalized;

            if (driftExitMoveDirection.sqrMagnitude < 0.0001f)
            {
                driftExitMoveDirection = lockedDriftForward.sqrMagnitude > 0.0001f
                    ? lockedDriftForward
                    : transform.forward;
            }

            driftJustExited = true;

            driftExitBlendTimer = driftExitBlendTime;
            driftExitForward = lockedDriftForward.sqrMagnitude > 0.0001f
                ? lockedDriftForward
                : transform.forward;

            // Capture direction BEFORE zeroing so the idle-angle target points the right way.
            float idleSlipAngles = 1.5f;
            driftExitSlipAngleTarget = driftDirection * idleSlipAngles;

            // Zero the slip angle immediately on exit.
            // If left at e.g. -28° (or a runaway value), rb.rotation keeps chasing a
            // heavily-rotated visualForward for several frames, making transform.forward
            // point the wrong way. That wrong direction bleeds into physicsReferenceForward
            // via forwardOnPlane, re-decomposing velocity onto skewed axes — killing speed
            // and snapping the car's direction. Zeroing is safe because driftJustExited
            // preserves the actual physics velocity independently for the first frame,
            // and the exit blend then holds physicsReferenceForward on exitMoveForward.
            currentSlipAngle = 0f;

            isDrifting = false;
            driftLocked = false;
            driftDirection = 0;
            currentDriftCarve01 = 0f;
            driftCarveSteer = 0f;
            return;
        }

        driftLocked = true;

        float sameDirectionHeld = Mathf.Max(0f, driftCarveSteer * driftDirection);

        float carveStartThreshold = 0.12f;   // was effectively 0.24
        float carveFullThreshold = 0.85f;   // reach strong carve before absolute max input

        if (sameDirectionHeld > carveStartThreshold)
        {
            float carveTarget = Mathf.InverseLerp(carveStartThreshold, carveFullThreshold, sameDirectionHeld);

            // Faster early build so holding the key feels immediately sharper
            float buildBoost = Mathf.Lerp(1.8f, 1.0f, currentDriftCarve01);
            float buildRate = driftCarveBuildRate * buildBoost;

            currentDriftCarve01 = Mathf.MoveTowards(
                currentDriftCarve01,
                carveTarget,
                buildRate * Time.fixedDeltaTime
            );
        }
        else
        {
            currentDriftCarve01 = Mathf.MoveTowards(
                currentDriftCarve01,
                0f,
                driftCarveReleaseRate * Time.fixedDeltaTime
            );
        }

        // Slip angle target:
        // - Idle (no steer held): tiny fixed angle, nearly invisible like reference game
        // - Steer held same direction: grows toward maxDriftSlipAngle with carve
        // - Steer released: snaps back to idle angle quickly
        float idleSlipAngle = 1.5f; // degrees  barely visible, like reference
        float activeSlipAngle = Mathf.Lerp(driftEntrySlipAngle, maxDriftSlipAngle, currentDriftCarve01);
        float slipBlend = Mathf.Clamp01(sameDirectionHeld / 0.25f); // 0 at idle, 1 when steer fully held
        float targetSlip = driftDirection * Mathf.Lerp(idleSlipAngle, activeSlipAngle, slipBlend);

        currentSlipAngle = Mathf.Lerp(
            currentSlipAngle,
            targetSlip,
            1f - Mathf.Exp(-driftSlipSharpness * Time.fixedDeltaTime)
        );

        // Safety clamp: ensure slip angle can never exceed the configured max,
        // regardless of any transient state that might have accumulated.
        currentSlipAngle = Mathf.Clamp(currentSlipAngle, -maxDriftSlipAngle, maxDriftSlipAngle);

        UpdateDriftChargeFixed(absSteer);
    }

    protected virtual void UpdateDriftChargeFixed(float absSteer)
    {
        if (isDrifting && driftLocked)
        {
            float chargeMultiplier = 1f;

            if (absSteer >= driftEngageSteerThreshold)
            {
                float steerBonus01 = Mathf.InverseLerp(driftEngageSteerThreshold, 0.65f, absSteer);
                chargeMultiplier = Mathf.Lerp(1f, driftChargeStrongSteerBonus, steerBonus01);
            }

            currentDriftCharge = Mathf.Min(
                maxDriftCharge,
                currentDriftCharge + driftChargeRate * chargeMultiplier * Time.fixedDeltaTime
            );
        }

        if (currentDriftCharge >= driftChargeStage2)
            currentDriftChargeStage = 2;
        else if (currentDriftCharge >= driftChargeStage1)
            currentDriftChargeStage = 1;
        else
            currentDriftChargeStage = 0;
    }

    protected virtual void UpdateBoostAndEnergyFixed()
    {
        bool boostPressedThisFrame = currentInput.boost && !lastBoostInput;
        lastBoostInput = currentInput.boost;

        if (greenBoostCooldownTimer > 0f)
            greenBoostCooldownTimer = Mathf.Max(0f, greenBoostCooldownTimer - Time.fixedDeltaTime);

        if (greenBoostTimer > 0f)
        {
            greenBoostTimer = Mathf.Max(0f, greenBoostTimer - Time.fixedDeltaTime);
            greenBoostActive = greenBoostTimer > 0f;
        }
        else
        {
            greenBoostActive = false;
        }

        if (boostPressedThisFrame)
        {
            bool useBlueBoost = currentDriftCharge > 0.01f;

            if (useBlueBoost)
            {
                if (currentDriftChargeStage >= 2)
                    currentBoostStageMultiplier = driftBoostStage2Multiplier;
                else if (currentDriftChargeStage >= 1)
                    currentBoostStageMultiplier = driftBoostStage1Multiplier;
                else
                    currentBoostStageMultiplier = driftBoostStage0Multiplier;

                greenBoostActive = true;
                greenBoostTimer = greenBoostDuration;
                greenBoostCooldownTimer = greenBoostCooldown;

                currentDriftCharge = 0f;
                currentDriftChargeStage = 0;
                RefillGreenEnergy(greenGainOnDriftBoostUse);
            }
            else if (!greenBoostActive &&
                     greenBoostCooldownTimer <= 0f &&
                     currentGreenEnergy >= greenBoostCost)
            {
                currentGreenEnergy = Mathf.Max(0f, currentGreenEnergy - greenBoostCost);
                greenBoostActive = true;
                greenBoostTimer = greenBoostDuration;
                greenBoostCooldownTimer = greenBoostCooldown;
                greenRegenDelayTimer = greenRegenDelay;
                currentBoostStageMultiplier = driftBoostStage0Multiplier;
            }
        }

        isBoosting = greenBoostActive;

        if (greenRegenDelayTimer > 0f)
            greenRegenDelayTimer = Mathf.Max(0f, greenRegenDelayTimer - Time.fixedDeltaTime);

        if (greenRegenDelayTimer <= 0f && !greenBoostActive)
        {
            currentGreenEnergy = Mathf.Min(
                maxGreenEnergy,
                currentGreenEnergy + greenRegenRate * Time.fixedDeltaTime
            );
        }
        if (isDrifting && driftLocked)
        {
            float driftGreenGain = greenGainRateWhileDrifting;

            if (currentDriftCarve01 > 0.05f)
            {
                driftGreenGain = Mathf.Lerp(
                    greenGainRateWhileDrifting,
                    greenGainRateWhileDriftCarving,
                    currentDriftCarve01
                );
            }

            currentGreenEnergy = Mathf.Min(
                maxGreenEnergy,
                currentGreenEnergy + driftGreenGain * Time.fixedDeltaTime
            );
        }

        if (isBoosting && !recentlyWallCrashed)
        {
            currentTurboMeter = Mathf.Min(
                maxTurboMeter,
                currentTurboMeter + turboGainRate * Time.fixedDeltaTime
            );
        }
        else
        {
            currentTurboMeter = Mathf.Max(
                0f,
                currentTurboMeter - turboDecayRate * Time.fixedDeltaTime
            );
        }

        recentlyWallCrashed = false;
    }

    protected virtual void ApplyGroundStickForces()
    {
        if (!isGrounded)
            return;

        float speed01 = Mathf.Clamp01(currentSpeed / Mathf.Max(1f, baseMaxSpeed));

        float downforce = Mathf.Lerp(groundDownforceMin, groundDownforceMax, speed01);

        if (isBoosting)
            downforce += boostExtraDownforce;

        // Push into the track normal. This should not directly reduce forward speed.
        Vector3 downDir = -groundHit.normal;
        rb.AddForce(downDir * downforce, ForceMode.Acceleration);
    }

    protected virtual void ApplyGroundSnap()
    {
        Vector3 origin = transform.position + transform.up * 0.5f;

        if (Physics.Raycast(
            origin,
            -transform.up,
            out RaycastHit snapHit,
            trackDetectDistance + groundSnapDistance,
            trackMask,
            QueryTriggerInteraction.Ignore))
        {
            // Only apply snap if close to the track and not already strongly moving upward.
            float upwardVel = Vector3.Dot(rb.linearVelocity, transform.up);

            if (upwardVel < 2f)
            {
                rb.AddForce(-transform.up * groundSnapForce, ForceMode.Acceleration);
            }
        }
    }

    protected virtual void SimulateCarFixed()
    {
        if (driftExitBlendTimer > 0f)
            driftExitBlendTimer = Mathf.Max(0f, driftExitBlendTimer - Time.fixedDeltaTime);

        float driftExit01 = driftExitBlendTime > 0.0001f
            ? Mathf.Clamp01(driftExitBlendTimer / driftExitBlendTime)
            : 0f;

        Vector3 upAxis = isGrounded ? groundHit.normal : Vector3.up;

        Vector3 velocity = rb.linearVelocity;
        Vector3 planarVelocity = Vector3.ProjectOnPlane(velocity, upAxis);
        float verticalVelocity = Vector3.Dot(velocity, upAxis);

        Vector3 forwardOnPlane = Vector3.ProjectOnPlane(transform.forward, upAxis).normalized;
        if (forwardOnPlane.sqrMagnitude < 0.0001f)
            forwardOnPlane = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (forwardOnPlane.sqrMagnitude < 0.0001f)
            forwardOnPlane = transform.forward;

        // During locked drift, use the heading that was snapshotted at drift entry
        // instead of transform.forward.  transform.forward is being rotated by
        // rb.rotation chasing visualForward (which has currentSlipAngle baked in),
        // so using it here creates a feedback loop that continuously spins the car.
        Vector3 physicsReferenceForward = forwardOnPlane;

        // Compute the exit-trajectory axis once here so the non-drift branch can also
        // use it for recomposition.  Without this, physicsForward would be built from
        // forwardOnPlane (the lagging transform.forward), which still carries the old
        // slip angle, making decomposition and recomposition use different axes and
        // bleeding speed away every frame via phantom side-speed.
        Vector3 exitBlendBase = forwardOnPlane;
        if (driftExit01 > 0f && driftExitMoveDirection.sqrMagnitude > 0.0001f)
        {
            Vector3 em = Vector3.ProjectOnPlane(driftExitMoveDirection, upAxis).normalized;
            if (em.sqrMagnitude < 0.0001f)
                em = Vector3.ProjectOnPlane(driftExitVelocity, upAxis).normalized;
            if (em.sqrMagnitude < 0.0001f)
                em = forwardOnPlane;
            exitBlendBase = em;
        }

        if (isDrifting && driftLocked && lockedDriftForward.sqrMagnitude > 0.0001f)
        {
            physicsReferenceForward = Vector3.ProjectOnPlane(lockedDriftForward, upAxis).normalized;
        }
        else if (driftExit01 > 0f)
        {
            // Keep physicsReferenceForward pinned to the actual exit trajectory for the
            // ENTIRE blend window. The old code blended toward forwardOnPlane, but
            // transform.forward lags behind because rb.rotation tracks visualForward slowly.
            // That lag means forwardOnPlane still carries the old slip offset, so blending
            // it in re-decomposed velocity onto skewed axes — producing phantom side-speed
            // that grip kills, wiping out forward speed and snapping the car direction.
            // Pinning to exitBlendBase means forwardSpeed ≈ total speed and sideSpeed ≈ 0
            // throughout the blend, so grip has nothing to cancel.
            physicsReferenceForward = exitBlendBase;
        }

        Vector3 rightOnPlane = Vector3.Cross(upAxis, physicsReferenceForward).normalized;

        float forwardSpeed = Vector3.Dot(planarVelocity, physicsReferenceForward);
        float sideSpeed = Vector3.Dot(planarVelocity, rightOnPlane);

        currentSpeed = Mathf.Abs(forwardSpeed);

        float baseSpeed01 = Mathf.Clamp01(currentSpeed / Mathf.Max(1f, baseMaxSpeed));
        float turnFactor = Mathf.Lerp(1f, minTurnFactorAtTopSpeed, baseSpeed01);

        float yawRate = Mathf.Lerp(lowSpeedYawRate, highSpeedYawRate, baseSpeed01);
        if (currentSpeed < 4f && isGrounded)
            yawRate += nearZeroSpeedTurnAssist;

        float throttleInput = Mathf.Clamp01(currentInput.throttle);
        float brakeInput = Mathf.Clamp01(currentInput.brake);
        float absSteer = Mathf.Abs(currentSteerAmount);

        float turbo01 = Mathf.Clamp01(currentTurboMeter / Mathf.Max(1f, maxTurboMeter));
        float stageTopSpeedBonus = greenBoostActive
            ? Mathf.Lerp(0f, driftBoostStageTopSpeedBonus, currentBoostStageMultiplier - 1f)
            : 0f;

        float currentBoostCap = boostMaxSpeed + turboTopSpeedBonus * turbo01 + stageTopSpeedBonus;
        float desiredAllowedTopSpeed = isBoosting ? currentBoostCap : baseMaxSpeed;
        float allowedRate = isBoosting ? allowedTopSpeedBuildRate : allowedTopSpeedRelaxRate;

        currentAllowedTopSpeed = Mathf.MoveTowards(
            currentAllowedTopSpeed,
            desiredAllowedTopSpeed,
            allowedRate * Time.fixedDeltaTime
        );

        bool wantsThrottle = throttleInput > 0.01f;
        bool wantsBrake = brakeInput > 0.01f;

        // BRAKE / REVERSE LOGIC
        if (wantsBrake)
        {
            // If still moving forward meaningfully, brake normally first.
            if (forwardSpeed > reverseEngageSpeedThreshold)
            {
                forwardSpeed = Mathf.MoveTowards(
                    forwardSpeed,
                    0f,
                    brakeStrength * brakeInput * Time.fixedDeltaTime
                );
            }
            else
            {
                // Only allow reverse if player is not asking for forward throttle.
                if (!wantsThrottle)
                {
                    float reverseSpeed01 = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Mathf.Max(0.01f, reverseMaxSpeed));
                    float reverseAccelFactor = 1f - Mathf.Pow(reverseSpeed01, accelerationFalloffExponent);
                    float accel = reverseAcceleration * reverseAccelFactor;

                    forwardSpeed -= accel * brakeInput * Time.fixedDeltaTime;
                    forwardSpeed = Mathf.Max(forwardSpeed, -reverseMaxSpeed);
                }
                else
                {
                    // If both are somehow pressed, favor stopping near zero.
                    forwardSpeed = Mathf.MoveTowards(
                        forwardSpeed,
                        0f,
                        brakeStrength * brakeInput * Time.fixedDeltaTime
                    );
                }
            }
        }
        else
        {
            // FORWARD THROTTLE
            if (wantsThrottle)
            {
                // If currently rolling backward, throttle first brakes that backward motion away.
                if (forwardSpeed < -0.1f)
                {
                    forwardSpeed = Mathf.MoveTowards(
                        forwardSpeed,
                        0f,
                        brakeStrength * throttleInput * Time.fixedDeltaTime
                    );
                }
                else
                {
                    float normalized = Mathf.Clamp01(Mathf.Max(0f, forwardSpeed) / Mathf.Max(0.01f, baseMaxSpeed));
                    float accelFactor = 1f - Mathf.Pow(normalized, accelerationFalloffExponent);

                    float accel = baseAcceleration * accelFactor;

                    if (isBoosting)
                    {
                        float boostSpeed01 = Mathf.Clamp01(Mathf.Max(0f, forwardSpeed) / Mathf.Max(1f, currentBoostCap));
                        float lowSpeedBoostFactor = 1f - Mathf.Pow(boostSpeed01, lowSpeedBoostExponent);

                        float boostAccel = boostAccelerationBonus + turboAccelerationBonus * turbo01;
                        boostAccel *= lowSpeedBoostFactor;
                        boostAccel *= currentBoostStageMultiplier;

                        accel += boostAccel;
                    }

                    forwardSpeed += accel * throttleInput * Time.fixedDeltaTime;
                }
            }
            else if (isGrounded)
            {
                float coastRate = forwardSpeed >= 0f
                    ? coastDeceleration
                    : reverseCoastDeceleration;

                forwardSpeed = Mathf.MoveTowards(
                    forwardSpeed,
                    0f,
                    coastRate * Time.fixedDeltaTime
                );
            }
        }

        Vector3 physicsForward = physicsReferenceForward;
        Vector3 physicsRight = rightOnPlane;

        if (!isDrifting || !driftLocked || driftDirection == 0)
        {
            float reverseSteerSign = forwardSpeed < -0.1f ? -1f : 1f;
            float yawStep = yawRate * currentSteerAmount * reverseSteerSign * turnFactor * Time.fixedDeltaTime;

            Quaternion yawRotation = Quaternion.AngleAxis(yawStep, upAxis);

            // During the exit blend, build physicsForward from the actual exit trajectory
            // (exitBlendBase) rather than forwardOnPlane.  forwardOnPlane = transform.forward
            // projected, which still lags behind the desired direction because rb.rotation
            // has slow heading-align sharpness.  Using forwardOnPlane here means
            // recomposition writes velocity in the wrong direction, creating a mismatch
            // with the decomposition axis (exitBlendBase) — that phantom side-speed is
            // then killed by grip every frame, draining all forward speed to zero.
            Vector3 yawBase = (driftExit01 > 0f) ? exitBlendBase : forwardOnPlane;
            physicsForward = (yawRotation * yawBase).normalized;
            physicsRight = Vector3.Cross(upAxis, physicsForward).normalized;

            float sideGrip = normalSideGrip + baseSpeed01 * highSpeedGripBoost;

            if (driftExit01 > 0f)
            {
                float gripScale = Mathf.Lerp(1f, driftExitSideGripMultiplier, driftExit01);
                sideGrip *= gripScale;
            }
            sideSpeed = Mathf.Lerp(
                sideSpeed,
                0f,
                1f - Mathf.Exp(-sideGrip * Time.fixedDeltaTime)
            );

            if (isGrounded && throttleInput > 0.01f)
            {
                float steerScrub = steeringSpeedScrub * absSteer * Mathf.Lerp(0.2f, 1f, baseSpeed01);
                forwardSpeed = Mathf.Max(0f, forwardSpeed - steerScrub * Time.fixedDeltaTime);
            }

            ApplyTrackAssist(ref physicsForward, ref physicsRight, ref sideSpeed, upAxis);
        }
        else
        {
            //  Locked drift: reference behaviour 
            // When drift is engaged but NO turn key is held, the car travels nearly
            // straight  only the visual body angle (currentSlipAngle) shows the drift.
            // sideSpeed target is effectively zero at idle drift.
            //
            // When the player HOLDS the same-direction turn key, carve builds:
            //   - sideSpeed target grows (car arcs sideways)
            //   - currentSlipAngle deepens (body tilts more)
            // Releasing the turn key collapses carve and sideSpeed back toward zero.

            float carve01 = currentDriftCarve01;
            float curvedCarve01 = Mathf.Pow(carve01, 1.6f);

            // How much same-direction steer is being held right now (0..1)
            float sameDir = Mathf.Clamp01(driftCarveSteer * driftDirection);

            //  Drift yaw: accumulate into lockedDriftForward 
            // Rather than applying yaw to physicsForward this frame only (which
            // would reset next frame when we re-read lockedDriftForward), we rotate
            // lockedDriftForward itself.  This permanently widens the arc  the
            // longer/harder the steer key is held, the tighter the corner becomes.
            //
            // At full carve the yaw rate is driftMaxYawMultiplier  normal yaw rate,
            // so drift turns CAN be wider than regular steering.
            if (sameDir > 0.05f && lockedDriftForward.sqrMagnitude > 0.0001f)
            {
                // Give held steer an immediate yaw contribution, then let carve deepen it.
                float heldYaw01 = Mathf.InverseLerp(0.05f, 1f, sameDir);
                float yawScale = Mathf.Lerp(0.18f, 1f, curvedCarve01) * heldYaw01;

                float driftYawStep = yawRate
                    * driftDirection
                    * driftMaxYawMultiplier
                    * yawScale
                    * turnFactor
                    * Time.fixedDeltaTime;

                float targetYawThisFrame = Mathf.Lerp(
                    0f,
                    driftYawStep,
                    1f - Mathf.Exp(-driftYawBuildSharpness * Time.fixedDeltaTime)
                );

                lockedDriftForward = Quaternion.AngleAxis(targetYawThisFrame, upAxis) * lockedDriftForward;
                lockedDriftForward = Vector3.ProjectOnPlane(lockedDriftForward, upAxis).normalized;
            }
            // driftLateralSpeed is the max side speed at full carve.
            float targetSideSpeed =
                driftDirection *
                driftLateralSpeed *
                Mathf.Lerp(0.35f, 1f, sameDir) *
                (lockedDriftLateralFactor + curvedCarve01 * 0.9f) *
                Mathf.Lerp(0.55f, 1f, baseSpeed01);

            // When steer released, decay sideSpeed back to zero faster than it built.
            float sideGripToUse = sameDir > 0.05f ? driftSideGrip : driftSideGrip * 2.5f;

            sideSpeed = Mathf.Lerp(
                sideSpeed,
                targetSideSpeed,
                1f - Mathf.Exp(-sideGripToUse * Time.fixedDeltaTime)
            );

            // Forward speed: minimal scrub at idle, more at full carve
            float speedScrub = driftSpeedScrub + driftCarveSpeedScrub * curvedCarve01;
            forwardSpeed = Mathf.Max(0f, forwardSpeed - speedScrub * Time.fixedDeltaTime);
        }

        // On drift exit: no forced snap or decay.
        // sideSpeed and slipAngle carry over naturally  the normal-mode grip
        // (normalSideGrip) and driftRecoverySharpness bleed them off organically
        // at whatever rate feels right without any artificial timer.
        if (!isDrifting && !driftLocked && lockedDriftForward.sqrMagnitude > 0.0001f)
        {
            // Clear the frozen heading once drift ends so next entry is clean.
            // We do this gradually over a couple of frames so there's no axis jump.
            Vector3 currentTransformFwd = Vector3.ProjectOnPlane(transform.forward, upAxis).normalized;
            if (currentTransformFwd.sqrMagnitude > 0.0001f)
            {
                lockedDriftForward = Vector3.Slerp(
                    lockedDriftForward,
                    currentTransformFwd,
                    1f - Mathf.Exp(-8f * Time.fixedDeltaTime)
                );

                // Once close enough, zero it so physicsReferenceForward switches cleanly
                if (Vector3.Dot(lockedDriftForward, currentTransformFwd) > 0.9998f)
                    lockedDriftForward = Vector3.zero;
            }
        }

        float activeOvercapDecay = Mathf.Lerp(
            overcapDecayWithThrottle,
            overcapDecayWithThrottle * turboOvercapDecayMultiplier,
            turbo01
        );

        if (forwardSpeed > currentAllowedTopSpeed)
        {
            float decay = throttleInput > 0.01f ? activeOvercapDecay : overcapDecayNoThrottle;
            forwardSpeed = Mathf.MoveTowards(
                forwardSpeed,
                currentAllowedTopSpeed,
                decay * Time.fixedDeltaTime
            );
        }

        Vector3 newPlanarVelocity = physicsForward * forwardSpeed + physicsRight * sideSpeed;

        if (driftJustExited)
        {
            // On the very first frame after drift ends, physicsReferenceForward has
            // just switched from lockedDriftForward back to transform.forward. Those
            // two axes can be far apart (wide drift angle), so forwardSpeed/sideSpeed
            // are meaningless � writing them back would snap the velocity.
            // Instead, preserve the exact velocity we had on the last drift frame.
            newPlanarVelocity = driftExitVelocity;
            driftJustExited = false;
        }

        rb.linearVelocity = newPlanarVelocity + upAxis * verticalVelocity;

        Vector3 visualForward = physicsForward;

        if (Mathf.Abs(currentSlipAngle) > 0.01f)
        {
            visualForward = Quaternion.AngleAxis(currentSlipAngle, upAxis) * physicsForward;
            visualForward = Vector3.ProjectOnPlane(visualForward, upAxis).normalized;

            if (visualForward.sqrMagnitude < 0.0001f)
                visualForward = physicsForward;
        }

        Quaternion targetRotation = isGrounded
            ? Quaternion.LookRotation(visualForward, upAxis)
            : Quaternion.LookRotation(
                Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized.sqrMagnitude > 0.0001f
                    ? Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized
                    : transform.forward,
                Vector3.up
            );

        // During locked drift, soften the rotation sharpness so the visual slip
        // angle (currentSlipAngle baked into visualForward above) settles smoothly
        // rather than fighting the physics heading every frame.
        float activeHeadingSharpness = (isDrifting && driftLocked)
            ? headingAlignSharpness * 0.35f
            : headingAlignSharpness;

        rb.rotation = Quaternion.Slerp(
            rb.rotation,
            targetRotation,
            1f - Mathf.Exp(-(isGrounded ? activeHeadingSharpness : uprightAirStability) * Time.fixedDeltaTime)
        );

        currentSpeed = forwardSpeed;
    }
    protected virtual float GetSpeedScaledTrackHeadingAssist()
    {
        float speed01 = Mathf.Clamp01(currentSpeed / Mathf.Max(1f, baseMaxSpeed));

        // Faster car = stronger desire to match the road heading.
        return Mathf.Lerp(trackHeadingAssist, trackHeadingAssist * 2.25f, speed01);
    }
    protected virtual void ApplyTrackAssist(
        ref Vector3 physicsForward,
        ref Vector3 physicsRight,
        ref float sideSpeed,
        Vector3 upAxis)
    {
        if (!enableTrackAssist || track == null || !isGrounded)
            return;

        if (!track.TryGetTrackAssistData(
                transform.position,
                out Vector3 trackCenter,
                out Vector3 trackForward,
                out Vector3 trackRight,
                out Vector3 trackUp,
                out float halfWidth))
            return;

        trackForward = Vector3.ProjectOnPlane(trackForward, upAxis).normalized;
        trackRight = Vector3.ProjectOnPlane(trackRight, upAxis).normalized;

        if (trackForward.sqrMagnitude < 0.0001f || trackRight.sqrMagnitude < 0.0001f)
            return;

        float steerFade = 1f - Mathf.Clamp01(Mathf.Abs(currentSteerAmount) / Mathf.Max(0.01f, trackAssistSteerFade));
        float driftFade = isDrifting ? driftTrackAssistMultiplier : 1f;
        float assist = steerFade * driftFade;

        trackAssistAmount = assist;
        if (assist <= 0.001f)
            return;

        Vector3 toCenter = trackCenter - transform.position;
        trackCenterOffset = Vector3.Dot(toCenter, trackRight);

        float activeHeadingAssist = GetSpeedScaledTrackHeadingAssist();
        float activeCenteringStrength = trackCenteringStrength;

        if (wallRecoveryTimer > 0f)
        {
            float recovery01 = Mathf.Clamp01(wallRecoveryTimer / Mathf.Max(0.0001f, wallRecoveryAssistDuration));
            activeHeadingAssist = Mathf.Max(activeHeadingAssist, wallRecoveryHeadingAssist * recovery01);
            activeCenteringStrength = Mathf.Max(activeCenteringStrength, wallRecoveryCenteringStrength * recovery01);
        }

        physicsForward = Vector3.Slerp(
            physicsForward,
            trackForward,
            1f - Mathf.Exp(-activeHeadingAssist * assist * Time.fixedDeltaTime)
        ).normalized;

        physicsRight = Vector3.Cross(upAxis, physicsForward).normalized;

        float desiredSideSpeed = Mathf.Clamp(
    trackCenterOffset * activeCenteringStrength,
    -trackCenteringMaxSpeed,
    trackCenteringMaxSpeed
);

        sideSpeed = Mathf.Lerp(
            sideSpeed,
            desiredSideSpeed,
            1f - Mathf.Exp(-activeCenteringStrength * assist * Time.fixedDeltaTime)
        );
    }

    protected virtual void UpdateVisualSteering()
    {
        float visualInput;

        if (isDrifting && driftLocked && driftDirection != 0)
        {
            float carveVisual = Mathf.Lerp(0.12f, 0.55f, currentDriftCarve01);
            visualInput = driftDirection * Mathf.Lerp(0.2f, carveVisual, currentDriftCarve01);
        }
        else
        {
            visualInput = currentSteerAmount;
        }

        float targetAngle = visualInput * maxVisualSteerAngle;

        currentVisualSteerAngle = Mathf.Lerp(
            currentVisualSteerAngle,
            targetAngle,
            1f - Mathf.Exp(-visualSteerSharpness * Time.deltaTime)
        );
    }

    protected virtual void UpdateWheelVisuals()
    {
        Quaternion steerRot = Quaternion.Euler(0f, currentVisualSteerAngle, 0f);

        if (frontLeftWheelVisual != null)
            frontLeftWheelVisual.localRotation = steerRot;

        if (frontRightWheelVisual != null)
            frontRightWheelVisual.localRotation = steerRot;
    }

    protected virtual void ClampAngularVelocity()
    {
        rb.angularVelocity = Vector3.ClampMagnitude(rb.angularVelocity, maxAngularVelocity);
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        ArcadeCarControllerBase otherCar = collision.collider.GetComponentInParent<ArcadeCarControllerBase>();
        if (otherCar != null && otherCar != this)
        {
            HandleCarCollision(collision);
            return;
        }

        int otherLayer = collision.collider.gameObject.layer;
        bool isWall = (wallLayerMask.value & (1 << otherLayer)) != 0;

        if (isWall)
            HandleWallCollision(collision);
    }

    protected virtual void HandleCarCollision(Collision collision)
    {
        if (collision.contactCount == 0)
            return;

        ContactPoint contact = collision.contacts[0];
        Vector3 upAxis = isGrounded ? groundHit.normal : Vector3.up;
        Vector3 pushDir = Vector3.ProjectOnPlane(-contact.normal, upAxis).normalized;

        if (pushDir.sqrMagnitude > 0.0001f)
            rb.AddForce(pushDir * collisionPushStrength, ForceMode.VelocityChange);

        ApplyPlanarSpeedLoss(collisionSpeedLossMultiplier);
        rb.angularVelocity *= 0.25f;
        SpendGreenEnergy(collisionGreenEnergyLoss);
    }

    protected virtual void HandleWallCollision(Collision collision)
    {
        if (collision.contactCount == 0)
            return;

        ContactPoint contact = collision.contacts[0];
        Vector3 upAxis = isGrounded ? groundHit.normal : Vector3.up;

        // Start from contact normal, but validate against track center so it always points inward.
        Vector3 inwardDir = Vector3.ProjectOnPlane(-contact.normal, upAxis).normalized;

        Vector3 trackForward = Vector3.ProjectOnPlane(transform.forward, upAxis).normalized;
        Vector3 trackRight = Vector3.Cross(upAxis, trackForward).normalized;
        float centerOffset = 0f;
        bool hasTrackData = false;

        if (track != null && track.TryGetTrackAssistData(
            transform.position,
            out Vector3 trackCenter,
            out Vector3 splineForward,
            out Vector3 splineRight,
            out Vector3 splineUp,
            out float halfWidth))
        {
            Vector3 tf = Vector3.ProjectOnPlane(splineForward, upAxis).normalized;
            Vector3 tr = Vector3.ProjectOnPlane(splineRight, upAxis).normalized;
            Vector3 toCenter = Vector3.ProjectOnPlane(trackCenter - transform.position, upAxis).normalized;

            if (tf.sqrMagnitude > 0.0001f)
                trackForward = tf;

            if (tr.sqrMagnitude > 0.0001f)
                trackRight = tr;

            if (toCenter.sqrMagnitude > 0.0001f)
            {
                // Flip if the wall-derived direction points outward.
                if (inwardDir.sqrMagnitude < 0.0001f || Vector3.Dot(inwardDir, toCenter) < 0f)
                    inwardDir = toCenter;
            }

            centerOffset = Vector3.Dot(trackCenter - transform.position, trackRight);
            hasTrackData = true;
        }

        if (inwardDir.sqrMagnitude < 0.0001f)
            return;

        float frontImpactDot = Vector3.Dot(transform.forward, inwardDir);
        bool frontalWallImpact = frontImpactDot >= wallFrontImpactDotThreshold;

        Vector3 vel = rb.linearVelocity;
        Vector3 planarVel = Vector3.ProjectOnPlane(vel, upAxis);
        float verticalVel = Vector3.Dot(vel, upAxis);

        float planarSpeed = planarVel.magnitude;
        if (planarSpeed < 0.01f)
            planarSpeed = 0.01f;

        float intoWallSpeed = Mathf.Max(0f, Vector3.Dot(planarVel, -inwardDir));
        float hitSeverity01 = Mathf.Clamp01(intoWallSpeed / Mathf.Max(1f, baseMaxSpeed * 0.65f));

        // Remove mostly the bad component going into the wall.
        float intoWallRemoval = Mathf.Lerp(
            frontalWallImpact ? 0.55f : 0.25f,
            frontalWallImpact ? 0.92f : 0.60f,
            hitSeverity01
        );

        planarVel -= (-inwardDir) * intoWallSpeed * intoWallRemoval;

        // Re-read speeds in track space after removing into-wall motion.
        float trackForwardSpeed = Vector3.Dot(planarVel, trackForward);
        float trackSideSpeed = Vector3.Dot(planarVel, trackRight);

        float preservedForwardSpeed = Mathf.Max(
            0f,
            trackForwardSpeed * Mathf.Lerp(0.96f, 0.78f, hitSeverity01)
        );

        float preservedSideSpeed = trackSideSpeed * Mathf.Lerp(0.90f, 0.45f, hitSeverity01);

        float centeringPush = 0f;
        if (hasTrackData)
        {
            centeringPush = Mathf.Clamp(centerOffset * 1.1f, -7f, 7f) * Mathf.Lerp(0.35f, 1.25f, hitSeverity01);
        }

        float inwardPush = Mathf.Lerp(
            frontalWallImpact ? 2.0f : 1.2f,
            frontalWallImpact ? 8.5f : 4.5f,
            hitSeverity01
        );

        Vector3 desiredPlanarVel =
            trackForward * preservedForwardSpeed +
            trackRight * (preservedSideSpeed + centeringPush) +
            inwardDir * inwardPush;

        float redirectStrength = Mathf.Lerp(
            frontalWallImpact ? 0.22f : 0.10f,
            frontalWallImpact ? 0.88f : 0.42f,
            hitSeverity01
        );

        planarVel = Vector3.Lerp(planarVel, desiredPlanarVel, redirectStrength);

        // Kill upward pop so wall hits stay planted.
        if (verticalVel > 0f)
            verticalVel *= wallVerticalVelocityDamping * 0.35f;

        rb.linearVelocity = planarVel + upAxis * verticalVel;

        // Short post-impact assist window.
        wallRecoveryTimer = Mathf.Lerp(
            wallRecoveryAssistDuration * 0.6f,
            wallRecoveryAssistDuration * 1.5f,
            hitSeverity01
        );

        wallContactActive = true;
        wallContactInwardDir = inwardDir;
        wallContactTimer = wallContactHoldTime;

        lastWallInwardDir = inwardDir;
        currentSpeed = Vector3.ProjectOnPlane(rb.linearVelocity, upAxis).magnitude;
        recentlyWallCrashed = true;

        rb.angularVelocity *= frontalWallImpact ? 0.18f : 0.42f;

        float turboLossMultiplier = Mathf.Lerp(
            frontalWallImpact ? 0.85f : 0.94f,
            frontalWallImpact ? 0.60f : 0.82f,
            hitSeverity01
        );
        currentTurboMeter *= turboLossMultiplier;

        if (frontalWallImpact && hitSeverity01 > 0.45f)
        {
            currentDriftCharge = 0f;
            currentDriftChargeStage = 0;
            currentBoostStageMultiplier = driftBoostStage0Multiplier;
        }

        SpendGreenEnergy(Mathf.Lerp(
            collisionGreenEnergyLoss * 0.15f,
            frontalWallImpact ? collisionGreenEnergyLoss : collisionGreenEnergyLoss * 0.55f,
            hitSeverity01
        ));
    }

    protected virtual void ApplyWallScrapeAssist()
    {
        if (!wallContactActive || wallContactTimer <= 0f)
            return;

        Vector3 upAxis = isGrounded ? groundHit.normal : Vector3.up;
        Vector3 inwardDir = Vector3.ProjectOnPlane(wallContactInwardDir, upAxis).normalized;
        if (inwardDir.sqrMagnitude < 0.0001f)
            return;

        Vector3 vel = rb.linearVelocity;
        Vector3 planarVel = Vector3.ProjectOnPlane(vel, upAxis);
        float verticalVel = Vector3.Dot(vel, upAxis);

        Vector3 trackForward = Vector3.ProjectOnPlane(transform.forward, upAxis).normalized;
        Vector3 trackRight = Vector3.Cross(upAxis, trackForward).normalized;

        if (track != null && track.TryGetTrackAssistData(
            transform.position,
            out Vector3 trackCenter,
            out Vector3 splineForward,
            out Vector3 splineRight,
            out Vector3 splineUp,
            out float halfWidth))
        {
            Vector3 tf = Vector3.ProjectOnPlane(splineForward, upAxis).normalized;
            Vector3 tr = Vector3.ProjectOnPlane(splineRight, upAxis).normalized;
            Vector3 toCenter = Vector3.ProjectOnPlane(trackCenter - transform.position, upAxis).normalized;

            if (tf.sqrMagnitude > 0.0001f)
                trackForward = tf;

            if (tr.sqrMagnitude > 0.0001f)
                trackRight = tr;

            if (toCenter.sqrMagnitude > 0.0001f && Vector3.Dot(inwardDir, toCenter) < 0f)
                inwardDir = toCenter;
        }

        float forwardSpeed = Mathf.Max(0f, Vector3.Dot(planarVel, trackForward));
        float sideSpeed = Vector3.Dot(planarVel, trackRight);

        forwardSpeed *= wallScrapeMinForwardPreserve;
        sideSpeed = Mathf.MoveTowards(sideSpeed, 0f, wallScrapeSideDamping * Time.fixedDeltaTime);

        Vector3 targetPlanar =
            trackForward * forwardSpeed +
            trackRight * sideSpeed +
            inwardDir * wallScrapeInwardForce;

        planarVel = Vector3.Lerp(
            planarVel,
            targetPlanar,
            1f - Mathf.Exp(-wallScrapeForwardAlign * Time.fixedDeltaTime)
        );

        rb.linearVelocity = planarVel + upAxis * Mathf.Min(verticalVel, 0f);

        Vector3 lookDir = Vector3.ProjectOnPlane(planarVel, upAxis).normalized;
        if (lookDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir, upAxis);
            rb.MoveRotation(Quaternion.Slerp(
                rb.rotation,
                targetRot,
                1f - Mathf.Exp(-8f * Time.fixedDeltaTime)
            ));
        }
    }

    protected virtual void ApplyPlanarSpeedLoss(float multiplier)
    {
        Vector3 upAxis = isGrounded ? groundHit.normal : Vector3.up;

        Vector3 vel = rb.linearVelocity;
        Vector3 planarVel = Vector3.ProjectOnPlane(vel, upAxis);
        float verticalVel = Vector3.Dot(vel, upAxis);

        planarVel *= multiplier;
        rb.linearVelocity = planarVel + upAxis * verticalVel;
        currentSpeed = planarVel.magnitude;
    }

    protected virtual void CheckRespawn()
    {
        if (respawnRequested)
            return;

        if (currentGreenEnergy <= 0f)
            respawnRequested = true;
    }

    public virtual bool ConsumeRespawnRequest()
    {
        bool hadRequest = respawnRequested;
        respawnRequested = false;
        return hadRequest;
    }

    public virtual void ResetAfterRespawn(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        rb.position = position;
        rb.rotation = rotation;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        isDrifting = false;
        driftLocked = false;
        isBoosting = false;
        greenBoostActive = false;
        driftDirection = 0;
        driftCarveSteer = 0f;
        lockedDriftForward = Vector3.zero;
        driftExitVelocity = Vector3.zero;
        driftJustExited = false;

        currentSlipAngle = 0f;
        currentSteerAmount = 0f;
        currentDriftCarve01 = 0f;
        currentDriftCharge = 0f;
        currentDriftChargeStage = 0;
        currentBoostStageMultiplier = driftBoostStage0Multiplier;
        currentTurboMeter = 0f;
        currentAllowedTopSpeed = baseMaxSpeed;

        greenBoostTimer = 0f;
        greenBoostCooldownTimer = 0f;
        greenRegenDelayTimer = 0f;
        driftExitTimer = 0f;
        lastBoostInput = false;
        recentlyWallCrashed = false;

        currentGreenEnergy = maxGreenEnergy;
        respawnRequested = false;
    }

    public virtual void SpendGreenEnergy(float amount)
    {
        currentGreenEnergy = Mathf.Clamp(
            currentGreenEnergy - Mathf.Max(0f, amount),
            0f,
            maxGreenEnergy
        );

        greenRegenDelayTimer = greenRegenDelay;
    }

    public virtual void RefillGreenEnergy(float amount)
    {
        currentGreenEnergy = Mathf.Clamp(
            currentGreenEnergy + Mathf.Max(0f, amount),
            0f,
            maxGreenEnergy
        );
    }

    public virtual void SetTrack(SplineRoadMeshGenerator road)
    {
        track = road;
    }
}