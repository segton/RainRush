using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class SimpleSpline : MonoBehaviour
{

    [Header("Control Points")]
    public Transform controlPointRoot;

    [Header("Spline")]
    public bool closedLoop = true;

    [Tooltip("If empty, all direct children of this GameObject will be used as control points.")]
    public List<Transform> controlPoints = new List<Transform>();

    [Header("Debug")]
    public bool autoCollectChildren = true;
    public bool drawSplineGizmos = true;
    public int gizmoResolutionPerSegment = 20;
    public Color splineColor = Color.cyan;
    public Color pointColor = Color.yellow;

    private void OnValidate()
    {
        if (autoCollectChildren)
            RefreshControlPoints();
    }

    public void RefreshControlPoints()
    {
        controlPoints.Clear();

        Transform root = controlPointRoot != null ? controlPointRoot : transform;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);

            if (!child.gameObject.activeInHierarchy)
                continue;

            controlPoints.Add(child);
        }
    }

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

    // --------------------------
    // Core Sampling
    // --------------------------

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

    // --------------------------
    // NEW: Control point up vector
    // --------------------------

    private Vector3 GetControlPointUp(int index)
    {
        if (controlPoints == null || controlPoints.Count == 0)
            return Vector3.up;

        index = closedLoop
            ? Mod(index, controlPoints.Count)
            : Mathf.Clamp(index, 0, controlPoints.Count - 1);

        Transform cp = controlPoints[index];
        if (cp == null)
            return Vector3.up;

        return cp.up.normalized;
    }

    // --------------------------
    // NEW: Bank-aware frame
    // --------------------------

    public void GetFrame(float t, out Vector3 position, out Vector3 forward, out Vector3 right, out Vector3 up)
    {
        position = GetPoint(t);
        forward = GetTangent(t);

        if (controlPoints == null || controlPoints.Count < 2)
        {
            right = Vector3.right;
            up = Vector3.up;
            return;
        }

        int count = controlPoints.Count;

        int i1;
        float localT;

        if (closedLoop)
        {
            t = Mathf.Repeat(t, 1f);
            float scaledT = t * count;
            i1 = Mathf.FloorToInt(scaledT) % count;
            localT = scaledT - Mathf.Floor(scaledT);
        }
        else
        {
            t = Mathf.Clamp01(t);
            float scaledT = t * (count - 1);
            i1 = Mathf.FloorToInt(scaledT);
            localT = scaledT - i1;
            i1 = Mathf.Clamp(i1, 0, count - 2);
        }

        int i2 = closedLoop ? Mod(i1 + 1, count) : Mathf.Clamp(i1 + 1, 0, count - 1);

        Vector3 upA = GetControlPointUp(i1);
        Vector3 upB = GetControlPointUp(i2);

        // Smooth banking
        up = Vector3.Slerp(upA, upB, localT).normalized;

        // Build orthonormal basis
        right = Vector3.Cross(up, forward).normalized;
        if (right.sqrMagnitude < 0.0001f)
            right = Vector3.right;

        up = Vector3.Cross(forward, right).normalized;
        right = Vector3.Cross(up, forward).normalized;
    }

    // --------------------------
    // Helpers
    // --------------------------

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

        if (closedLoop)
        {
            Gizmos.DrawLine(prev, GetPoint(0f));
        }
    }
}