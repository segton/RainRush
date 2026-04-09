using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class PlaneBender : MonoBehaviour
{
    public enum BendAxis
    {
        X,
        Z
    }

    [Header("Source")]
    [SerializeField] private Mesh sourceMesh;

    [Header("Bend")]
    [SerializeField] private BendAxis bendAxis = BendAxis.X;

    [Tooltip("Bend angle in degrees. Positive and negative bend opposite ways.")]
    [SerializeField] private float bendAngle = 45f;

    [Tooltip("If true, bend is centered around the middle of the mesh bounds.")]
    [SerializeField] private bool centerPivot = true;

    [Tooltip("Rebuild automatically when values change in editor.")]
    [SerializeField] private bool autoUpdate = true;

    private MeshFilter meshFilter;
    private Mesh workingMesh;

    private void OnEnable()
    {
        EnsureSetup();
        Rebuild();
    }

    private void OnValidate()
    {
        if (!autoUpdate)
            return;

        EnsureSetup();
        Rebuild();
    }

    private void Reset()
    {
        EnsureSetup();

        if (meshFilter != null && meshFilter.sharedMesh != null)
            sourceMesh = meshFilter.sharedMesh;
    }

    private void EnsureSetup()
    {
        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();

        if (sourceMesh == null && meshFilter != null)
            sourceMesh = meshFilter.sharedMesh;
    }

    [ContextMenu("Rebuild Bend")]
    public void Rebuild()
    {
        EnsureSetup();

        if (sourceMesh == null || meshFilter == null)
            return;

        if (workingMesh != null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(workingMesh);
            else
#endif
                Destroy(workingMesh);
        }

        workingMesh = Instantiate(sourceMesh);
        workingMesh.name = sourceMesh.name + "_Bent";

        Vector3[] verts = workingMesh.vertices;
        Bounds bounds = sourceMesh.bounds;

        float min = bendAxis == BendAxis.X ? bounds.min.x : bounds.min.z;
        float max = bendAxis == BendAxis.X ? bounds.max.x : bounds.max.z;
        float length = max - min;

        if (Mathf.Abs(length) < 0.0001f || Mathf.Abs(bendAngle) < 0.0001f)
        {
            workingMesh.vertices = verts;
            workingMesh.RecalculateBounds();
            workingMesh.RecalculateNormals();
            meshFilter.sharedMesh = workingMesh;
            return;
        }

        float angleRad = bendAngle * Mathf.Deg2Rad;
        float radius = length / Mathf.Abs(angleRad);

        float origin = centerPivot ? (min + max) * 0.5f : min;
        float sign = Mathf.Sign(bendAngle);

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];

            float axisPos = bendAxis == BendAxis.X ? v.x : v.z;
            float offsetFromOrigin = axisPos - origin;

            float t = offsetFromOrigin / length;
            float localAngle = t * angleRad;

            float newAxisOffset = Mathf.Sin(localAngle) * radius;
            float heightOffset = (1f - Mathf.Cos(localAngle)) * radius * sign;

            if (bendAxis == BendAxis.X)
            {
                float preservedZ = v.z;
                float preservedY = v.y;

                v.x = origin + newAxisOffset;
                v.y = preservedY + heightOffset;
                v.z = preservedZ;
            }
            else
            {
                float preservedX = v.x;
                float preservedY = v.y;

                v.z = origin + newAxisOffset;
                v.y = preservedY + heightOffset;
                v.x = preservedX;
            }

            verts[i] = v;
        }

        workingMesh.vertices = verts;
        workingMesh.RecalculateBounds();
        workingMesh.RecalculateNormals();

        meshFilter.sharedMesh = workingMesh;
    }

    [ContextMenu("Restore Source Mesh")]
    public void RestoreSourceMesh()
    {
        EnsureSetup();

        if (meshFilter != null && sourceMesh != null)
            meshFilter.sharedMesh = sourceMesh;

        if (workingMesh != null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(workingMesh);
            else
#endif
                Destroy(workingMesh);
        }
    }
}