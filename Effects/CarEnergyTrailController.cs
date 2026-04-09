using UnityEngine;

public class CarEnergyTrailController : MonoBehaviour
{
    [System.Serializable]
    public class TrailGroup
    {
        public TrailRenderer trail;
        public float baseTime = 0.12f;
        public float boostTime = 0.2f;
        public float baseWidth = 0.18f;
        public float boostWidth = 0.32f;
    }

    public ArcadeCarControllerBase targetCar;
    public TrailGroup[] trails;

    [Header("Thresholds")]
    public float minVisualSpeedKmh = 80f;
    public float maxVisualSpeedKmh = 240f;
    public float driftSlipStart = 6f;

    [Header("Blend")]
    public float response = 10f;

    private float visualBlend;

    private void Update()
    {
        if (targetCar == null || trails == null)
            return;

        float speed01 = Mathf.InverseLerp(minVisualSpeedKmh, maxVisualSpeedKmh, targetCar.CurrentSpeedKmh);

        float drift01 = Mathf.InverseLerp(driftSlipStart, 20f, Mathf.Abs(targetCar.DriftSlipAngle));
        float boost01 = targetCar.IsBoosting ? 1f : 0f;

        float target =
            Mathf.Max(
                drift01 * 0.9f,
                boost01,
                speed01 * 0.35f
            );

        visualBlend = Mathf.Lerp(visualBlend, target, Time.deltaTime * response);

        bool emit = visualBlend > 0.08f;

        for (int i = 0; i < trails.Length; i++)
        {
            if (trails[i].trail == null)
                continue;

            trails[i].trail.emitting = emit;
            trails[i].trail.time = Mathf.Lerp(trails[i].baseTime, trails[i].boostTime, visualBlend);
            trails[i].trail.widthMultiplier = Mathf.Lerp(trails[i].baseWidth, trails[i].boostWidth, visualBlend);
        }
    }
}