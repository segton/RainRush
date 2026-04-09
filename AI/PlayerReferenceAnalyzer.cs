using System;
using System.IO;
using UnityEngine;

public class PlayerReferenceAnalyzer : MonoBehaviour
{
    [Serializable]
    public class Frame
    {
        public float time;
        public Vector3 position;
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
        public Frame[] frames;
    }

    public string fileName = "player_reference_drive.json";

    [ContextMenu("Analyze Reference Drive")]
    public void AnalyzeReferenceDrive()
    {
        string path = Path.Combine(Application.persistentDataPath, fileName);
        if (!File.Exists(path))
        {
            Debug.LogWarning($"Reference file not found: {path}");
            return;
        }

        string json = File.ReadAllText(path);
        Recording data = JsonUtility.FromJson<Recording>(json);
        if (data == null || data.frames == null || data.frames.Length == 0)
        {
            Debug.LogWarning("No frames found in reference file.");
            return;
        }

        float mediumCornerSteer = 0f;
        int mediumCornerCount = 0;

        float tightCornerSteer = 0f;
        int tightCornerCount = 0;

        float driftCornerSteer = 0f;
        int driftCornerCount = 0;

        float avgOutsideOffset = 0f;
        int offsetCount = 0;

        for (int i = 0; i < data.frames.Length; i++)
        {
            var f = data.frames[i];

            if (f.cornerAngle >= 15f && f.cornerAngle < 30f)
            {
                mediumCornerSteer += Mathf.Abs(f.steer);
                mediumCornerCount++;
            }

            if (f.cornerAngle >= 30f)
            {
                tightCornerSteer += Mathf.Abs(f.steer);
                tightCornerCount++;
            }

            if (f.drift && f.cornerAngle >= 15f)
            {
                driftCornerSteer += Mathf.Abs(f.steer);
                driftCornerCount++;
            }

            if (f.cornerAngle >= 10f)
            {
                avgOutsideOffset += Mathf.Abs(f.trackOffset);
                offsetCount++;
            }
        }

        Debug.Log(
            $"Reference analysis: " +
            $"MediumCornerSteer={(mediumCornerCount > 0 ? mediumCornerSteer / mediumCornerCount : 0f):F2}, " +
            $"TightCornerSteer={(tightCornerCount > 0 ? tightCornerSteer / tightCornerCount : 0f):F2}, " +
            $"DriftCornerSteer={(driftCornerCount > 0 ? driftCornerSteer / driftCornerCount : 0f):F2}, " +
            $"AvgCornerOffset={(offsetCount > 0 ? avgOutsideOffset / offsetCount : 0f):F2}"
        );
    }
}