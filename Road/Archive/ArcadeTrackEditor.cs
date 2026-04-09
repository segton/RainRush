#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ArcadeTrack))]
public class ArcadeTrackEditor : Editor
{
    private ArcadeTrack track;

    private void OnEnable()
    {
        track = (ArcadeTrack)target;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(8);

        if (GUILayout.Button("Refresh Control Points"))
        {
            Undo.RecordObject(track, "Refresh Control Points");
            track.RefreshControlPoints();
            track.Generate();
            EditorUtility.SetDirty(track);
        }

        if (GUILayout.Button("Generate Track"))
        {
            Undo.RecordObject(track, "Generate Track");
            track.Generate();
            EditorUtility.SetDirty(track);
        }
    }

    private void OnSceneGUI()
    {
        if (track == null)
            return;

        if (track.autoCollectChildren)
            track.RefreshControlPoints();

        if (track.controlPoints == null)
            return;

        for (int i = 0; i < track.controlPoints.Count; i++)
        {
            Transform point = track.controlPoints[i];
            if (point == null)
                continue;

            EditorGUI.BeginChangeCheck();
            Vector3 newPosition = Handles.PositionHandle(point.position, point.rotation);

            float size = HandleUtility.GetHandleSize(point.position) * 0.12f;
            Handles.color = Color.yellow;
            Handles.SphereHandleCap(0, point.position, Quaternion.identity, size, EventType.Repaint);

            Handles.color = Color.white;
            Handles.Label(point.position + Vector3.up * size * 2f, $"P{i}");

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(point, "Move Track Control Point");
                point.position = newPosition;
                EditorUtility.SetDirty(point);

                track.Generate();
                EditorUtility.SetDirty(track);
            }
        }
    }
}
#endif