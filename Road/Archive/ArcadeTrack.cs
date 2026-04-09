using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ArcadeTrack : MonoBehaviour
{
    [System.Serializable]
    public struct TrackSample
    {
        public Vector3 position;
        public Vector3 forward;
        public Vector3 right;
        public Vector3 up;
        public float t;
        public float distance;
    }

    [Header("Spline")]
    public bool closedLoop = true;
    public bool autoCollectChildren = true;
    public List<Transform> controlPoints = new List<Transform>();

    [Header("Road")]
    public float roadWidth = 12f;
    public bool flattenUpToWorld = false;

    [Header("Sampling")]
    [Tooltip("Visual mesh density. Larger spacing = fewer tris.")]
    public float meshSampleSpacing = 6f;

    [Tooltip("Collider density. Larger spacing = cheaper collider.")]
    public float colliderSampleSpacing = 12f;

    [Tooltip("Minimum samples per spline segment.")]
    public int minSamplesPerSegment = 3;

    [Header("Walls")]
    public bool generateWalls = true;
    public float wallHeight = 1.5f;

    [Header("Generation")]
    public bool regenerateInEditMode = true;
    public bool generateMeshCollider = true;

    [Header("Debug")]
    public bool drawSplineGizmos = true;
    public bool drawSampleGizmos = false;
    public int gizmoResolutionPerSegment = 20;
    public float gizmoFrameScale = 1.5f;
    public Color splineColor = Color.cyan;
    public Color pointColor = Color.yellow;

    [SerializeField] private List<TrackSample> meshSamples = new List<TrackSample>();
    [SerializeField] private List<TrackSample> colliderSamples = new List<TrackSample>();
    [SerializeField] private float splineLength;

    private MeshFilter meshFilter;
    private MeshCollider meshCollider;
    private Mesh roadMesh;
    private Mesh colliderMesh;

    public IReadOnlyList<TrackSample> Samples => meshSamples;
    public int SampleCount => meshSamples.Count;
    public float SplineLength => splineLength;
    public int ControlPointCount => controlPoints.Count;

    public int SegmentCount
    {
        get
        {
            if (controlPoints == null || controlPoints.Count < 2)
                return 0;

            return closedLoop ? controlPoints.Count : Mathf.Max(0, controlPoints.Count - 1);
        }
    }

    private void OnEnable()
    {
        CacheComponents();
        RefreshControlPoints();
        Generate();
    }

    private void OnValidate()
    {
        if (!regenerateInEditMode)
            return;

        CacheComponents();
        RefreshControlPoints();
        Generate();
    }

    private void CacheComponents()
    {
        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();

        if (generateMeshCollider)
        {
            meshCollider = GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = gameObject.AddComponent<MeshCollider>();
        }
    }

    public void RefreshControlPoints()
    {
        if (!autoCollectChildren)
            return;

        controlPoints.Clear();
        for (int i = 0; i < transform.childCount; i++)
            controlPoints.Add(transform.GetChild(i));
    }

    [ContextMenu("Generate Track")]
    public void Generate()
    {
        if (ControlPointCount < 2 || SegmentCount <= 0)
            return;

        splineLength = EstimateSplineLength();
        BuildSamples(meshSamples, meshSampleSpacing);
        BuildSamples(colliderSamples, colliderSampleSpacing);

        roadMesh = BuildRoadMesh(meshSamples);
        meshFilter.sharedMesh = roadMesh;

        if (generateMeshCollider)
        {
            colliderMesh = BuildRoadMesh(colliderSamples);
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = colliderMesh;
        }
    }

    private void BuildSamples(List<TrackSample> targetSamples, float spacing)
    {
        targetSamples.Clear();

        float safeSpacing = Mathf.Max(0.5f, spacing);
        int byDistance = Mathf.CeilToInt(Mathf.Max(1f, splineLength / safeSpacing));
        int bySegments = Mathf.Max(2, SegmentCount * minSamplesPerSegment);
        int totalSteps = Mathf.Max(byDistance, bySegments);

        float totalDistance = 0f;
        Vector3 prevPos = Vector3.zero;
        bool hasPrev = false;

        for (int i = 0; i <= totalSteps; i++)
        {
            float t = i / (float)totalSteps;
            if (closedLoop && i == totalSteps)
                t = 0f;

            GetFrame(t, out Vector3 pos, out Vector3 forward, out Vector3 right, out Vector3 up);

            if (flattenUpToWorld)
            {
                up = Vector3.up;
                right = Vector3.Cross(up, forward).normalized;
            }

            if (hasPrev)
                totalDistance += Vector3.Distance(prevPos, pos);

            targetSamples.Add(new TrackSample
            {
                position = pos,
                forward = forward.normalized,
                right = right.normalized,
                up = up.normalized,
                t = t,
                distance = totalDistance
            });

            prevPos = pos;
            hasPrev = true;
        }

        if (!closedLoop && targetSamples.Count > 1)
        {
            TrackSample last = targetSamples[targetSamples.Count - 1];
            last.t = 1f;
            targetSamples[targetSamples.Count - 1] = last;
        }
    }

    private Mesh BuildRoadMesh(List<TrackSample> samples)
    {
        Mesh mesh = new Mesh();
        mesh.name = "ArcadeTrackMesh";

        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        int sectionCount = samples.Count;
        if (sectionCount < 2)
            return mesh;

        int segmentCount = sectionCount - 1;
        float halfWidth = roadWidth * 0.5f;

        for (int i = 0; i < sectionCount; i++)
        {
            TrackSample s = samples[i];

            Vector3 left = s.position - s.right * halfWidth;
            Vector3 right = s.position + s.right * halfWidth;

            vertices.Add(left);
            vertices.Add(right);

            normals.Add(s.up);
            normals.Add(s.up);

            float v = s.distance;
            uvs.Add(new Vector2(0f, v));
            uvs.Add(new Vector2(1f, v));
        }

        for (int i = 0; i < segmentCount; i++)
        {
            int i0 = i * 2;
            int i1 = i0 + 1;
            int i2 = ((i + 1) % sectionCount) * 2;
            int i3 = i2 + 1;

            triangles.Add(i0);
            triangles.Add(i2);
            triangles.Add(i1);

            triangles.Add(i1);
            triangles.Add(i2);
            triangles.Add(i3);
        }

        if (generateWalls)
            BuildWalls(samples, vertices, normals, uvs, triangles, halfWidth);

        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private void BuildWalls(
        List<TrackSample> samples,
        List<Vector3> vertices,
        List<Vector3> normals,
        List<Vector2> uvs,
        List<int> triangles,
        float halfWidth)
    {
        int count = samples.Count;

        AddWallStrip(samples, vertices, normals, uvs, triangles, halfWidth, true);
        AddWallStrip(samples, vertices, normals, uvs, triangles, halfWidth, false);
    }

    private void AddWallStrip(
        List<TrackSample> samples,
        List<Vector3> vertices,
        List<Vector3> normals,
        List<Vector2> uvs,
        List<int> triangles,
        float halfWidth,
        bool leftSide)
    {
        int startIndex = vertices.Count;
        int count = samples.Count;
        int segmentCount = count - 1;
        float sideSign = leftSide ? -1f : 1f;

        for (int i = 0; i < count; i++)
        {
            TrackSample s = samples[i];
            Vector3 edge = s.position + s.right * halfWidth * sideSign;
            Vector3 top = edge + s.up * wallHeight;
            Vector3 outward = s.right * sideSign;

            vertices.Add(edge);
            vertices.Add(top);

            normals.Add(outward);
            normals.Add(outward);

            float v = s.distance;
            uvs.Add(new Vector2(0f, v));
            uvs.Add(new Vector2(1f, v));
        }

        for (int i = 0; i < segmentCount; i++)
        {
            int i0 = startIndex + i * 2;
            int i1 = i0 + 1;
            int i2 = startIndex + ((i + 1) % count) * 2;
            int i3 = i2 + 1;

            if (leftSide)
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
    }

    public int GetClosestSampleIndex(Vector3 position)
    {
        int bestIndex = -1;
        float bestSqrDist = float.MaxValue;

        for (int i = 0; i < meshSamples.Count; i++)
        {
            float sqrDist = (meshSamples[i].position - position).sqrMagnitude;
            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    public TrackSample GetSample(int index)
    {
        if (meshSamples.Count == 0)
            return default;

        if (closedLoop)
            index = ((index % meshSamples.Count) + meshSamples.Count) % meshSamples.Count;
        else
            index = Mathf.Clamp(index, 0, meshSamples.Count - 1);

        return meshSamples[index];
    }

    public Vector3 GetPoint(float t)
    {
        if (controlPoints == null || controlPoints.Count < 2)
            return transform.position;

        int count = controlPoints.Count;

        if (closedLoop)
        {
            t = Mathf.Repeat(t, 1f);
            float scaledT = t * count;
            int i1 = Mathf.FloorToInt(scaledT) % count;
            float localT = scaledT - Mathf.Floor(scaledT);

            int i0 = Mod(i1 - 1, count);
            int i2 = Mod(i1 + 1, count);
            int i3 = Mod(i1 + 2, count);

            return CatmullRom(
                controlPoints[i0].position,
                controlPoints[i1].position,
                controlPoints[i2].position,
                controlPoints[i3].position,
                localT
            );
        }
        else
        {
            t = Mathf.Clamp01(t);
            float scaledT = t * (count - 1);
            int i1 = Mathf.FloorToInt(scaledT);
            float localT = scaledT - i1;

            int i0 = Mathf.Clamp(i1 - 1, 0, count - 1);
            int i2 = Mathf.Clamp(i1 + 1, 0, count - 1);
            int i3 = Mathf.Clamp(i1 + 2, 0, count - 1);

            return CatmullRom(
                controlPoints[i0].position,
                controlPoints[i1].position,
                controlPoints[i2].position,
                controlPoints[i3].position,
                localT
            );
        }
    }

    public Vector3 GetTangent(float t)
    {
        float dt = 0.001f;
        Vector3 p1 = GetPoint(Mathf.Clamp01(t));
        Vector3 p2 = GetPoint(closedLoop ? Mathf.Repeat(t + dt, 1f) : Mathf.Clamp01(t + dt));
        return (p2 - p1).normalized;
    }

    public void GetFrame(float t, out Vector3 position, out Vector3 forward, out Vector3 right, out Vector3 up)
    {
        position = GetPoint(t);
        forward = GetTangent(t);

        right = Vector3.Cross(Vector3.up, forward).normalized;
        if (right.sqrMagnitude < 0.0001f)
            right = Vector3.right;

        up = Vector3.Cross(forward, right).normalized;
        right = Vector3.Cross(up, forward).normalized;
    }

    private float EstimateSplineLength(float stepSize = 0.01f)
    {
        float len = 0f;
        Vector3 lastPosition = GetPoint(0f);

        for (float t = stepSize; t <= 1f; t += stepSize)
        {
            Vector3 pos = GetPoint(Mathf.Min(t, 1f));
            len += Vector3.Distance(lastPosition, pos);
            lastPosition = pos;
        }

        return len;
    }

    private static int Mod(int x, int m)
    {
        return (x % m + m) % m;
    }

    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    private void OnDrawGizmos()
    {
        if (!drawSplineGizmos)
            return;

        if (autoCollectChildren)
            RefreshControlPoints();

        if (controlPoints == null || controlPoints.Count < 2)
            return;

        Gizmos.color = pointColor;
        foreach (Transform point in controlPoints)
        {
            if (point != null)
                Gizmos.DrawSphere(point.position, 0.4f);
        }

        Gizmos.color = splineColor;
        Vector3 prev = GetPoint(0f);
        int steps = Mathf.Max(8, SegmentCount * gizmoResolutionPerSegment);

        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector3 curr = GetPoint(t);
            Gizmos.DrawLine(prev, curr);
            prev = curr;
        }

        if (drawSampleGizmos)
        {
            for (int i = 0; i < meshSamples.Count; i++)
            {
                TrackSample s = meshSamples[i];

                Gizmos.color = Color.green;
                Gizmos.DrawLine(s.position, s.position + s.forward * gizmoFrameScale);

                Gizmos.color = Color.red;
                Gizmos.DrawLine(s.position, s.position + s.right * gizmoFrameScale);

                Gizmos.color = Color.blue;
                Gizmos.DrawLine(s.position, s.position + s.up * gizmoFrameScale);
            }
        }
    }
}