using UnityEngine;

public class CarBurstSpawner : MonoBehaviour
{
    public ArcadeCarControllerBase targetCar;
    public GameObject burstPrefab;
    public Transform[] burstPoints;

    private bool wasBoosting;
    private bool wasDrifting;

    private void Update()
    {
        if (targetCar == null || burstPrefab == null || burstPoints == null)
            return;

        bool boostStarted = targetCar.IsBoosting && !wasBoosting;
        bool driftReleased = wasDrifting && !targetCar.IsDrifting;

        if (boostStarted || driftReleased)
        {
            for (int i = 0; i < burstPoints.Length; i++)
            {
                if (burstPoints[i] == null) continue;

                Instantiate(
                    burstPrefab,
                    burstPoints[i].position,
                    burstPoints[i].rotation
                );
            }
        }

        wasBoosting = targetCar.IsBoosting;
        wasDrifting = targetCar.IsDrifting;
    }
}