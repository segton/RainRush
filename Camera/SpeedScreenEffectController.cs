using UnityEngine;

public class SpeedScreenEffectController : MonoBehaviour
{
    [Header("References")]
    public Material effectMaterial;
    public Rigidbody targetRigidbody;
    public Transform speedReference;
    public Camera targetCamera;

    [Header("Speed Mapping")]
    public float minSpeed = 20f;
    public float maxSpeed = 180f;
    public float highSpeedThreshold = 120f;
    public float lerpSpeed = 8f;

    [Header("Line Effect")]
    public float maxLineIntensity = 0.8f;

    [Header("Distortion")]
    public float maxEdgeWarpStrength = 0.04f;
    public float maxCenterWarpStrength = 0.03f;
    public float maxRadialPull = 0.03f;
    public float centerRadius = 0.22f;

    [Header("Boost")]
    public bool isBoosting;
    public float boostMultiplier = 1.25f;

    float currentSpeed01;
    float currentHighSpeed01;

    void LateUpdate()
    {
        if (effectMaterial == null || targetRigidbody == null)
            return;

        Vector3 velocity = targetRigidbody.linearVelocity;

        float speed;
        if (speedReference != null)
        {
            Vector3 localVel = speedReference.InverseTransformDirection(velocity);
            speed = Mathf.Abs(localVel.z);
        }
        else
        {
            speed = velocity.magnitude;
        }

        float speed01 = Mathf.InverseLerp(minSpeed, maxSpeed, speed);
        float high01 = Mathf.InverseLerp(highSpeedThreshold, maxSpeed, speed);

        if (isBoosting)
        {
            speed01 = Mathf.Clamp01(speed01 * boostMultiplier);
            high01 = Mathf.Clamp01(high01 * boostMultiplier);
        }

        currentSpeed01 = Mathf.Lerp(currentSpeed01, speed01, Time.deltaTime * lerpSpeed);
        currentHighSpeed01 = Mathf.Lerp(currentHighSpeed01, high01, Time.deltaTime * lerpSpeed);

        effectMaterial.SetFloat("_Speed", currentSpeed01);
        effectMaterial.SetFloat("_HighSpeed01", currentHighSpeed01);
        effectMaterial.SetFloat("_LineIntensity", maxLineIntensity * currentSpeed01);
        effectMaterial.SetFloat("_EdgeWarpStrength", maxEdgeWarpStrength * currentSpeed01);
        effectMaterial.SetFloat("_CenterWarpStrength", maxCenterWarpStrength * currentHighSpeed01);
        effectMaterial.SetFloat("_RadialPull", maxRadialPull * currentSpeed01);
        effectMaterial.SetFloat("_CenterRadius", centerRadius);

        Vector2 warpCenter = new Vector2(0.5f, 0.42f);

        if (targetCamera != null)
        {
            Vector3 vp = targetCamera.WorldToViewportPoint(targetRigidbody.worldCenterOfMass);

            if (vp.z > 0f)
                warpCenter = new Vector2(vp.x, vp.y);
        }

        effectMaterial.SetVector("_WarpCenter", new Vector4(warpCenter.x, warpCenter.y, 0f, 0f));
    }

    public void SetBoosting(bool boosting)
    {
        isBoosting = boosting;
    }
}