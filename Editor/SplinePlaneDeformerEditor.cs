using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SplinePlaneDeformer))]
public class SplinePlaneDeformerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(8);

        SplinePlaneDeformer deformer = (SplinePlaneDeformer)target;

        if (GUILayout.Button("Rebuild Along Spline"))
        {
            deformer.Rebuild();
            EditorUtility.SetDirty(deformer);
        }

        if (GUILayout.Button("Restore Source Mesh"))
        {
            deformer.RestoreSourceMesh();
            EditorUtility.SetDirty(deformer);
        }
    }
}