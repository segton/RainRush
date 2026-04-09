using UnityEngine;

public class ArcadeFlameFXDriver : MonoBehaviour
{
    [System.Serializable]
    public class FlameMaterialTarget
    {
        public Renderer rendererTarget;
        public int materialIndex = 0;

        [Header("Optional Mesh Scale Target")]
        public Transform scaleTarget;
        public Vector3 baseScale = Vector3.one;
        public Vector3 maxScale = Vector3.one;

        [Header("Base Values")]
        public Color baseTint = Color.white;
        public float baseEmissionStrength = 1f;
        public float baseScrollSpeed = 1f;
        public float baseAlpha = 1f;
        public Vector2 baseTiling = Vector2.one;
        public float baseNoiseScrollSpeed = 1f;
        public float baseDistortionStrength = 0.02f;
        public float baseNoiseScale = 10f;
        public float baseVertexDisplacementStrength = 0.002f;

        [Header("Max Values At Full Speed")]
        public Color maxTint = Color.white;
        public float maxEmissionStrength = 2f;
        public float maxScrollSpeed = 3f;
        public float maxAlpha = 2f;
        public Vector2 maxTiling = Vector2.one;
        public float maxNoiseScrollSpeed = 2f;
        public float maxDistortionStrength = 0.05f;
        public float maxNoiseScale = 10f;
        public float maxVertexDisplacementStrength = 0.01f;

        [HideInInspector] public MaterialPropertyBlock block;
        [HideInInspector] public Vector3 currentScale;
    }

    [Header("Car")]
    [SerializeField] private ArcadeCarControllerBase car;

    [Header("Speed Mapping")]
    [SerializeField] private float minSpeedForFX = 10f;
    [SerializeField] private float maxSpeedForFX = 120f;
    [SerializeField] private float materialLerpSharpness = 8f;
    [SerializeField] private float scaleLerpSharpness = 8f;

    [Header("Boost Influence")]
    [SerializeField] private float boostVisualBonus = 0.25f;
    [SerializeField] private float boostStageVisualBonus = 0.2f;

    [Header("Shader Property Names")]
    [SerializeField] private string tintProperty = "Tint";
    [SerializeField] private string emissionStrengthProperty = "EmissionStrength";
    [SerializeField] private string scrollSpeedProperty = "ScrollSpeed";
    [SerializeField] private string alphaProperty = "Alpha";
    [SerializeField] private string tilingProperty = "Tiling";
    [SerializeField] private string noiseScrollSpeedProperty = "NoiseScrollSpeed";
    [SerializeField] private string distortionStrengthProperty = "DistortionStrength";
    [SerializeField] private string noiseScaleProperty = "NoiseScale";
    [SerializeField] private string vertexDisplacementStrengthProperty = "VertexDisplacementStrength";

    [Header("Flame Targets")]
    [SerializeField] private FlameMaterialTarget innerFlame;
    [SerializeField] private FlameMaterialTarget outerFlame;

    [Header("Special Particle System")]
    [SerializeField] private ParticleSystem specialParticleSystem;
    [SerializeField] private Transform specialParticleScaleTarget;

    [Header("Particle Base Behaviour (always allowed)")]
    [SerializeField] private float baseLifetime = 0.12f;
    [SerializeField] private float maxLifetimeBySpeed = 0.28f;
    [SerializeField] private float baseRate = 4f;
    [SerializeField] private float maxRateBySpeed = 14f;
    [SerializeField] private Vector3 baseParticleScale = Vector3.one;
    [SerializeField] private Vector3 maxParticleScaleBySpeed = new Vector3(1.2f, 1.2f, 1.2f);

    [Header("Extra Drift Charging Behaviour")]
    [SerializeField] private float extraDriftLifetime = 0.18f;
    [SerializeField] private float extraDriftRate = 24f;
    [SerializeField] private Vector3 extraDriftScale = new Vector3(0.3f, 0.3f, 0.3f);

    [Header("Boost Spike")]
    [SerializeField] private float boostSpikeDuration = 0.18f;
    [SerializeField] private float boostSpikeLifetime = 0.3f;
    [SerializeField] private float boostSpikeRate = 60f;
    [SerializeField] private Vector3 boostSpikeScale = new Vector3(0.8f, 0.8f, 0.8f);
    [SerializeField] private float boostStageSpikeMultiplier = 0.5f;
    [SerializeField] private float particleLerpSharpness = 10f;

    private int tintId;
    private int emissionStrengthId;
    private int scrollSpeedId;
    private int alphaId;
    private int tilingId;
    private int noiseScrollSpeedId;
    private int distortionStrengthId;
    private int noiseScaleId;
    private int vertexDisplacementStrengthId;

    private float previousDriftCharge;
    private bool previousBoosting;
    private float boostSpikeTimer;
    private float lastBoostStageMultiplier = 1f;

    private float currentParticleLifetime;
    private float currentParticleRate;
    private Vector3 currentParticleScale;

    private void Awake()
    {
        CacheShaderIds();
        InitTarget(innerFlame);
        InitTarget(outerFlame);

        if (specialParticleScaleTarget == null && specialParticleSystem != null)
            specialParticleScaleTarget = specialParticleSystem.transform;

        currentParticleScale = baseParticleScale;
        currentParticleLifetime = baseLifetime;
        currentParticleRate = baseRate;
    }

    private void LateUpdate()
    {
        if (car == null)
            return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        float speed01 = Mathf.InverseLerp(minSpeedForFX, maxSpeedForFX, car.CurrentSpeed);

        bool driftChargeIncreasing = car.CurrentDriftCharge > previousDriftCharge + 0.001f;

        if (car.IsBoosting && !previousBoosting)
        {
            boostSpikeTimer = boostSpikeDuration;
            lastBoostStageMultiplier = Mathf.Max(1f, car.CurrentBoostStageMultiplier);
        }

        if (boostSpikeTimer > 0f)
            boostSpikeTimer = Mathf.Max(0f, boostSpikeTimer - dt);

        float boostSpike01 = boostSpikeDuration > 0.0001f
            ? boostSpikeTimer / boostSpikeDuration
            : 0f;

        float stageBonus01 = Mathf.Max(0f, car.CurrentBoostStageMultiplier - 1f);

        float flame01 =
            Mathf.Clamp01(speed01 +
                          (car.IsBoosting ? boostVisualBonus : 0f) +
                          (car.IsBoosting ? stageBonus01 * boostStageVisualBonus : 0f));

        UpdateFlameTarget(innerFlame, flame01, dt);
        UpdateFlameTarget(outerFlame, flame01, dt);

        UpdateSpecialParticles(
            driftChargeIncreasing,
            speed01,
            boostSpike01,
            lastBoostStageMultiplier,
            dt
        );

        previousDriftCharge = car.CurrentDriftCharge;
        previousBoosting = car.IsBoosting;
    }

    private void CacheShaderIds()
    {
        tintId = Shader.PropertyToID(tintProperty);
        emissionStrengthId = Shader.PropertyToID(emissionStrengthProperty);
        scrollSpeedId = Shader.PropertyToID(scrollSpeedProperty);
        alphaId = Shader.PropertyToID(alphaProperty);
        tilingId = Shader.PropertyToID(tilingProperty);
        noiseScrollSpeedId = Shader.PropertyToID(noiseScrollSpeedProperty);
        distortionStrengthId = Shader.PropertyToID(distortionStrengthProperty);
        noiseScaleId = Shader.PropertyToID(noiseScaleProperty);
        vertexDisplacementStrengthId = Shader.PropertyToID(vertexDisplacementStrengthProperty);
    }

    private void InitTarget(FlameMaterialTarget target)
    {
        if (target == null)
            return;

        if (target.block == null)
            target.block = new MaterialPropertyBlock();

        target.currentScale = target.baseScale;
    }

    private void UpdateFlameTarget(FlameMaterialTarget target, float t, float dt)
    {
        if (target == null || target.rendererTarget == null)
            return;

        t = Mathf.Clamp01(t);

        target.rendererTarget.GetPropertyBlock(target.block, target.materialIndex);

        Color tint = Color.Lerp(target.baseTint, target.maxTint, t);
        float emission = Mathf.Lerp(target.baseEmissionStrength, target.maxEmissionStrength, t);
        float scroll = Mathf.Lerp(target.baseScrollSpeed, target.maxScrollSpeed, t);
        float alpha = Mathf.Lerp(target.baseAlpha, target.maxAlpha, t);
        Vector2 tiling = Vector2.Lerp(target.baseTiling, target.maxTiling, t);
        float noiseScroll = Mathf.Lerp(target.baseNoiseScrollSpeed, target.maxNoiseScrollSpeed, t);
        float distortion = Mathf.Lerp(target.baseDistortionStrength, target.maxDistortionStrength, t);
        float noiseScale = Mathf.Lerp(target.baseNoiseScale, target.maxNoiseScale, t);
        float vertexDisp = Mathf.Lerp(target.baseVertexDisplacementStrength, target.maxVertexDisplacementStrength, t);

        target.block.SetColor(tintId, tint);
        target.block.SetFloat(emissionStrengthId, emission);
        target.block.SetFloat(scrollSpeedId, scroll);
        target.block.SetFloat(alphaId, alpha);
        target.block.SetVector(tilingId, tiling);
        target.block.SetFloat(noiseScrollSpeedId, noiseScroll);
        target.block.SetFloat(distortionStrengthId, distortion);
        target.block.SetFloat(noiseScaleId, noiseScale);
        target.block.SetFloat(vertexDisplacementStrengthId, vertexDisp);

        target.rendererTarget.SetPropertyBlock(target.block, target.materialIndex);

        if (target.scaleTarget != null)
        {
            Vector3 targetScale = Vector3.Lerp(target.baseScale, target.maxScale, t);
            target.currentScale = Vector3.Lerp(
                target.currentScale,
                targetScale,
                1f - Mathf.Exp(-scaleLerpSharpness * dt)
            );
            target.scaleTarget.localScale = target.currentScale;
        }
    }

    private void UpdateSpecialParticles(
        bool driftChargeIncreasing,
        float speed01,
        float boostSpike01,
        float boostStageMultiplier,
        float dt)
    {
        if (specialParticleSystem == null)
            return;

        float stage01 = Mathf.Max(0f, boostStageMultiplier - 1f);
        float spikeStrength = boostSpike01 * (1f + stage01 * boostStageSpikeMultiplier);

        float targetLifetime = Mathf.Lerp(baseLifetime, maxLifetimeBySpeed, speed01);
        float targetRate = Mathf.Lerp(baseRate, maxRateBySpeed, speed01);
        Vector3 targetScale = Vector3.Lerp(baseParticleScale, maxParticleScaleBySpeed, speed01);

        // Drift does not gate the effect anymore. It only enhances it.
        if (driftChargeIncreasing)
        {
            targetLifetime += extraDriftLifetime;
            targetRate += extraDriftRate;
            targetScale += extraDriftScale;
        }

        if (boostSpike01 > 0f)
        {
            targetLifetime += boostSpikeLifetime * spikeStrength;
            targetRate += boostSpikeRate * spikeStrength;
            targetScale += boostSpikeScale * spikeStrength;
        }

        currentParticleLifetime = Mathf.Lerp(
            currentParticleLifetime,
            targetLifetime,
            1f - Mathf.Exp(-particleLerpSharpness * dt)
        );

        currentParticleRate = Mathf.Lerp(
            currentParticleRate,
            targetRate,
            1f - Mathf.Exp(-particleLerpSharpness * dt)
        );

        currentParticleScale = Vector3.Lerp(
            currentParticleScale,
            targetScale,
            1f - Mathf.Exp(-particleLerpSharpness * dt)
        );

        var main = specialParticleSystem.main;
        var emission = specialParticleSystem.emission;

        main.startLifetime = currentParticleLifetime;

        ParticleSystem.MinMaxCurve rateCurve = emission.rateOverTime;
        rateCurve.constant = currentParticleRate;
        emission.rateOverTime = rateCurve;

        if (specialParticleScaleTarget != null)
            specialParticleScaleTarget.localScale = currentParticleScale;

        bool shouldEmit = currentParticleRate > 0.01f;
        if (shouldEmit && !specialParticleSystem.isPlaying)
            specialParticleSystem.Play();
        else if (!shouldEmit && specialParticleSystem.isPlaying)
            specialParticleSystem.Stop();
    }
}