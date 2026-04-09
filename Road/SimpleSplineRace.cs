using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class SimpleSplineRace : MonoBehaviour
{
    [Header("Spline Reference")]
    public SimpleSpline spline;

    [Header("Race Direction")]
    [Range(0f, 1f)] public float startT = 0f;
    public bool forwardDirection = true;

    [Header("Markers")]
    public Transform startFinishMarker;
    public Transform directionMarker;
    public bool useStartFinishMarker = true;
    public bool useDirectionMarker = true;

    [Header("Sampling")]
    [Min(32)] public int progressSampleCount = 512;

    [Header("Gizmos")]
    public bool drawRaceGizmos = true;
    public Color startSphereColor = Color.green;
    public Color finishLineColor = Color.white;
    public Color directionArrowColor = Color.yellow;
    public Color markerLinkColor = Color.cyan;
    public float startLineHalfWidth = 3f;
    public float arrowLength = 5f;
    public float sphereRadius = 0.5f;

    private readonly List<float> sampleT = new();
    private readonly List<Vector3> samplePoints = new();

    public Vector3 StartFinishWorldPosition =>
        spline != null ? spline.GetPoint(startT) : transform.position;

    public Vector3 RaceForwardAtStart
    {
        get
        {
            if (spline == null)
                return transform.forward;

            Vector3 tangent = spline.GetTangent(startT).normalized;
            return forwardDirection ? tangent : -tangent;
        }
    }

    private void Reset()
    {
        if (spline == null)
            spline = GetComponent<SimpleSpline>();
    }

    private void Awake()
    {
        if (spline == null)
            spline = GetComponent<SimpleSpline>();

        RebuildSamples();
        ApplyMarkerSetup();
    }

    private void OnValidate()
    {
        if (spline == null)
            spline = GetComponent<SimpleSpline>();

        RebuildSamples();
        ApplyMarkerSetup();
    }

    [ContextMenu("Rebuild Samples")]
    public void RebuildSamples()
    {
        sampleT.Clear();
        samplePoints.Clear();

        if (spline == null || spline.ControlPointCount < 2)
            return;

        int count = Mathf.Max(32, progressSampleCount);

        for (int i = 0; i <= count; i++)
        {
            float t = i / (float)count;
            sampleT.Add(t);
            samplePoints.Add(spline.GetPoint(t));
        }
    }

    [ContextMenu("Snap Start To StartFinishMarker")]
    public void SnapStartToMarker()
    {
        if (spline == null || startFinishMarker == null)
            return;

        if (TryGetClosestRawT(startFinishMarker.position, out float rawT, out _))
            startT = rawT;
    }

    [ContextMenu("Set Direction From DirectionMarker")]
    public void SetDirectionFromMarker()
    {
        if (spline == null || startFinishMarker == null || directionMarker == null)
            return;

        if (!TryGetClosestRawT(startFinishMarker.position, out float rawT, out _))
            return;

        startT = rawT;

        Vector3 splineTangent = spline.GetTangent(rawT).normalized;
        Vector3 intendedDirection = (directionMarker.position - startFinishMarker.position).normalized;

        if (intendedDirection.sqrMagnitude < 0.0001f)
            return;

        float dot = Vector3.Dot(intendedDirection, splineTangent);
        forwardDirection = dot >= 0f;
    }

    [ContextMenu("Apply Marker Setup")]
    public void ApplyMarkerSetup()
    {
        if (spline == null)
            return;

        if (useStartFinishMarker && startFinishMarker != null)
            SnapStartToMarker();

        if (useDirectionMarker && startFinishMarker != null && directionMarker != null)
            SetDirectionFromMarker();
    }

    public float GetDirectionalProgress01(float rawT)
    {
        rawT = Mathf.Repeat(rawT, 1f);

        float shifted = forwardDirection
            ? Mathf.Repeat(rawT - startT, 1f)
            : Mathf.Repeat(startT - rawT, 1f);

        return shifted;
    }

    public float GetRawTFromDirectionalProgress(float progress01)
    {
        progress01 = Mathf.Repeat(progress01, 1f);

        float rawT = forwardDirection
            ? startT + progress01
            : startT - progress01;

        return Mathf.Repeat(rawT, 1f);
    }

    public Vector3 GetPointFromDirectionalProgress(float progress01)
    {
        return spline.GetPoint(GetRawTFromDirectionalProgress(progress01));
    }

    public Vector3 GetTangentFromDirectionalProgress(float progress01)
    {
        Vector3 tangent = spline.GetTangent(GetRawTFromDirectionalProgress(progress01)).normalized;
        return forwardDirection ? tangent : -tangent;
    }

    public bool TryGetDirectionalProgress(Vector3 worldPos, out float progress01, out float rawT)
    {
        progress01 = 0f;
        rawT = 0f;

        if (!TryGetClosestRawT(worldPos, out rawT, out _))
            return false;

        progress01 = GetDirectionalProgress01(rawT);
        return true;
    }

    public bool TryGetClosestRawT(Vector3 worldPos, out float rawT, out float sqrDistance)
    {
        rawT = 0f;
        sqrDistance = float.MaxValue;

        if (spline == null || samplePoints.Count == 0)
            return false;

        int bestIndex = 0;
        float bestSqr = float.MaxValue;

        for (int i = 0; i < samplePoints.Count; i++)
        {
            float d = (samplePoints[i] - worldPos).sqrMagnitude;
            if (d < bestSqr)
            {
                bestSqr = d;
                bestIndex = i;
            }
        }

        int prev = Mathf.Max(0, bestIndex - 1);
        int next = Mathf.Min(samplePoints.Count - 1, bestIndex + 1);

        float bestT = sampleT[bestIndex];
        Vector3 bestPoint = samplePoints[bestIndex];

        RefineSegment(worldPos, prev, bestIndex, ref bestT, ref bestPoint, ref bestSqr);
        RefineSegment(worldPos, bestIndex, next, ref bestT, ref bestPoint, ref bestSqr);

        rawT = bestT;
        sqrDistance = bestSqr;
        return true;
    }

    private void RefineSegment(
        Vector3 worldPos,
        int indexA,
        int indexB,
        ref float bestT,
        ref Vector3 bestPoint,
        ref float bestSqr)
    {
        if (indexA == indexB)
            return;

        float tA = sampleT[indexA];
        float tB = sampleT[indexB];

        const int refineSteps = 12;
        for (int i = 0; i <= refineSteps; i++)
        {
            float t = Mathf.Lerp(tA, tB, i / (float)refineSteps);
            Vector3 p = spline.GetPoint(t);
            float sqr = (p - worldPos).sqrMagnitude;

            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                bestT = t;
                bestPoint = p;
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (!drawRaceGizmos || spline == null || spline.ControlPointCount < 2)
            return;

        Vector3 startPos = spline.GetPoint(startT);
        Vector3 tangent = spline.GetTangent(startT).normalized;
        Vector3 raceForward = forwardDirection ? tangent : -tangent;

        Vector3 up = Vector3.up;
        Vector3 right = Vector3.Cross(up, raceForward).normalized;
        if (right.sqrMagnitude < 0.0001f)
            right = Vector3.right;

        Gizmos.color = startSphereColor;
        Gizmos.DrawSphere(startPos, sphereRadius);

        Gizmos.color = finishLineColor;
        Gizmos.DrawLine(startPos - right * startLineHalfWidth, startPos + right * startLineHalfWidth);

        Gizmos.color = directionArrowColor;
        Gizmos.DrawLine(startPos, startPos + raceForward * arrowLength);

        Vector3 arrowTip = startPos + raceForward * arrowLength;
        Vector3 arrowSideA = Quaternion.AngleAxis(160f, up) * raceForward;
        Vector3 arrowSideB = Quaternion.AngleAxis(-160f, up) * raceForward;
        Gizmos.DrawLine(arrowTip, arrowTip + arrowSideA * 1.2f);
        Gizmos.DrawLine(arrowTip, arrowTip + arrowSideB * 1.2f);

        if (startFinishMarker != null)
        {
            Gizmos.color = markerLinkColor;
            Gizmos.DrawLine(startFinishMarker.position, startPos);
            Gizmos.DrawSphere(startFinishMarker.position, 0.25f);
        }

        if (startFinishMarker != null && directionMarker != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(startFinishMarker.position, directionMarker.position);
            Gizmos.DrawSphere(directionMarker.position, 0.2f);
        }
    }
}