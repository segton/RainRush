using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(BezierSpline))]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SplineRoadMesh : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BezierSpline spline;

    [Header("Road")]
    [SerializeField] private float roadWidth = 12f;
    [SerializeField] private bool generateMeshCollider = true;

    [Header("UV")]
    [SerializeField] private float uvTiling = 1f;

    private MeshFilter meshFilter;
    private MeshCollider meshCollider;
    private Mesh generatedMesh;

    private void Awake()
    {
        CacheReferences();
        Subscribe();
        RebuildMesh();
    }

    private void OnEnable()
    {
        CacheReferences();
        Subscribe();
        RebuildMesh();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnValidate()
    {
        CacheReferences();
        RebuildMesh();
    }

    private void CacheReferences()
    {
        if (spline == null)
            spline = GetComponent<BezierSpline>();

        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();

        if (generateMeshCollider)
        {
            if (meshCollider == null)
                meshCollider = GetComponent<MeshCollider>();

            if (meshCollider == null)
                meshCollider = gameObject.AddComponent<MeshCollider>();
        }
    }

    private void Subscribe()
    {
        if (spline != null)
        {
            spline.OnDirty -= HandleSplineDirty;
            spline.OnDirty += HandleSplineDirty;
        }
    }

    private void Unsubscribe()
    {
        if (spline != null)
            spline.OnDirty -= HandleSplineDirty;
    }

    private void HandleSplineDirty()
    {
        RebuildMesh();
    }

    [ContextMenu("Rebuild Mesh")]
    public void RebuildMesh()
    {
        if (spline == null || spline.Samples == null || spline.Samples.Count < 2)
            return;

        if (generatedMesh != null)
        {
            if (Application.isPlaying)
                Destroy(generatedMesh);
            else
                DestroyImmediate(generatedMesh);
        }

        generatedMesh = new Mesh
        {
            name = "SplineRoadMesh"
        };

        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        float halfWidth = roadWidth * 0.5f;
        int count = spline.Samples.Count;

        for (int i = 0; i < count; i++)
        {
            BezierSpline.SplineSample sample = spline.Samples[i];

            Vector3 left = transform.InverseTransformPoint(sample.position - sample.right * halfWidth);
            Vector3 right = transform.InverseTransformPoint(sample.position + sample.right * halfWidth);
            Vector3 normal = transform.InverseTransformDirection(sample.up);

            vertices.Add(left);
            vertices.Add(right);

            normals.Add(normal);
            normals.Add(normal);

            float v = sample.distance * uvTiling;
            uvs.Add(new Vector2(0f, v));
            uvs.Add(new Vector2(1f, v));
        }

        int segmentCount = spline.ClosedLoop ? count : count - 1;

        for (int i = 0; i < segmentCount - 1; i++)
        {
            AddQuadTriangles(i * 2, (i + 1) * 2, triangles);
        }

        if (spline.ClosedLoop)
        {
            AddQuadTriangles((count - 1) * 2, 0, triangles);
        }

        generatedMesh.SetVertices(vertices);
        generatedMesh.SetNormals(normals);
        generatedMesh.SetUVs(0, uvs);
        generatedMesh.SetTriangles(triangles, 0);
        generatedMesh.RecalculateBounds();

        meshFilter.sharedMesh = generatedMesh;

        if (generateMeshCollider)
        {
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = generatedMesh;
        }
    }

    private static void AddQuadTriangles(int startA, int startB, List<int> triangles)
    {
        int a0 = startA;
        int a1 = startA + 1;
        int b0 = startB;
        int b1 = startB + 1;

        triangles.Add(a0);
        triangles.Add(b0);
        triangles.Add(a1);

        triangles.Add(a1);
        triangles.Add(b0);
        triangles.Add(b1);
    }
}