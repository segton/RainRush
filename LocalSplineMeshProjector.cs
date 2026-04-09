using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class LocalSplineMeshProjector : MonoBehaviour
{
    [Header("Local Section")]
    public bool generateLocalSection = true;
    public float localLength = 10f; // world units

    [Header("References")]
    public SimpleSpline spline;
    public Mesh sourceMesh;

    [Header("Mesh Axis")]
    [Tooltip("Usually true for a plane/strip whose length runs along local Z.")]
    public bool meshLengthIsZ = true;

    [Header("Sampling")]
    [Tooltip("How far along the spline this strip spans in world units. If <= 0, uses mesh length.")]
    public float splineSpanWorld = 0f;

    [Tooltip("Extra offset upward from spline frame.")]
    public float verticalOffset = 0f;

    [Tooltip("Multiply mesh width when projecting onto spline.")]
    public float widthScale = 1f;

    [Header("Nearest Search")]
    [Tooltip("How many coarse samples to use when finding nearest spline point.")]
    public int nearestSamples = 200;

    [Tooltip("Refinement iterations after coarse nearest search.")]
    public int nearestRefineIterations = 4;

    public bool autoUpdate = true;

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

        nearestSamples = Mathf.Max(16, nearestSamples);
        nearestRefineIterations = Mathf.Max(0, nearestRefineIterations);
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

    [ContextMenu("Rebuild")]
    public void Rebuild()
    {
        EnsureSetup();

        if (spline == null || sourceMesh == null || meshFilter == null)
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
        workingMesh.name = sourceMesh.name + "_LocalSplineProjected";

        Vector3[] verts = workingMesh.vertices;
        Vector3[] normals = workingMesh.normals;
        Bounds bounds = sourceMesh.bounds;

        float meshMinLen = meshLengthIsZ ? bounds.min.z : bounds.min.x;
        float meshMaxLen = meshLengthIsZ ? bounds.max.z : bounds.max.x;
        float meshLength = Mathf.Max(0.0001f, meshMaxLen - meshMinLen);

        float meshMinWidth = meshLengthIsZ ? bounds.min.x : bounds.min.z;
        float meshMaxWidth = meshLengthIsZ ? bounds.max.x : bounds.max.z;
        float meshWidthCenter = (meshMinWidth + meshMaxWidth) * 0.5f;

        float usedSpanWorld = splineSpanWorld > 0f ? splineSpanWorld : meshLength;

        float centerT = FindNearestT(transform.position);
        float halfSpanT = EstimateDeltaTForDistance(centerT, usedSpanWorld * 0.5f);

        float tStart = centerT - halfSpanT;
        float tEnd = centerT + halfSpanT;

        bool closed = spline.closedLoop;

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];

            float lenCoord = meshLengthIsZ ? v.z : v.x;
            float widthCoord = meshLengthIsZ ? v.x : v.z;

            float along01 = Mathf.InverseLerp(meshMinLen, meshMaxLen, lenCoord);
            float localT = Mathf.Lerp(tStart, tEnd, along01);

            if (closed)
                localT = Mathf.Repeat(localT, 1f);
            else
                localT = Mathf.Clamp01(localT);

            spline.GetFrame(localT, out Vector3 pos, out Vector3 forward, out Vector3 right, out Vector3 up);

            float centeredWidth = (widthCoord - meshWidthCenter) * widthScale;

            Vector3 worldPos =
                pos +
                right * centeredWidth +
                up * (v.y + verticalOffset);

            verts[i] = transform.InverseTransformPoint(worldPos);

            if (normals != null && normals.Length == verts.Length)
            {
                Vector3 localNormal = normals[i];
                Vector3 worldNormal =
                    right * localNormal.x +
                    up * localNormal.y +
                    forward * localNormal.z;

                normals[i] = transform.InverseTransformDirection(worldNormal.normalized);
            }
        }

        workingMesh.vertices = verts;

        if (normals != null && normals.Length == verts.Length)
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

    private float FindNearestT(Vector3 worldPos)
    {
        float bestT = 0f;
        float bestDistSq = float.MaxValue;

        int steps = Mathf.Max(16, nearestSamples);

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector3 p = spline.GetPoint(t);
            float d = (worldPos - p).sqrMagnitude;

            if (d < bestDistSq)
            {
                bestDistSq = d;
                bestT = t;
            }
        }

        float searchRadius = 1f / steps;

        for (int iter = 0; iter < nearestRefineIterations; iter++)
        {
            float left = bestT - searchRadius;
            float right = bestT + searchRadius;

            if (!spline.closedLoop)
            {
                left = Mathf.Clamp01(left);
                right = Mathf.Clamp01(right);
            }

            float tA = Mathf.Lerp(left, right, 0.25f);
            float tB = Mathf.Lerp(left, right, 0.5f);
            float tC = Mathf.Lerp(left, right, 0.75f);

            if (spline.closedLoop)
            {
                tA = Mathf.Repeat(tA, 1f);
                tB = Mathf.Repeat(tB, 1f);
                tC = Mathf.Repeat(tC, 1f);
            }

            float dA = (worldPos - spline.GetPoint(tA)).sqrMagnitude;
            float dB = (worldPos - spline.GetPoint(tB)).sqrMagnitude;
            float dC = (worldPos - spline.GetPoint(tC)).sqrMagnitude;

            if (dA < dB && dA < dC) bestT = tA;
            else if (dB < dA && dB < dC) bestT = tB;
            else bestT = tC;

            searchRadius *= 0.5f;
        }

        return spline.closedLoop ? Mathf.Repeat(bestT, 1f) : Mathf.Clamp01(bestT);
    }

    private float EstimateDeltaTForDistance(float centerT, float distanceWorld)
    {
        if (distanceWorld <= 0.0001f)
            return 0f;

        float accumulated = 0f;
        float t = centerT;
        float stepT = 1f / 400f;

        Vector3 prev = spline.GetPoint(spline.closedLoop ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t));

        while (accumulated < distanceWorld)
        {
            float nextT = t + stepT;

            if (!spline.closedLoop && nextT > 1f)
                nextT = 1f;

            Vector3 next = spline.GetPoint(spline.closedLoop ? Mathf.Repeat(nextT, 1f) : Mathf.Clamp01(nextT));
            accumulated += Vector3.Distance(prev, next);

            prev = next;
            t = nextT;

            if (!spline.closedLoop && Mathf.Approximately(t, 1f))
                break;
        }

        return Mathf.Abs(t - centerT);
    }


}