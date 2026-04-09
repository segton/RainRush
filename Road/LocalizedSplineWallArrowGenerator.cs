using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class LocalizedSplineWallArrowGenerator : MonoBehaviour
{
    [Header("References")]
    public SimpleSpline spline;
    public MeshFilter targetMeshFilter;
    public MeshRenderer targetMeshRenderer;

    [Header("Placement")]
    public bool attachToLeftWall = true;
    public float roadHalfWidth = 6f;
    public float wallHeight = 1.5f;
    public float wallOffset = 0.05f;
    public float verticalOffset = 0f;

    [Header("Local Section")]
    [Tooltip("How long the generated section should be in world units.")]
    public float localLength = 8f;

    [Tooltip("How many samples to use along the generated section.")]
    [Min(2)]
    public int sectionSamples = 24;

    [Header("Arrow Strip Shape")]
    [Tooltip("Width of the generated strip on the wall.")]
    public float stripWidth = 1.2f;

    [Tooltip("If true, strip is centered vertically on the wall. If false, it starts from wall base.")]
    public bool centerOnWallHeight = true;

    [Tooltip("If true, the mesh pivot is recentered to the middle of the generated mesh.")]
    public bool recenterToMeshCenter = true;
    [Header("UVs")]
    public float uvLengthScale = 1f;
    public float uvWidthScale = 1f;
    public bool flipLengthUV = true;
    public bool flipWidthUV = false;
    public bool rotateUV90 = true;

    [Header("Generation")]
    public bool regenerateInEditMode = true;

    private Mesh generatedMesh;

    private void OnEnable()
    {
        CacheComponents();
        Generate();
    }

    private void OnValidate()
    {
        if (!regenerateInEditMode)
            return;

        sectionSamples = Mathf.Max(2, sectionSamples);
        localLength = Mathf.Max(0.1f, localLength);
        stripWidth = Mathf.Max(0.01f, stripWidth);

        CacheComponents();
        Generate();
    }

    private void CacheComponents()
    {
        if (targetMeshFilter == null)
            targetMeshFilter = GetComponent<MeshFilter>();

        if (targetMeshRenderer == null)
            targetMeshRenderer = GetComponent<MeshRenderer>();
    }

    [ContextMenu("Generate Localized Wall Arrow")]
    public void Generate()
    {
        CacheComponents();

        if (spline == null || targetMeshFilter == null)
            return;

        if (spline.ControlPointCount < 2 || spline.SegmentCount <= 0)
            return;

        float centerT = FindNearestT(transform.position);
        Mesh mesh = BuildLocalizedWallStrip(centerT, out Vector3 generatedCenterWorld);

        if (mesh == null)
            return;

        if (generatedMesh != null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(generatedMesh);
            else
                Destroy(generatedMesh);
#else
            Destroy(generatedMesh);
#endif
        }

        generatedMesh = mesh;
        targetMeshFilter.sharedMesh = generatedMesh;

        if (recenterToMeshCenter)
        {
            transform.position = generatedCenterWorld;
        }
    }

    [ContextMenu("Clear Generated Mesh")]
    public void ClearGeneratedMesh()
    {
        if (targetMeshFilter != null)
            targetMeshFilter.sharedMesh = null;

        if (generatedMesh != null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                DestroyImmediate(generatedMesh);
            else
                Destroy(generatedMesh);
#else
            Destroy(generatedMesh);
#endif
        }
    }

    private Mesh BuildLocalizedWallStrip(float centerT, out Vector3 generatedCenterWorld)
    {
        generatedCenterWorld = transform.position;

        Mesh mesh = new Mesh();
        mesh.name = "LocalizedWallArrowStrip";

        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        float halfLength = localLength * 0.5f;
        float halfStripWidth = stripWidth * 0.5f;

        float deltaT = EstimateDeltaTForDistance(centerT, halfLength);

        float tStart = centerT - deltaT;
        float tEnd = centerT + deltaT;

        bool closed = spline.closedLoop;
        float sideSign = attachToLeftWall ? -1f : 1f;

        float verticalCenter = centerOnWallHeight ? wallHeight * 0.5f : halfStripWidth;
        float bottomOffset = verticalCenter - halfStripWidth;
        float topOffset = verticalCenter + halfStripWidth;

        float accumulatedDistance = 0f;
        Vector3 prevPos = Vector3.zero;
        bool hasPrev = false;

        List<Vector3> worldVertices = new List<Vector3>();

        for (int i = 0; i < sectionSamples; i++)
        {
            float along01 = sectionSamples == 1 ? 0f : i / (float)(sectionSamples - 1);
            float t = Mathf.Lerp(tStart, tEnd, along01);

            if (closed)
                t = Mathf.Repeat(t, 1f);
            else
                t = Mathf.Clamp01(t);

            spline.GetFrame(t, out Vector3 pos, out Vector3 forward, out Vector3 right, out Vector3 up);

            Vector3 wallBase = pos + right * (roadHalfWidth + wallOffset) * sideSign;

            Vector3 bottomWorld = wallBase + up * (bottomOffset + verticalOffset);
            Vector3 topWorld = wallBase + up * (topOffset + verticalOffset);

            worldVertices.Add(bottomWorld);
            worldVertices.Add(topWorld);

            Vector3 outward = (right * sideSign).normalized;
            normals.Add(transform.InverseTransformDirection(outward));
            normals.Add(transform.InverseTransformDirection(outward));

            if (hasPrev)
                accumulatedDistance += Vector3.Distance(prevPos, wallBase);
            float u0 = 0f;
            float u1 = 1f * uvWidthScale;
            float v = accumulatedDistance * uvLengthScale;

            if (flipWidthUV)
            {
                float temp = u0;
                u0 = u1;
                u1 = temp;
            }

            if (flipLengthUV)
            {
                v = -v;
            }

            if (rotateUV90)
            {
                uvs.Add(new Vector2(v, u0));
                uvs.Add(new Vector2(v, u1));
            }
            else
            {
                uvs.Add(new Vector2(u0, v));
                uvs.Add(new Vector2(u1, v));
            }

            prevPos = wallBase;
            hasPrev = true;
        }

        if (worldVertices.Count < 4)
            return null;

        Vector3 center = Vector3.zero;
        for (int i = 0; i < worldVertices.Count; i++)
            center += worldVertices[i];
        center /= worldVertices.Count;

        generatedCenterWorld = recenterToMeshCenter ? center : transform.position;
        Vector3 pivotWorld = generatedCenterWorld;

        for (int i = 0; i < worldVertices.Count; i++)
        {
            Vector3 localVertex = transform.InverseTransformPoint(worldVertices[i]);

            if (recenterToMeshCenter)
            {
                Vector3 localPivot = transform.InverseTransformPoint(pivotWorld);
                localVertex -= localPivot;
            }

            vertices.Add(localVertex);
        }

        for (int i = 0; i < sectionSamples - 1; i++)
        {
            int i0 = i * 2;
            int i1 = i0 + 1;
            int i2 = (i + 1) * 2;
            int i3 = i2 + 1;

            if (attachToLeftWall)
            {
                triangles.Add(i0);
                triangles.Add(i1);
                triangles.Add(i2);

                triangles.Add(i1);
                triangles.Add(i3);
                triangles.Add(i2);
            }
            else
            {
                triangles.Add(i0);
                triangles.Add(i2);
                triangles.Add(i1);

                triangles.Add(i1);
                triangles.Add(i2);
                triangles.Add(i3);
            }
        }

        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        return mesh;
    }

    private float FindNearestT(Vector3 worldPosition)
    {
        int coarseSteps = Mathf.Max(64, spline.SegmentCount * 24);

        float bestT = 0f;
        float bestDistSq = float.MaxValue;

        for (int i = 0; i <= coarseSteps; i++)
        {
            float t = i / (float)coarseSteps;
            Vector3 p = spline.GetPoint(t);
            float d = (worldPosition - p).sqrMagnitude;

            if (d < bestDistSq)
            {
                bestDistSq = d;
                bestT = t;
            }
        }

        float searchRadius = 1f / coarseSteps;

        for (int iter = 0; iter < 5; iter++)
        {
            float a = bestT - searchRadius;
            float b = bestT;
            float c = bestT + searchRadius;

            if (spline.closedLoop)
            {
                a = Mathf.Repeat(a, 1f);
                b = Mathf.Repeat(b, 1f);
                c = Mathf.Repeat(c, 1f);
            }
            else
            {
                a = Mathf.Clamp01(a);
                b = Mathf.Clamp01(b);
                c = Mathf.Clamp01(c);
            }

            float da = (worldPosition - spline.GetPoint(a)).sqrMagnitude;
            float db = (worldPosition - spline.GetPoint(b)).sqrMagnitude;
            float dc = (worldPosition - spline.GetPoint(c)).sqrMagnitude;

            if (da < db && da < dc) bestT = a;
            else if (dc < db && dc < da) bestT = c;
            else bestT = b;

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

        float clampedStartT = spline.closedLoop ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t);
        Vector3 prev = spline.GetPoint(clampedStartT);

        while (accumulated < distanceWorld)
        {
            float nextT = t + stepT;

            if (!spline.closedLoop && nextT > 1f)
                nextT = 1f;

            float evalT = spline.closedLoop ? Mathf.Repeat(nextT, 1f) : Mathf.Clamp01(nextT);
            Vector3 next = spline.GetPoint(evalT);

            accumulated += Vector3.Distance(prev, next);
            prev = next;
            t = nextT;

            if (!spline.closedLoop && Mathf.Approximately(evalT, 1f))
                break;
        }

        return Mathf.Abs(t - centerT);
    }
}