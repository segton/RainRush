using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;


#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SplinePlaneDeformer : MonoBehaviour
{
    [Header("References")]
    public SplineContainer splineContainer;
    public Mesh sourceMesh;

    [Header("Mapping")]
    public bool autoUpdate = true;
    public bool useMeshZAxis = true;
    public float widthScale = 1f;
    public float verticalOffset = 0f;

    [Tooltip("If enabled, scales spline distance to match mesh length.")]
    public bool fitMeshToSplineLength = true;

    [Header("Orientation")]
    public Vector3 worldUp = Vector3.up;
    public bool rotateToSpline = true;

    private MeshFilter meshFilter;
    private Mesh workingMesh;

    private void OnEnable()
    {
        EnsureSetup();
        Rebuild();
    }

    private void Reset()
    {
        EnsureSetup();

        if (meshFilter != null && meshFilter.sharedMesh != null)
            sourceMesh = meshFilter.sharedMesh;
    }

    private void OnValidate()
    {
        if (!autoUpdate)
            return;

        EnsureSetup();
        Rebuild();
    }

    private void EnsureSetup()
    {
        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();

        if (sourceMesh == null && meshFilter != null)
            sourceMesh = meshFilter.sharedMesh;
    }

    [ContextMenu("Rebuild Along Spline")]
    public void Rebuild()
    {
        EnsureSetup();

        if (meshFilter == null || sourceMesh == null || splineContainer == null || splineContainer.Spline == null)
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
        workingMesh.name = sourceMesh.name + "_SplineDeformed";

        Vector3[] verts = workingMesh.vertices;
        Vector3[] normals = workingMesh.normals;
        Bounds bounds = sourceMesh.bounds;

        float meshMinLong = useMeshZAxis ? bounds.min.z : bounds.min.x;
        float meshMaxLong = useMeshZAxis ? bounds.max.z : bounds.max.x;
        float meshLength = Mathf.Max(0.0001f, meshMaxLong - meshMinLong);

        float splineLength = splineContainer.CalculateLength();
        float lengthScale = fitMeshToSplineLength ? splineLength / meshLength : 1f;

        Spline spline = splineContainer.Spline;

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];

            float longCoord = useMeshZAxis ? v.z : v.x;
            float widthCoord = useMeshZAxis ? v.x : v.z;

            float distanceAlongMesh = (longCoord - meshMinLong) * lengthScale;
            float t = splineLength > 0.0001f ? Mathf.Clamp01(distanceAlongMesh / splineLength) : 0f;

            float3 splinePosLocal = spline.EvaluatePosition(t);
            float3 tangentLocal = spline.EvaluateTangent(t);

            Vector3 splinePosWorld = splineContainer.transform.TransformPoint((Vector3)splinePosLocal);
            Vector3 tangentWorld = splineContainer.transform.TransformDirection((Vector3)tangentLocal).normalized;

            if (tangentWorld.sqrMagnitude < 0.0001f)
                tangentWorld = transform.forward;

            Vector3 rightWorld = Vector3.Cross(worldUp.normalized, tangentWorld).normalized;
            if (rightWorld.sqrMagnitude < 0.0001f)
                rightWorld = Vector3.right;

            Vector3 upWorld = Vector3.Cross(tangentWorld, rightWorld).normalized;

            Vector3 finalWorld =
                splinePosWorld +
                rightWorld * (widthCoord * widthScale) +
                upWorld * (v.y + verticalOffset);

            verts[i] = transform.InverseTransformPoint(finalWorld);

            if (rotateToSpline && normals != null && normals.Length == verts.Length)
            {
                Vector3 localNormal = normals[i];
                Vector3 normalWorld =
                    (rightWorld * localNormal.x) +
                    (upWorld * localNormal.y) +
                    (tangentWorld * localNormal.z);

                normals[i] = transform.InverseTransformDirection(normalWorld.normalized);
            }
        }

        workingMesh.vertices = verts;

        if (rotateToSpline && normals != null && normals.Length == verts.Length)
            workingMesh.normals = normals;
        else
            workingMesh.RecalculateNormals();

        workingMesh.RecalculateBounds();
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