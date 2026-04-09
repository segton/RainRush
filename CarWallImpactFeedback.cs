using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class CarWallImpactEffects : MonoBehaviour
{

    [Header("Audio")]
    public ArcadeCarAudio carAudio;

    [Header("Collision Filter")]
    [Tooltip("Only collisions against these layers will trigger visual feedback.")]
    public LayerMask wallLayerMask;

    [Tooltip("Minimum relative collision speed before effects trigger.")]
    public float minImpactSpeed = 4f;

    [Tooltip("Small cooldown so scraping does not spam effects constantly.")]
    public float impactCooldown = 0.08f;

    [Header("Impact Particle")]
    [Tooltip("Particle prefab to spawn at the contact point.")]
    public GameObject impactParticlePrefab;

    [Tooltip("How long the spawned particle instance stays alive.")]
    public float particleLifetime = 1.25f;

    [Tooltip("Push the particle slightly away from the wall so it does not clip.")]
    public float particleOffset = 0.03f;

    [Header("Flash Targets")]
    [Tooltip("Main painted body renderers.")]
    public Renderer[] bodyRenderers;

    [Tooltip("Other car renderers, like trim, windows, extras, etc.")]
    public Renderer[] restRenderers;

    [Header("Flash Settings")]
    public Color flashColor = Color.white;
    public float flashIntensity = 1.5f;
    public float flashDuration = 0.10f;

    [Tooltip("Shader color property names to try, in order.")]
    public string[] colorPropertyNames = { "_BaseColor", "_Color" };

    [Header("Debug")]
    public bool debugDrawContacts = false;

    private float lastImpactTime = -999f;
    private Coroutine flashRoutine;

    private struct RendererState
    {
        public Renderer renderer;
        public string colorProperty;
        public Color originalColor;
        public MaterialPropertyBlock block;
    }

    private void Awake()
    {
        if (carAudio == null)
            carAudio = GetComponentInParent<ArcadeCarAudio>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryHandleImpact(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        TryHandleImpact(collision);
    }

    private void TryHandleImpact(Collision collision)
    {
        if (!enabled)
            return;

        if (((1 << collision.gameObject.layer) & wallLayerMask.value) == 0)
            return;

        if (Time.time - lastImpactTime < impactCooldown)
            return;

        if (collision.contactCount == 0)
            return;

        float relativeSpeed = collision.relativeVelocity.magnitude;
        if (relativeSpeed < minImpactSpeed)
            return;

        ContactPoint contact = collision.GetContact(0);
        Vector3 point = contact.point;
        Vector3 normal = contact.normal;

        if (debugDrawContacts)
        {
            Debug.DrawRay(point, normal * 1.5f, Color.green, 1f);
            Debug.DrawRay(point, -normal * 1.5f, Color.red, 1f);
        }

        SpawnImpactParticle(point, normal);

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(FlashRoutine());

        float impact01 = Mathf.InverseLerp(
            minImpactSpeed,
            minImpactSpeed + 20f,
            relativeSpeed
        );

        if (carAudio != null)
            carAudio.PlayWallImpact(impact01);

        lastImpactTime = Time.time;
    }

    private void SpawnImpactParticle(Vector3 point, Vector3 normal)
    {
        if (impactParticlePrefab == null)
            return;

        Vector3 spawnPos = point + normal * particleOffset;
        Quaternion spawnRot = Quaternion.LookRotation(normal, Vector3.up);

        GameObject instance = Instantiate(impactParticlePrefab, spawnPos, spawnRot);
        Destroy(instance, particleLifetime);
    }

    private IEnumerator FlashRoutine()
    {
        RendererState[] states = BuildRendererStates();
        if (states.Length == 0)
            yield break;

        float elapsed = 0f;

        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, flashDuration));

            float fade = 1f - t;
            fade *= fade; // fast pop, smoother fade

            for (int i = 0; i < states.Length; i++)
                ApplyFlash(states[i], fade);

            yield return null;
        }

        for (int i = 0; i < states.Length; i++)
            RestoreOriginal(states[i]);

        flashRoutine = null;
    }

    private RendererState[] BuildRendererStates()
    {
        Renderer[] combined = CombineRenderers(bodyRenderers, restRenderers);
        RendererState[] temp = new RendererState[combined.Length];
        int count = 0;

        for (int i = 0; i < combined.Length; i++)
        {
            Renderer r = combined[i];
            if (r == null || r.sharedMaterial == null)
                continue;

            string prop = FindSupportedColorProperty(r.sharedMaterial);
            if (string.IsNullOrEmpty(prop))
                continue;

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);

            Color original = r.sharedMaterial.GetColor(prop);

            temp[count++] = new RendererState
            {
                renderer = r,
                colorProperty = prop,
                originalColor = original,
                block = block
            };
        }

        RendererState[] result = new RendererState[count];
        System.Array.Copy(temp, result, count);
        return result;
    }

    private void ApplyFlash(RendererState state, float fade)
    {
        if (state.renderer == null)
            return;

        Color targetColor = Color.Lerp(
            state.originalColor,
            flashColor * flashIntensity,
            fade
        );

        state.renderer.GetPropertyBlock(state.block);
        state.block.SetColor(state.colorProperty, targetColor);
        state.renderer.SetPropertyBlock(state.block);
    }

    private void RestoreOriginal(RendererState state)
    {
        if (state.renderer == null)
            return;

        state.renderer.GetPropertyBlock(state.block);
        state.block.SetColor(state.colorProperty, state.originalColor);
        state.renderer.SetPropertyBlock(state.block);
    }

    private string FindSupportedColorProperty(Material material)
    {
        if (material == null)
            return null;

        for (int i = 0; i < colorPropertyNames.Length; i++)
        {
            string prop = colorPropertyNames[i];
            if (!string.IsNullOrWhiteSpace(prop) && material.HasProperty(prop))
                return prop;
        }

        return null;
    }

    private Renderer[] CombineRenderers(Renderer[] a, Renderer[] b)
    {
        int aLen = a != null ? a.Length : 0;
        int bLen = b != null ? b.Length : 0;

        Renderer[] result = new Renderer[aLen + bLen];

        for (int i = 0; i < aLen; i++)
            result[i] = a[i];

        for (int i = 0; i < bLen; i++)
            result[aLen + i] = b[i];

        return result;
    }
}