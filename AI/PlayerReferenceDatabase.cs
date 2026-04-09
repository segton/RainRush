using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class PlayerReferenceDatabase : MonoBehaviour
{
    [Serializable]
    public class Frame
    {
        public int sampleIndex;
        public float time;
        public float speed;
        public float steer;
        public float throttle;
        public bool drift;
        public bool boost;
        public float trackOffset;
        public float cornerAngle;
    }

    [Serializable]
    public class Recording
    {
        public List<Frame> frames = new List<Frame>();
    }

    [Header("Reference File")]
    public string fileName = "player_reference_drive.json";
    public bool loadOnStart = true;

    [Header("Debug")]
    [SerializeField] private int loadedFrameCount;

    private Recording loadedRecording;

    private void Start()
    {
        if (loadOnStart)
            LoadFromDisk();
    }

    [ContextMenu("Load Reference From Disk")]
    public void LoadFromDisk()
    {
        string path = Path.Combine(Application.persistentDataPath, fileName);

        if (!File.Exists(path))
        {
            Debug.LogWarning($"PlayerReferenceDatabase: No file found at {path}");
            loadedRecording = null;
            loadedFrameCount = 0;
            return;
        }

        string json = File.ReadAllText(path);
        loadedRecording = JsonUtility.FromJson<Recording>(json);

        loadedFrameCount = loadedRecording != null && loadedRecording.frames != null
            ? loadedRecording.frames.Count
            : 0;

        Debug.Log($"PlayerReferenceDatabase: Loaded {loadedFrameCount} frames from {path}");
    }

    public bool HasReferenceData()
    {
        return loadedRecording != null &&
               loadedRecording.frames != null &&
               loadedRecording.frames.Count > 0;
    }

    private int GetCircularSampleDistance(int a, int b, int sampleCount)
    {
        int direct = Mathf.Abs(a - b);
        if (sampleCount <= 1)
            return direct;

        int wrapped = sampleCount - direct;
        return Mathf.Min(direct, wrapped);
    }

    public SplineRoadMeshGenerator track;

    public bool TryGetNearestFrame(int sampleIndex, out Frame bestFrame, int maxSampleDistance = 6)
    {
        bestFrame = null;

        if (!HasReferenceData())
            return false;

        int sampleCount = (track != null && track.Samples != null) ? track.Samples.Count : 0;
        int bestDistance = int.MaxValue;

        for (int i = 0; i < loadedRecording.frames.Count; i++)
        {
            Frame f = loadedRecording.frames[i];

            int d = sampleCount > 1
                ? GetCircularSampleDistance(f.sampleIndex, sampleIndex, sampleCount)
                : Mathf.Abs(f.sampleIndex - sampleIndex);

            if (d < bestDistance)
            {
                bestDistance = d;
                bestFrame = f;
            }
        }

        return bestFrame != null && bestDistance <= maxSampleDistance;
    }
}