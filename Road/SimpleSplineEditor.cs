#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SimpleSpline))]
public class SimpleSplineEditor : Editor
{
    private SimpleSpline spline;

    private void OnEnable()
    {
        spline = (SimpleSpline)target;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(8);

        if (GUILayout.Button("Refresh Control Points"))
        {
            Undo.RecordObject(spline, "Refresh Control Points");
            spline.RefreshControlPoints();
            EditorUtility.SetDirty(spline);
        }
    }

    private void OnSceneGUI()
    {
        if (spline == null)
            return;

        if (spline.autoCollectChildren)
            spline.RefreshControlPoints();

        if (spline.controlPoints == null)
            return;

        for (int i = 0; i < spline.controlPoints.Count; i++)
        {
            Transform point = spline.controlPoints[i];
            if (point == null)
                continue;

            EditorGUI.BeginChangeCheck();

            Vector3 newPosition = Handles.PositionHandle(point.position, point.rotation);
            Quaternion newRotation = Handles.RotationHandle(point.rotation, point.position);

            float size = HandleUtility.GetHandleSize(point.position) * 0.12f;

            Handles.color = Color.yellow;
            Handles.SphereHandleCap(0, point.position, Quaternion.identity, size, EventType.Repaint);

            Handles.color = Color.white;
            Handles.Label(point.position + Vector3.up * size * 2f, $"P{i}");

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(point, "Edit Spline Control Point");
                point.position = newPosition;
                point.rotation = newRotation;

                EditorUtility.SetDirty(point);
                EditorUtility.SetDirty(spline);

                SplineRoadMeshGenerator road = spline.GetComponent<SplineRoadMeshGenerator>();
                if (road != null)
                {
                    road.Generate();
                    EditorUtility.SetDirty(road);
                }
            }
        }
    }
}
#endif