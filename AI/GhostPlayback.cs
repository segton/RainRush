using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GhostPlayback : MonoBehaviour
{
    [Serializable]
    public class GhostFrame
    {
        public float time;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 velocity;
    }

    [Serializable]
    public class GhostRecording
    {
        public List<GhostFrame> frames = new List<GhostFrame>();
    }

    [Header("Playback")]
    public string fileName = "ghost_recording.json";
    public bool loadOnStart = true;
    public bool playOnStart = true;
    public bool loopPlayback = true;
    public float playbackSpeed = 1f;
    public bool useInterpolation = true;

    [Header("Ghost Visual")]
    public bool disableCollisions = true;
    public bool hideIfNoRecording = true;

    [Header("Debug")]
    [SerializeField] private bool isPlaying;
    [SerializeField] private bool hasLoadedRecording;
    [SerializeField] private int frameCount;
    [SerializeField] private float recordingLength;
    [SerializeField] private float playbackTime;

    private GhostRecording loadedRecording;
    private Collider[] cachedColliders;
    private Rigidbody rb;

    private void Awake()
    {
        cachedColliders = GetComponentsInChildren<Collider>(true);
        rb = GetComponent<Rigidbody>();

        if (disableCollisions)
        {
            for (int i = 0; i < cachedColliders.Length; i++)
                cachedColliders[i].enabled = false;

            if (rb != null)
            {
                rb.isKinematic = true;
                rb.detectCollisions = false;
            }
        }
    }

    private void Start()
    {
        if (loadOnStart)
            LoadFromDisk();

        if (playOnStart && hasLoadedRecording)
            StartPlayback();
        else if (hideIfNoRecording && !hasLoadedRecording)
            gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!isPlaying || !hasLoadedRecording || loadedRecording.frames == null || loadedRecording.frames.Count < 2)
            return;

        playbackTime += Time.deltaTime * playbackSpeed;

        if (playbackTime > recordingLength)
        {
            if (loopPlayback)
                playbackTime = 0f;
            else
            {
                playbackTime = recordingLength;
                isPlaying = false;
            }
        }

        ApplyPlayback(playbackTime);
    }

    [ContextMenu("Load Recording From Disk")]
    public void LoadFromDisk()
    {
        string path = Path.Combine(Application.persistentDataPath, fileName);

        if (!File.Exists(path))
        {
            Debug.LogWarning($"GhostPlayback: No recording found at {path}");
            loadedRecording = null;
            hasLoadedRecording = false;
            frameCount = 0;
            recordingLength = 0f;
            return;
        }

        string json = File.ReadAllText(path);
        loadedRecording = JsonUtility.FromJson<GhostRecording>(json);

        if (loadedRecording == null || loadedRecording.frames == null || loadedRecording.frames.Count == 0)
        {
            Debug.LogWarning("GhostPlayback: Loaded recording is empty.");
            hasLoadedRecording = false;
            frameCount = 0;
            recordingLength = 0f;
            return;
        }

        hasLoadedRecording = true;
        frameCount = loadedRecording.frames.Count;
        recordingLength = loadedRecording.frames[loadedRecording.frames.Count - 1].time;

        Debug.Log($"GhostPlayback: Loaded {frameCount} frames from {path}");
    }

    [ContextMenu("Start Playback")]
    public void StartPlayback()
    {
        if (!hasLoadedRecording)
        {
            Debug.LogWarning("GhostPlayback: No recording loaded.");
            return;
        }

        playbackTime = 0f;
        isPlaying = true;
        ApplyPlayback(0f);
    }

    [ContextMenu("Stop Playback")]
    public void StopPlayback()
    {
        isPlaying = false;
    }

    private void ApplyPlayback(float time)
    {
        List<GhostFrame> frames = loadedRecording.frames;

        if (time <= frames[0].time)
        {
            SetTransform(frames[0].position, frames[0].rotation);
            return;
        }

        if (time >= frames[frames.Count - 1].time)
        {
            SetTransform(frames[frames.Count - 1].position, frames[frames.Count - 1].rotation);
            return;
        }

        int index = FindFrameIndex(time, frames);

        GhostFrame a = frames[index];
        GhostFrame b = frames[index + 1];

        if (!useInterpolation)
        {
            SetTransform(a.position, a.rotation);
            return;
        }

        float span = Mathf.Max(0.0001f, b.time - a.time);
        float t = Mathf.Clamp01((time - a.time) / span);

        Vector3 pos = Vector3.Lerp(a.position, b.position, t);
        Quaternion rot = Quaternion.Slerp(a.rotation, b.rotation, t);

        SetTransform(pos, rot);
    }

    private int FindFrameIndex(float time, List<GhostFrame> frames)
    {
        int low = 0;
        int high = frames.Count - 2;

        while (low <= high)
        {
            int mid = (low + high) / 2;

            if (frames[mid].time <= time && time < frames[mid + 1].time)
                return mid;

            if (frames[mid].time < time)
                low = mid + 1;
            else
                high = mid - 1;
        }

        return Mathf.Clamp(low, 0, frames.Count - 2);
    }

    private void SetTransform(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
    }
}