using UnityEngine;

[System.Serializable]
public struct ArcadeCarInput
{
    public float throttle;
    public float brake;
    public float steer;
    public bool drift;
    public bool boost;
    public bool trick;
}
[System.Serializable]
public struct SplineSample
{
    public float t;
    public float distance;
    public Vector3 position;
    public Vector3 forward;
    public Vector3 right;
    public Vector3 up;
}