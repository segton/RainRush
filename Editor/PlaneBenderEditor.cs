using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlaneBender))]
public class PlaneBenderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(8);

        PlaneBender bender = (PlaneBender)target;

        if (GUILayout.Button("Rebuild Bend"))
        {
            bender.Rebuild();
            EditorUtility.SetDirty(bender);
        }

        if (GUILayout.Button("Restore Source Mesh"))
        {
            bender.RestoreSourceMesh();
            EditorUtility.SetDirty(bender);
        }
    }
}