using System.IO;
using UnityEngine;

public class AIDriftTuningLoader : MonoBehaviour
{
    public AIArcadeCarController ai;
    public string fileName = "best_ai_drift_tuning.json";
    public bool loadOnStart = true;
    
    private void Start()
    {
        if (loadOnStart)
            LoadFromDisk();
    }



    [ContextMenu("Load Tuning From Disk")]
    public void LoadFromDisk()
    {
        if (ai == null)
            ai = GetComponent<AIArcadeCarController>();

        if (ai == null)
        {
            Debug.LogError("AIDriftTuningLoader: No AIArcadeCarController assigned.");
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, fileName);

        if (!File.Exists(path))
        {
            Debug.LogWarning($"AIDriftTuningLoader: No tuning file found at {path}");
            return;
        }

        string json = File.ReadAllText(path);
        AIDriftTuning tuning = JsonUtility.FromJson<AIDriftTuning>(json);

        if (tuning == null)
        {
            Debug.LogWarning("AIDriftTuningLoader: Failed to parse tuning JSON.");
            return;
        }

        tuning.ClampAndFix();
        ai.ApplyTuning(tuning);

        Debug.Log($"AIDriftTuningLoader: Loaded tuning from {path}");
    }
}