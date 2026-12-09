using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ContactVoice))]
public class ContactVoiceEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("Launch"))
                ((ContactVoice)target).Launch();
        }
    }
}
