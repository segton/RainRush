#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BezierSpline))]
public class BezierSplineEditor : Editor
{
    private BezierSpline spline;

    private void OnEnable()
    {
        spline = (BezierSpline)target;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(8);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add Anchor"))
        {
            Undo.RecordObject(spline, "Add Anchor");
            spline.AddAnchor();
            EditorUtility.SetDirty(spline);
        }

        if (GUILayout.Button("Remove Last"))
        {
            Undo.RecordObject(spline, "Remove Last Anchor");
            spline.RemoveLastAnchor();
            EditorUtility.SetDirty(spline);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Flatten Y"))
        {
            Undo.RecordObject(spline, "Flatten Y");
            spline.FlattenY();
            EditorUtility.SetDirty(spline);
        }

        if (GUILayout.Button("Flatten Z"))
        {
            Undo.RecordObject(spline, "Flatten Z");
            spline.FlattenZ();
            EditorUtility.SetDirty(spline);
        }
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("Rebuild Samples"))
        {
            Undo.RecordObject(spline, "Rebuild Spline Samples");
            spline.SetDirty();
            EditorUtility.SetDirty(spline);
        }
    }

    private void OnSceneGUI()
    {
        if (spline == null || spline.Anchors == null)
            return;

        Transform splineTransform = spline.transform;

        for (int i = 0; i < spline.Anchors.Count; i++)
        {
            BezierSpline.Anchor anchor = (BezierSpline.Anchor)spline.Anchors[i];
            DrawAnchorHandles(splineTransform, anchor, i);
        }
    }

    private void DrawAnchorHandles(Transform splineTransform, BezierSpline.Anchor anchor, int index)
    {
        Vector3 worldAnchor = splineTransform.TransformPoint(anchor.position);
        Vector3 worldIn = splineTransform.TransformPoint(anchor.position + anchor.handleIn);
        Vector3 worldOut = splineTransform.TransformPoint(anchor.position + anchor.handleOut);

        Handles.color = Color.white;
        EditorGUI.BeginChangeCheck();
        Vector3 newAnchor = Handles.PositionHandle(worldAnchor, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(spline, "Move Anchor");
            spline.SetAnchorPosition(index, splineTransform.InverseTransformPoint(newAnchor));
            EditorUtility.SetDirty(spline);
            return;
        }

        Handles.color = Color.gray;
        Handles.DrawLine(worldAnchor, worldIn);
        Handles.DrawLine(worldAnchor, worldOut);

        float size = HandleUtility.GetHandleSize(worldAnchor) * 0.1f;

        Handles.color = new Color(1f, 0.55f, 0.2f);
        EditorGUI.BeginChangeCheck();
        Vector3 newIn = Handles.PositionHandle(worldIn, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(spline, "Move Handle In");
            Vector3 local = splineTransform.InverseTransformPoint(newIn) - anchor.position;
            spline.SetHandleIn(index, local);
            EditorUtility.SetDirty(spline);
        }

        Handles.color = new Color(0.2f, 1f, 0.8f);
        EditorGUI.BeginChangeCheck();
        Vector3 newOut = Handles.PositionHandle(worldOut, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(spline, "Move Handle Out");
            Vector3 local = splineTransform.InverseTransformPoint(newOut) - anchor.position;
            spline.SetHandleOut(index, local);
            EditorUtility.SetDirty(spline);
        }

        Handles.color = Color.yellow;
        Handles.SphereHandleCap(0, worldAnchor, Quaternion.identity, size * 1.6f, EventType.Repaint);

        Handles.color = new Color(1f, 0.55f, 0.2f);
        Handles.SphereHandleCap(0, worldIn, Quaternion.identity, size, EventType.Repaint);

        Handles.color = new Color(0.2f, 1f, 0.8f);
        Handles.SphereHandleCap(0, worldOut, Quaternion.identity, size, EventType.Repaint);

        Handles.color = Color.white;
        Handles.Label(worldAnchor + Vector3.up * size * 2f, $"A{index}");
    }
}
#endif