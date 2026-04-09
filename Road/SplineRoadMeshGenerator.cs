using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(SimpleSpline))]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SplineRoadMeshGenerator : MonoBehaviour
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

    [Header("Road Shape")]
    public float roadWidth = 12f;
    public int samplesPerSegment = 16;
    public bool flattenUpToWorld = false;
    [Min(1)]
    public int widthSubdivisions = 4;

    [Header("Walls")]
    public bool generateWalls = true;
    public float wallHeight = 1.5f;
    public bool generateWallColliders = true;
    public string wallLayerName = "Wall";
    public Material wallMaterial;

    [Header("Generation")]
    public bool regenerateInEditMode = true;
    public bool generateMeshCollider = true;

    [Header("Debug")]
    public bool drawSampleGizmos = false;
    public float gizmoFrameScale = 1.5f;

    [SerializeField] private List<TrackSample> samples = new List<TrackSample>();

    private SimpleSpline spline;
    private MeshFilter meshFilter;
    private MeshCollider meshCollider;
    private MeshRenderer meshRenderer;

    private GameObject leftWallObject;
    private GameObject rightWallObject;

    public IReadOnlyList<TrackSample> Samples => samples;
    public int SampleCount => samples.Count;
    public float HalfRoadWidth => roadWidth * 0.5f;

    public bool TryGetClosestTrackSample(Vector3 worldPosition, out TrackSample sample)
    {
        sample = default;

        if (samples == null || samples.Count == 0)
            return false;

        int index = GetClosestSampleIndex(worldPosition);
        if (index < 0)
            return false;

        sample = GetSample(index);
        return true;
    }

    public bool TryGetTrackAssistData(
        Vector3 worldPosition,
        out Vector3 center,
        out Vector3 forward,
        out Vector3 right,
        out Vector3 up,
        out float halfWidth)
    {
        center = Vector3.zero;
        forward = Vector3.forward;
        right = Vector3.right;
        up = Vector3.up;
        halfWidth = roadWidth * 0.5f;

        if (!TryGetClosestTrackSample(worldPosition, out TrackSample sample))
            return false;

        center = sample.position;
        forward = sample.forward.normalized;
        right = sample.right.normalized;
        up = sample.up.normalized;
        halfWidth = roadWidth * 0.5f;
        return true;
    }

    private void OnEnable()
    {
        CacheComponents();
        Generate();
    }

    private void OnValidate()
    {
        if (!regenerateInEditMode)
            return;

        CacheComponents();
        Generate();
    }

    private void CacheComponents()
    {
        if (spline == null)
            spline = GetComponent<SimpleSpline>();

        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();

        if (meshRenderer == null)
            meshRenderer = GetComponent<MeshRenderer>();

        if (generateMeshCollider)
        {
            meshCollider = GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = gameObject.AddComponent<MeshCollider>();
        }
    }

    [ContextMenu("Generate Road Mesh")]
    public void Generate()
    {
        if (spline == null)
            spline = GetComponent<SimpleSpline>();

        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();

        if (meshRenderer == null)
            meshRenderer = GetComponent<MeshRenderer>();

        if (spline == null || spline.ControlPointCount < 2 || spline.SegmentCount <= 0)
            return;

        BuildSamples();

        Mesh roadMesh = BuildRoadMesh();
        meshFilter.sharedMesh = roadMesh;

        if (generateMeshCollider)
        {
            if (meshCollider == null)
                meshCollider = GetComponent<MeshCollider>() ?? gameObject.AddComponent<MeshCollider>();

            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = roadMesh;
        }

        if (generateWalls)
            GenerateSeparateWalls();
        else
            ClearWallObjects();
    }

    private void BuildSamples()
    {
        samples.Clear();

        int totalSteps = Mathf.Max(2, spline.SegmentCount * samplesPerSegment);
        float totalDistance = 0f;

        Vector3 prevPos = Vector3.zero;
        bool hasPrev = false;

        for (int i = 0; i <= totalSteps; i++)
        {
            float t = i / (float)totalSteps;
            if (spline.closedLoop && i == totalSteps)
                t = 0f;

            spline.GetFrame(t, out Vector3 pos, out Vector3 forward, out Vector3 right, out Vector3 up);

            if (flattenUpToWorld)
            {
                up = Vector3.up;
                right = Vector3.Cross(up, forward).normalized;
            }

            if (hasPrev)
                totalDistance += Vector3.Distance(prevPos, pos);

            samples.Add(new TrackSample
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

        if (!spline.closedLoop && samples.Count > 1)
        {
            TrackSample last = samples[samples.Count - 1];
            last.t = 1f;
            samples[samples.Count - 1] = last;
        }
    }

    private Mesh BuildRoadMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "SplineRoadMesh";

        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        int sectionCount = samples.Count;
        if (sectionCount < 2)
            return mesh;

        int segmentCount = sectionCount - 1;
        float halfWidth = roadWidth * 0.5f;
        int columns = Mathf.Max(1, widthSubdivisions);
        int vertsPerSection = columns + 1;

        for (int i = 0; i < sectionCount; i++)
        {
            TrackSample s = samples[i];
            Vector3 localUp = transform.InverseTransformDirection(s.up).normalized;

            for (int x = 0; x <= columns; x++)
            {
                float tAcross = x / (float)columns;          // 0 -> 1
                float lateral = Mathf.Lerp(-halfWidth, halfWidth, tAcross);

                Vector3 worldPoint = s.position + s.right * lateral;
                Vector3 localPoint = transform.InverseTransformPoint(worldPoint);

                vertices.Add(localPoint);
                normals.Add(localUp);

                float u = tAcross;
                float v = s.distance;
                uvs.Add(new Vector2(u, v));
            }
        }

        for (int i = 0; i < segmentCount; i++)
        {
            int row0 = i * vertsPerSection;
            int row1 = (i + 1) * vertsPerSection;

            for (int x = 0; x < columns; x++)
            {
                int i0 = row0 + x;
                int i1 = row0 + x + 1;
                int i2 = row1 + x;
                int i3 = row1 + x + 1;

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

    private void GenerateSeparateWalls()
    {
        EnsureWallObjects();

        Mesh leftMesh = BuildWallMesh(true);
        Mesh rightMesh = BuildWallMesh(false);

        ApplyMeshToSibling(leftWallObject, leftMesh);
        ApplyMeshToSibling(rightWallObject, rightMesh);

        ApplyWallSettings(leftWallObject, "GeneratedLeftWall");
        ApplyWallSettings(rightWallObject, "GeneratedRightWall");
    }

    private Mesh BuildWallMesh(bool isLeft)
    {
        Mesh mesh = new Mesh();
        mesh.name = isLeft ? "LeftWallMesh" : "RightWallMesh";

        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        int count = samples.Count;
        if (count < 2)
            return mesh;

        int segmentCount = count - 1;
        float halfWidth = roadWidth * 0.5f;
        float sideSign = isLeft ? -1f : 1f;

        for (int i = 0; i < count; i++)
        {
            TrackSample s = samples[i];

            Vector3 edgeWorld = s.position + s.right * halfWidth * sideSign;
            Vector3 topWorld = edgeWorld + s.up * wallHeight;

            Vector3 edgeLocal = edgeWorld;
            Vector3 topLocal = topWorld;
            Vector3 outwardLocal = (s.right * sideSign).normalized;

            vertices.Add(edgeLocal);
            vertices.Add(topLocal);

            normals.Add(outwardLocal);
            normals.Add(outwardLocal);

            float v = s.distance;
            uvs.Add(new Vector2(0f, v));
            uvs.Add(new Vector2(1f, v));
        }

        for (int i = 0; i < segmentCount; i++)
        {
            int i0 = i * 2;
            int i1 = i0 + 1;
            int i2 = ((i + 1) % count) * 2;
            int i3 = i2 + 1;

            if (isLeft)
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

    private void EnsureWallObjects()
    {
        Transform parent = transform.parent;

        leftWallObject = GetOrCreateSibling("GeneratedLeftWall", parent);
        rightWallObject = GetOrCreateSibling("GeneratedRightWall", parent);
    }

    private GameObject GetOrCreateSibling(string objectName, Transform parent)
    {
        Transform found = null;

        if (parent != null)
            found = parent.Find(objectName);
        else
        {
            GameObject existing = GameObject.Find(objectName);
            if (existing != null)
                found = existing.transform;
        }

        if (found != null)
            return found.gameObject;

        GameObject obj = new GameObject(objectName);

        if (parent != null)
            obj.transform.SetParent(parent, false);

        obj.transform.position = Vector3.zero;
        obj.transform.rotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;

        obj.AddComponent<MeshFilter>();
        obj.AddComponent<MeshRenderer>();

        return obj;
    }

    private void ApplyMeshToSibling(GameObject sibling, Mesh mesh)
    {
        MeshFilter mf = sibling.GetComponent<MeshFilter>();
        if (mf == null)
            mf = sibling.AddComponent<MeshFilter>();

        mf.sharedMesh = mesh;

        MeshCollider mc = sibling.GetComponent<MeshCollider>();
        if (generateWallColliders)
        {
            if (mc == null)
                mc = sibling.AddComponent<MeshCollider>();

            mc.sharedMesh = null;
            mc.sharedMesh = mesh;
        }
        else if (mc != null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) DestroyImmediate(mc);
            else Destroy(mc);
#else
            Destroy(mc);
#endif
        }
    }

    private void ApplyWallSettings(GameObject sibling, string objectName)
    {
        sibling.name = objectName;

        int wallLayer = LayerMask.NameToLayer(wallLayerName);
        if (wallLayer >= 0)
            sibling.layer = wallLayer;

        MeshRenderer mr = sibling.GetComponent<MeshRenderer>();
        if (mr == null)
            mr = sibling.AddComponent<MeshRenderer>();

        if (wallMaterial != null)
            mr.sharedMaterial = wallMaterial;
        else if (meshRenderer != null)
            mr.sharedMaterial = meshRenderer.sharedMaterial;
    }

    private void ClearWallObjects()
    {
        DestroySiblingIfExists("GeneratedLeftWall");
        DestroySiblingIfExists("GeneratedRightWall");
    }

    private void DestroySiblingIfExists(string objectName)
    {
        Transform target = null;

        if (transform.parent != null)
            target = transform.parent.Find(objectName);
        else
        {
            GameObject existing = GameObject.Find(objectName);
            if (existing != null)
                target = existing.transform;
        }

        if (target == null)
            return;

#if UNITY_EDITOR
        if (!Application.isPlaying)
            DestroyImmediate(target.gameObject);
        else
            Destroy(target.gameObject);
#else
        Destroy(target.gameObject);
#endif
    }

    public int GetClosestSampleIndex(Vector3 position)
    {
        int bestIndex = -1;
        float bestSqrDist = float.MaxValue;

        for (int i = 0; i < samples.Count; i++)
        {
            float sqrDist = (samples[i].position - position).sqrMagnitude;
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
        if (samples.Count == 0)
            return default;

        if (spline.closedLoop)
        {
            index = ((index % samples.Count) + samples.Count) % samples.Count;
            return samples[index];
        }

        index = Mathf.Clamp(index, 0, samples.Count - 1);
        return samples[index];
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawSampleGizmos || samples == null || samples.Count == 0)
            return;

        for (int i = 0; i < samples.Count; i++)
        {
            TrackSample s = samples[i];

            Gizmos.color = Color.green;
            Gizmos.DrawLine(s.position, s.position + s.forward * gizmoFrameScale);

            Gizmos.color = Color.red;
            Gizmos.DrawLine(s.position, s.position + s.right * gizmoFrameScale);

            Gizmos.color = Color.blue;
            Gizmos.DrawLine(s.position, s.position + s.up * gizmoFrameScale);
        }
    }
}