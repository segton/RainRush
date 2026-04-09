using System;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class BezierSpline : MonoBehaviour
{
    public event Action OnDirty;

    public enum HandleMode
    {
        Free,
        Mirrored,
        Aligned
    }

    [Serializable]
    public class Anchor
    {
        public Vector3 position;
        public Vector3 handleIn = new Vector3(-2f, 0f, 0f);
        public Vector3 handleOut = new Vector3(2f, 0f, 0f);
        public HandleMode handleMode = HandleMode.Free;
    }

    [Serializable]
    public struct SplineSample
    {
        public float t;
        public float distance;
        public Vector3 position;
        public Vector3 forward;
        public Vector3 right;
        public Vector3 up;
    }

    [Header("Spline")]
    [SerializeField] private bool closedLoop = true;
    [SerializeField] private Vector3 splineNormal = Vector3.up;
    [SerializeField] private List<Anchor> anchors = new List<Anchor>();

    [Header("Sampling")]
    [SerializeField] private float pointsPerUnit = 1.5f;
    [SerializeField] private int minSamplesPerSegment = 12;
    [SerializeField] private bool autoRebuild = true;

    [Header("Editor")]
    [SerializeField] private bool showLabels = true;
    [SerializeField] private bool showDirections = true;
    [SerializeField] private bool showNormals = false;
    [SerializeField] private bool showSampleDots = false;
    [SerializeField] private float sampleDotSize = 0.12f;

    [SerializeField] private List<SplineSample> samples = new List<SplineSample>();
    [SerializeField] private float splineLength;

    public bool ClosedLoop => closedLoop;
    public Vector3 SplineNormal => splineNormal.normalized;
    public IReadOnlyList<Anchor> Anchors => anchors;
    public IReadOnlyList<SplineSample> Samples => samples;
    public float SplineLength => splineLength;

    public int SegmentCount
    {
        get
        {
            if (anchors == null || anchors.Count < 2)
                return 0;

            return closedLoop ? anchors.Count : anchors.Count - 1;
        }
    }

    private void Reset()
    {
        anchors = new List<Anchor>
        {
            new Anchor
            {
                position = new Vector3(-5f, 0f, 0f),
                handleIn = new Vector3(-2f, 0f, 0f),
                handleOut = new Vector3(2f, 0f, 0f)
            },
            new Anchor
            {
                position = new Vector3(5f, 0f, 0f),
                handleIn = new Vector3(-2f, 0f, 0f),
                handleOut = new Vector3(2f, 0f, 0f)
            }
        };

        RebuildSamples();
    }

    private void OnValidate()
    {
        if (autoRebuild)
            SetDirty();
    }

    private void Awake()
    {
        RebuildSamples();
    }

    public void SetClosedLoop(bool value)
    {
        if (closedLoop == value) return;
        closedLoop = value;
        SetDirty();
    }

    public void SetSplineNormal(Vector3 value)
    {
        splineNormal = value.sqrMagnitude < 0.0001f ? Vector3.up : value.normalized;
        SetDirty();
    }

    public void SetDirty()
    {
        RebuildSamples();
        OnDirty?.Invoke();
    }

    public void AddAnchor()
    {
        if (anchors == null)
            anchors = new List<Anchor>();

        if (anchors.Count == 0)
        {
            anchors.Add(new Anchor { position = Vector3.zero });
            anchors.Add(new Anchor { position = Vector3.right * 8f });
        }
        else
        {
            Anchor last = anchors[anchors.Count - 1];
            Vector3 forward = Vector3.forward;

            if (anchors.Count >= 2)
                forward = (last.position - anchors[anchors.Count - 2].position).normalized;

            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;

            anchors.Add(new Anchor
            {
                position = last.position + forward * 8f,
                handleIn = -forward * 2f,
                handleOut = forward * 2f,
                handleMode = HandleMode.Free
            });
        }

        SetDirty();
    }

    public void RemoveLastAnchor()
    {
        if (anchors == null || anchors.Count <= 2)
            return;

        anchors.RemoveAt(anchors.Count - 1);
        SetDirty();
    }

    public void FlattenY()
    {
        for (int i = 0; i < anchors.Count; i++)
        {
            Anchor a = anchors[i];
            a.position.y = 0f;
            a.handleIn.y = 0f;
            a.handleOut.y = 0f;
        }

        SetDirty();
    }

    public void FlattenZ()
    {
        for (int i = 0; i < anchors.Count; i++)
        {
            Anchor a = anchors[i];
            a.position.z = 0f;
            a.handleIn.z = 0f;
            a.handleOut.z = 0f;
        }

        SetDirty();
    }

    public Anchor GetAnchor(int index)
    {
        if (anchors == null || anchors.Count == 0)
            return null;

        if (closedLoop)
        {
            index = Mod(index, anchors.Count);
            return anchors[index];
        }

        index = Mathf.Clamp(index, 0, anchors.Count - 1);
        return anchors[index];
    }

    public Vector3 GetPositionAt(float t)
    {
        if (anchors == null || anchors.Count < 2)
            return transform.position;

        GetSegmentData(t, out Anchor a, out Anchor b, out float localT);

        Vector3 p0 = transform.TransformPoint(a.position);
        Vector3 p1 = transform.TransformPoint(a.position + a.handleOut);
        Vector3 p2 = transform.TransformPoint(b.position + b.handleIn);
        Vector3 p3 = transform.TransformPoint(b.position);

        return CubicBezier(p0, p1, p2, p3, localT);
    }

    public Vector3 GetForwardAt(float t)
    {
        if (anchors == null || anchors.Count < 2)
            return transform.forward;

        GetSegmentData(t, out Anchor a, out Anchor b, out float localT);

        Vector3 p0 = transform.TransformPoint(a.position);
        Vector3 p1 = transform.TransformPoint(a.position + a.handleOut);
        Vector3 p2 = transform.TransformPoint(b.position + b.handleIn);
        Vector3 p3 = transform.TransformPoint(b.position);

        Vector3 tangent = CubicBezierTangent(p0, p1, p2, p3, localT).normalized;
        if (tangent.sqrMagnitude < 0.0001f)
            tangent = transform.forward;

        return tangent;
    }

    public Vector3 GetUpAt(float t)
    {
        Vector3 forward = GetForwardAt(t);
        Vector3 normal = transform.TransformDirection(splineNormal).normalized;

        if (Vector3.Cross(normal, forward).sqrMagnitude < 0.0001f)
            normal = Vector3.up;

        Vector3 right = Vector3.Cross(normal, forward).normalized;
        Vector3 up = Vector3.Cross(forward, right).normalized;
        return up;
    }

    public Vector3 GetRightAt(float t)
    {
        Vector3 up = GetUpAt(t);
        Vector3 forward = GetForwardAt(t);
        return Vector3.Cross(up, forward).normalized;
    }

    public Vector3 GetPositionAtDistance(float distance)
    {
        if (samples == null || samples.Count == 0)
            return transform.position;

        if (closedLoop && splineLength > 0.0001f)
            distance = Mathf.Repeat(distance, splineLength);
        else
            distance = Mathf.Clamp(distance, 0f, splineLength);

        return InterpolateSamplePosition(distance);
    }

    public Vector3 GetForwardAtDistance(float distance)
    {
        if (samples == null || samples.Count == 0)
            return transform.forward;

        if (closedLoop && splineLength > 0.0001f)
            distance = Mathf.Repeat(distance, splineLength);
        else
            distance = Mathf.Clamp(distance, 0f, splineLength);

        return InterpolateSampleForward(distance);
    }

    public int GetClosestSampleIndex(Vector3 worldPosition)
    {
        if (samples == null || samples.Count == 0)
            return -1;

        int bestIndex = 0;
        float bestDist = float.MaxValue;

        for (int i = 0; i < samples.Count; i++)
        {
            float d = (samples[i].position - worldPosition).sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    public SplineSample GetSample(int index)
    {
        if (samples == null || samples.Count == 0)
            return default;

        if (closedLoop)
            index = Mod(index, samples.Count);
        else
            index = Mathf.Clamp(index, 0, samples.Count - 1);

        return samples[index];
    }

    public void SetAnchorPosition(int index, Vector3 localPosition)
    {
        Anchor anchor = anchors[index];
        anchor.position = localPosition;
        SetDirty();
    }

    public void SetHandleIn(int index, Vector3 localHandle)
    {
        Anchor anchor = anchors[index];
        anchor.handleIn = localHandle;
        ApplyHandleMode(anchor, true);
        SetDirty();
    }

    public void SetHandleOut(int index, Vector3 localHandle)
    {
        Anchor anchor = anchors[index];
        anchor.handleOut = localHandle;
        ApplyHandleMode(anchor, false);
        SetDirty();
    }

    public void SetHandleMode(int index, HandleMode mode)
    {
        Anchor anchor = anchors[index];
        anchor.handleMode = mode;
        ApplyHandleMode(anchor, false);
        SetDirty();
    }

    private void ApplyHandleMode(Anchor anchor, bool changedIn)
    {
        switch (anchor.handleMode)
        {
            case HandleMode.Free:
                break;

            case HandleMode.Mirrored:
                if (changedIn)
                    anchor.handleOut = -anchor.handleIn;
                else
                    anchor.handleIn = -anchor.handleOut;
                break;

            case HandleMode.Aligned:
                if (changedIn)
                {
                    float len = anchor.handleOut.magnitude;
                    Vector3 dir = (-anchor.handleIn).normalized;
                    if (dir.sqrMagnitude > 0.0001f)
                        anchor.handleOut = dir * len;
                }
                else
                {
                    float len = anchor.handleIn.magnitude;
                    Vector3 dir = (-anchor.handleOut).normalized;
                    if (dir.sqrMagnitude > 0.0001f)
                        anchor.handleIn = dir * len;
                }
                break;
        }
    }

    private void RebuildSamples()
    {
        samples.Clear();

        if (anchors == null || anchors.Count < 2)
        {
            splineLength = 0f;
            return;
        }

        splineLength = EstimateLength();
        int sampleCount = Mathf.Max(SegmentCount * minSamplesPerSegment, Mathf.CeilToInt(splineLength * pointsPerUnit));
        sampleCount = Mathf.Max(sampleCount, 8);

        float cumulativeDistance = 0f;
        Vector3 prevPos = GetPositionAt(0f);

        for (int i = 0; i <= sampleCount; i++)
        {
            float t = i / (float)sampleCount;
            if (closedLoop && i == sampleCount)
                t = 0f;

            Vector3 pos = GetPositionAt(t);
            Vector3 forward = GetForwardAt(t);
            Vector3 up = GetUpAt(t);
            Vector3 right = Vector3.Cross(up, forward).normalized;

            if (i > 0)
                cumulativeDistance += Vector3.Distance(prevPos, pos);

            samples.Add(new SplineSample
            {
                t = t,
                distance = cumulativeDistance,
                position = pos,
                forward = forward,
                up = up,
                right = right
            });

            prevPos = pos;
        }

        splineLength = cumulativeDistance;
    }

    private float EstimateLength()
    {
        int steps = Mathf.Max(SegmentCount * 30, 30);
        float len = 0f;
        Vector3 prev = GetPositionAt(0f);

        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector3 p = GetPositionAt(t);
            len += Vector3.Distance(prev, p);
            prev = p;
        }

        return len;
    }

    private Vector3 InterpolateSamplePosition(float distance)
    {
        if (samples.Count == 1)
            return samples[0].position;

        for (int i = 1; i < samples.Count; i++)
        {
            if (distance <= samples[i].distance)
            {
                SplineSample a = samples[i - 1];
                SplineSample b = samples[i];
                float denom = Mathf.Max(0.0001f, b.distance - a.distance);
                float t = Mathf.InverseLerp(a.distance, b.distance, distance);
                return Vector3.Lerp(a.position, b.position, t);
            }
        }

        return samples[samples.Count - 1].position;
    }

    private Vector3 InterpolateSampleForward(float distance)
    {
        if (samples.Count == 1)
            return samples[0].forward;

        for (int i = 1; i < samples.Count; i++)
        {
            if (distance <= samples[i].distance)
            {
                SplineSample a = samples[i - 1];
                SplineSample b = samples[i];
                float t = Mathf.InverseLerp(a.distance, b.distance, distance);
                return Vector3.Slerp(a.forward, b.forward, t).normalized;
            }
        }

        return samples[samples.Count - 1].forward;
    }

    private void GetSegmentData(float t, out Anchor a, out Anchor b, out float localT)
    {
        int count = anchors.Count;

        if (closedLoop)
        {
            t = Mathf.Repeat(t, 1f);
            float scaled = t * count;
            int segment = Mathf.FloorToInt(scaled);
            localT = scaled - segment;

            a = anchors[Mod(segment, count)];
            b = anchors[Mod(segment + 1, count)];
        }
        else
        {
            t = Mathf.Clamp01(t);

            if (Mathf.Approximately(t, 1f))
            {
                a = anchors[count - 2];
                b = anchors[count - 1];
                localT = 1f;
                return;
            }

            float scaled = t * (count - 1);
            int segment = Mathf.FloorToInt(scaled);
            localT = scaled - segment;

            a = anchors[segment];
            b = anchors[Mathf.Min(segment + 1, count - 1)];
        }
    }

    private static int Mod(int x, int m)
    {
        return (x % m + m) % m;
    }

    private static Vector3 CubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float omt = 1f - t;
        return
            omt * omt * omt * p0 +
            3f * omt * omt * t * p1 +
            3f * omt * t * t * p2 +
            t * t * t * p3;
    }

    private static Vector3 CubicBezierTangent(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float omt = 1f - t;
        return
            3f * omt * omt * (p1 - p0) +
            6f * omt * t * (p2 - p1) +
            3f * t * t * (p3 - p2);
    }

    private void OnDrawGizmos()
    {
        if (anchors == null || anchors.Count < 2)
            return;

        Gizmos.color = Color.cyan;
        Vector3 prev = GetPositionAt(0f);
        int steps = Mathf.Max(SegmentCount * 24, 24);

        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector3 curr = GetPositionAt(t);
            Gizmos.DrawLine(prev, curr);
            prev = curr;
        }

        if (showSampleDots && samples != null)
        {
            Gizmos.color = Color.yellow;
            foreach (SplineSample sample in samples)
                Gizmos.DrawSphere(sample.position, sampleDotSize);
        }

        if (showDirections && samples != null)
        {
            foreach (SplineSample sample in samples)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(sample.position, sample.position + sample.forward);

                if (showNormals)
                {
                    Gizmos.color = Color.blue;
                    Gizmos.DrawLine(sample.position, sample.position + sample.up);
                }
            }
        }
    }
}