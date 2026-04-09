using UnityEngine;

public class RaceParticipant : MonoBehaviour
{
    [Header("References")]
    public Transform progressTarget;

    [Header("Visual Identity")]
    public Color indicatorColor = Color.white;
    public TrailRenderer leftTrail;
    public TrailRenderer rightTrail;
    public bool applyTrailColorOnStart = true;

    [Header("Trail Shader Property Names")]
    public string tintPropertyName = "_Tint";
    public string emissionColorPropertyName = "_EmissionColor";
    public bool alsoSetEmissionColor = false;
    public float trailEmissionMultiplier = 1.5f;

    [Header("Runtime")]
    public int currentLap = 0;
    public float progress01;
    public float totalProgress;
    public int racePosition = 1;
    public bool finished;

    public float currentLapTime;
    public float lastLapTime;
    public float totalRaceTime;

    public bool isPlayer;

    [HideInInspector] public float previousProgress01;
    [HideInInspector] public bool lapArmed;

    public Transform Target => progressTarget != null ? progressTarget : transform;

    private void Awake()
    {
        PrepareTrailMaterialInstance(leftTrail);
        PrepareTrailMaterialInstance(rightTrail);

        if (applyTrailColorOnStart)
            ApplyVisualColor();
    }

    private void OnValidate()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
            return;
#endif
        if (applyTrailColorOnStart)
            ApplyVisualColor();
    }

    public void TickTimers(float deltaTime)
    {
        if (finished)
            return;

        currentLapTime += deltaTime;
        totalRaceTime += deltaTime;
    }

    public void CompleteLap()
    {
        lastLapTime = currentLapTime;
        currentLapTime = 0f;
        currentLap++;
    }

    [ContextMenu("Apply Visual Color")]
    public void ApplyVisualColor()
    {
        ApplyColorToTrail(leftTrail, indicatorColor);
        ApplyColorToTrail(rightTrail, indicatorColor);
    }

    public void SetIndicatorColor(Color newColor, bool applyToTrails = true)
    {
        indicatorColor = newColor;

        if (applyToTrails)
            ApplyVisualColor();
    }

    private void PrepareTrailMaterialInstance(TrailRenderer trail)
    {
        if (trail == null)
            return;

        if (trail.sharedMaterial == null)
            return;

        // trail.material creates a unique material instance for this renderer.
        // That prevents all racers from sharing the same color.
        Material instance = trail.material;

        if (instance != null)
            instance.name = trail.sharedMaterial.name + " (Instance)";
    }

    private void ApplyColorToTrail(TrailRenderer trail, Color color)
    {
        if (trail == null)
            return;

        // Keep gradient too, in case width/alpha fade still uses it.
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(color, 0f),
                new GradientColorKey(color, 1f)
            },
            new[]
            {
                new GradientAlphaKey(color.a, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        trail.colorGradient = gradient;

        Material mat = trail.material;
        if (mat == null)
            return;

        // Shader Graph property reference is often "_Tint", but sometimes it may be "Tint".
        if (mat.HasProperty(tintPropertyName))
        {
            mat.SetColor(tintPropertyName, color);
        }
        else if (mat.HasProperty("Tint"))
        {
            mat.SetColor("Tint", color);
        }
        else if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", color);
        }
        else if (mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", color);
        }

        if (alsoSetEmissionColor)
        {
            Color emission = color * trailEmissionMultiplier;

            if (mat.HasProperty(emissionColorPropertyName))
            {
                mat.SetColor(emissionColorPropertyName, emission);
            }
            else if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", emission);
            }
        }
    }
}