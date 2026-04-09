using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class PlayerDrivingRecorder : MonoBehaviour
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

    [Header("References")]
    public ArcadeCarControllerBase playerCar;
    public SplineRoadMeshGenerator track;

    [Header("Recording Control")]
    public bool recordOnStart = false;
    public bool isRecording = false;
    public float sampleInterval = 0.05f;
    public string fileName = "player_reference_drive.json";

    [Header("Auto Save")]
    public bool autoSaveWhenPlayModeStops = true;
    public bool saveOnlyIfFramesExist = true;

    [Header("Debug")]
    [SerializeField] private int recordedFrameCount;
    [SerializeField] private float recordingTime;
    [SerializeField] private bool hasSavedThisSession;

    private Recording recording = new Recording();
    private float timer;
    private float sampleTimer;

    private void Start()
    {
        if (recordOnStart)
            StartRecording();
    }

    private void Update()
    {
        if (!isRecording || playerCar == null || track == null || track.Samples == null || track.Samples.Count == 0)
            return;

        timer += Time.deltaTime;
        sampleTimer += Time.deltaTime;
        recordingTime = timer;

        if (sampleTimer < sampleInterval)
            return;

        sampleTimer = 0f;

        int nearest = track.GetClosestSampleIndex(transform.position);
        var s0 = track.GetSample(nearest);
        var s1 = track.GetSample(nearest + 3);

        Vector3 up = Vector3.up;
        Vector3 trackRight = Vector3.Cross(up, s0.forward).normalized;
        float offset = Vector3.Dot(transform.position - s0.position, trackRight);
        float cornerAngle = Vector3.Angle(s0.forward, s1.forward);

        ArcadeCarInput input = playerCar.CurrentInput;

        recording.frames.Add(new Frame
        {
            sampleIndex = nearest,
            time = timer,
            speed = playerCar.CurrentSpeed,
            steer = input.steer,
            throttle = input.throttle,
            drift = input.drift,
            boost = input.boost,
            trackOffset = offset,
            cornerAngle = cornerAngle
        });

        recordedFrameCount = recording.frames.Count;
    }

    [ContextMenu("Start Recording")]
    public void StartRecording()
    {
        recording = new Recording();
        timer = 0f;
        sampleTimer = 0f;
        recordingTime = 0f;
        recordedFrameCount = 0;
        hasSavedThisSession = false;
        isRecording = true;

        Debug.Log("PlayerDrivingRecorder: Recording started.");
    }

    [ContextMenu("Stop Recording")]
    public void StopRecording()
    {
        if (!isRecording)
            return;

        isRecording = false;
        SaveRecording();
        Debug.Log("PlayerDrivingRecorder: Recording stopped.");
    }

    [ContextMenu("Save Recording")]
    public void SaveRecording()
    {
        if (saveOnlyIfFramesExist && (recording == null || recording.frames == null || recording.frames.Count == 0))
        {
            Debug.Log("PlayerDrivingRecorder: No frames recorded, skipping save.");
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, fileName);
        string json = JsonUtility.ToJson(recording, true);
        File.WriteAllText(path, json);

        hasSavedThisSession = true;
        Debug.Log($"PlayerDrivingRecorder: Saved recording to {path}");
    }

    private void OnDisable()
    {
        AutoSaveIfNeeded("OnDisable");
    }

    private void OnApplicationQuit()
    {
        AutoSaveIfNeeded("OnApplicationQuit");
    }

    private void AutoSaveIfNeeded(string source)
    {
        if (!autoSaveWhenPlayModeStops)
            return;

        if (!isRecording)
            return;

        if (hasSavedThisSession)
            return;

        isRecording = false;
        SaveRecording();
        Debug.Log($"PlayerDrivingRecorder: Auto-saved recording from {source}.");
    }
}