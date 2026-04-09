using UnityEngine;

[RequireComponent(typeof(ArcadeCarControllerBase))]
public class AutoTrackRespawn : MonoBehaviour
{
    [Header("References")]
    public ArcadeCarControllerBase car;
    public SplineRoadMeshGenerator track;

    [Header("Detection")]
    [Tooltip("Layers considered safe road/track. Usually the same as the car's trackMask.")]
    public LayerMask trackMask = ~0;

    [Tooltip("Layers considered off-road terrain/ground.")]
    public LayerMask terrainMask = 0;

    [Tooltip("How far down to check for ground under the vehicle.")]
    public float groundCheckDistance = 6f;

    [Tooltip("Local-space offset for the respawn detection ray.")]
    public Vector3 groundCheckOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Off-Track Respawn")]
    [Tooltip("How long the player can stay on terrain/off-road before respawning.")]
    public float offTrackRespawnDelay = 2.5f;

    [Tooltip("Only count as off-track if the nearest track point is farther than this.")]
    public float maxSafeDistanceFromTrack = 14f;

    [Header("Fall Respawn")]
    [Tooltip("Instantly respawn if the car falls below this world Y.")]
    public float killY = -20f;

    [Header("Respawn Placement")]
    [Tooltip("Lift the car above the sampled track point before dropping it.")]
    public float respawnHeightOffset = 1.0f;

    [Tooltip("Push the respawn slightly forward along the track direction.")]
    public float respawnForwardOffset = 2.0f;

    [Tooltip("Clamp the car upright to the track up direction.")]
    public bool alignToTrackUp = true;

    [Tooltip("Optional extra yaw offset after aligning to track direction.")]
    public float respawnYawOffset = 0f;

    [Header("Safety")]
    [Tooltip("If enabled, require low movement before off-track timer starts. Helps prevent accidental respawns during jumps.")]
    public bool requireLowVerticalMotionForOffTrackTimer = true;

    [Tooltip("Maximum upward/downward speed to allow terrain timer accumulation.")]
    public float maxVerticalSpeedForOffTrackTimer = 8f;

    [Header("Debug")]
    public bool drawDebug = true;

    [SerializeField] private float offTrackTimer;
    [SerializeField] private bool onTrackSurface;
    [SerializeField] private bool onTerrainSurface;
    [SerializeField] private float nearestTrackDistance;
    [SerializeField] private Vector3 lastRespawnPoint;
    [SerializeField] private Vector3 lastRespawnForward;
    [SerializeField] private Vector3 lastRespawnUp;

    private void Reset()
    {
        car = GetComponent<ArcadeCarControllerBase>();
        if (car != null && car.track != null)
            track = car.track;
    }

    private void Awake()
    {
        if (car == null)
            car = GetComponent<ArcadeCarControllerBase>();

        if (track == null && car != null)
            track = car.track;

        if (car != null && trackMask.value == ~0)
            trackMask = car.trackMask;
    }

    private void Update()
    {
        if (car == null)
            return;

        if (track == null)
            track = car.track;

        if (track == null)
            return;

        if (transform.position.y < killY)
        {
            RespawnToNearestTrack();
            return;
        }

        EvaluateGroundState();

        bool shouldCountOffTrackTime = false;

        if (!onTrackSurface)
        {
            if (onTerrainSurface && nearestTrackDistance > maxSafeDistanceFromTrack)
                shouldCountOffTrackTime = true;

            if (!onTerrainSurface && nearestTrackDistance > maxSafeDistanceFromTrack * 1.25f)
                shouldCountOffTrackTime = true;
        }

        if (requireLowVerticalMotionForOffTrackTimer)
        {
            float verticalSpeed = Mathf.Abs(car.Rigidbody.linearVelocity.y);
            if (verticalSpeed > maxVerticalSpeedForOffTrackTimer)
                shouldCountOffTrackTime = false;
        }

        if (shouldCountOffTrackTime)
        {
            offTrackTimer += Time.deltaTime;

            if (offTrackTimer >= offTrackRespawnDelay)
                RespawnToNearestTrack();
        }
        else
        {
            offTrackTimer = 0f;
        }
    }

    private void EvaluateGroundState()
    {
        Vector3 origin = transform.TransformPoint(groundCheckOffset);
        Vector3 dir = -transform.up;

        onTrackSurface = Physics.Raycast(
            origin,
            dir,
            groundCheckDistance,
            trackMask,
            QueryTriggerInteraction.Ignore
        );

        onTerrainSurface = Physics.Raycast(
            origin,
            dir,
            groundCheckDistance,
            terrainMask,
            QueryTriggerInteraction.Ignore
        );

        nearestTrackDistance = float.MaxValue;

        if (track.TryGetClosestTrackSample(transform.position, out SplineRoadMeshGenerator.TrackSample sample))
        {
            nearestTrackDistance = Vector3.Distance(transform.position, sample.position);
        }
    }

    [ContextMenu("Respawn To Nearest Track")]
    public void RespawnToNearestTrack()
    {
        if (car == null || track == null)
            return;

        if (!track.TryGetClosestTrackSample(transform.position, out SplineRoadMeshGenerator.TrackSample sample))
            return;

        Vector3 up = sample.up.sqrMagnitude > 0.0001f ? sample.up.normalized : Vector3.up;
        Vector3 forward = sample.forward.sqrMagnitude > 0.0001f ? sample.forward.normalized : transform.forward;

        Vector3 respawnPos =
            sample.position +
            forward * respawnForwardOffset +
            up * respawnHeightOffset;

        Quaternion respawnRot;

        if (alignToTrackUp)
        {
            respawnRot = Quaternion.LookRotation(forward, up);
        }
        else
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < 0.0001f)
                flatForward = transform.forward;

            respawnRot = Quaternion.LookRotation(flatForward, Vector3.up);
        }

        if (Mathf.Abs(respawnYawOffset) > 0.001f)
            respawnRot = Quaternion.AngleAxis(respawnYawOffset, up) * respawnRot;

        lastRespawnPoint = respawnPos;
        lastRespawnForward = forward;
        lastRespawnUp = up;

        car.ResetAfterRespawn(respawnPos, respawnRot);
        offTrackTimer = 0f;
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawDebug)
            return;

        Vector3 origin = Application.isPlaying
            ? transform.TransformPoint(groundCheckOffset)
            : transform.position + groundCheckOffset;

        Gizmos.color = onTrackSurface ? Color.green : Color.red;
        Gizmos.DrawLine(origin, origin + (-transform.up * groundCheckDistance));

        if (Application.isPlaying && lastRespawnPoint != Vector3.zero)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(lastRespawnPoint, 0.5f);
            Gizmos.DrawLine(lastRespawnPoint, lastRespawnPoint + lastRespawnForward * 3f);

            Gizmos.color = Color.blue;
            Gizmos.DrawLine(lastRespawnPoint, lastRespawnPoint + lastRespawnUp * 2f);
        }
    }
}