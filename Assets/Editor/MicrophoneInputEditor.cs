using UnityEditor;
using UnityEngine;

/// <summary>
/// Multi-object inspector for MicrophoneInput.
/// Fields are drawn directly so Unity does not open AudioFilterGUI.
/// DrawDefaultInspector calls that GUI for any behaviour with OnAudioFilterRead,
/// and AudioFilterGUI.DrawAudioFilterGUI throws NullReferenceException in the editor.
/// Device picking still comes from the [MicrophoneDevice] PropertyDrawer.
/// </summary>
[CustomEditor(typeof(MicrophoneInput))]
[CanEditMultipleObjects]
public class MicrophoneInputEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));

        DrawPropertiesExcluding(serializedObject, "m_Script");

        serializedObject.ApplyModifiedProperties();
    }
}
