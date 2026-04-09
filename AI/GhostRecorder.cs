using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GhostRecorder : MonoBehaviour
{
    [Serializable]
    public class GhostFrame
    {
        public float time;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 velocity;

        public int sampleIndex;
        public float speed;
        public float steer;
        public float throttle;
        public bool drift;
        public bool boost;
        public float trackOffset;
        public float cornerAngle;
    }

    [Serializable]
    public class GhostRecording
    {
        public List<GhostFrame> frames = new List<GhostFrame>();
    }

    [Header("References")]
    public ArcadeCarControllerBase playerCar;
    public Rigidbody targetRigidbody;
    public SplineRoadMeshGenerator track;

    [Header("Recording")]
    public bool recordOnStart = false;
    public bool isRecording = false;
    public float sampleInterval = 0.02f;
    public string fileName = "ghost_recording.json";

    [Header("Auto Save")]
    public bool autoSaveWhenPlayModeStops = true;
    public bool saveOnlyIfFramesExist = true;

    [Header("Debug")]
    [SerializeField] private int recordedFrameCount;
    [SerializeField] private float recordingTime;
    [SerializeField] private bool hasSavedThisSession;

    private GhostRecording recording = new GhostRecording();
    private float timer;
    private float sampleTimer;

    private void Awake()
    {
        if (targetRigidbody == null)
            targetRigidbody = GetComponent<Rigidbody>();

        if (playerCar == null)
            playerCar = GetComponent<ArcadeCarControllerBase>();
    }

    private void Start()
    {
        if (recordOnStart)
            StartRecording();
    }

    private void Update()
    {
        if (!isRecording)
            return;

        timer += Time.deltaTime;
        sampleTimer += Time.deltaTime;
        recordingTime = timer;

        if (sampleTimer < sampleInterval)
            return;

        sampleTimer = 0f;

        int nearest = 0;
        float offset = 0f;
        float cornerAngle = 0f;

        if (track != null && track.Samples != null && track.Samples.Count > 0)
        {
            nearest = track.GetClosestSampleIndex(transform.position);
            var s0 = track.GetSample(nearest);
            var s1 = track.GetSample(nearest + 3);

            Vector3 up = Vector3.up;
            Vector3 trackRight = Vector3.Cross(up, s0.forward).normalized;
            offset = Vector3.Dot(transform.position - s0.position, trackRight);
            cornerAngle = Vector3.Angle(s0.forward, s1.forward);
        }

        ArcadeCarInput input = playerCar != null ? playerCar.CurrentInput : default;

        recording.frames.Add(new GhostFrame
        {
            time = timer,
            position = transform.position,
            rotation = transform.rotation,
            velocity = targetRigidbody != null ? targetRigidbody.linearVelocity : Vector3.zero,

            sampleIndex = nearest,
            speed = playerCar != null ? playerCar.CurrentSpeed : 0f,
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
        recording = new GhostRecording();
        timer = 0f;
        sampleTimer = 0f;
        recordingTime = 0f;
        recordedFrameCount = 0;
        hasSavedThisSession = false;
        isRecording = true;

        Debug.Log("GhostRecorder: Recording started.");
    }

    [ContextMenu("Save Recording")]
    public void SaveRecording()
    {
        if (saveOnlyIfFramesExist && (recording == null || recording.frames == null || recording.frames.Count == 0))
        {
            Debug.Log("GhostRecorder: No frames recorded, skipping save.");
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, fileName);
        string json = JsonUtility.ToJson(recording, true);
        File.WriteAllText(path, json);

        hasSavedThisSession = true;
        Debug.Log($"GhostRecorder: Saved recording to {path}");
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
        Debug.Log($"GhostRecorder: Auto-saved recording from {source}.");
    }
}