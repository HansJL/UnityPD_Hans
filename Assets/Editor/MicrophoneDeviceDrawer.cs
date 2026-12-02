using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(MicrophoneDeviceAttribute))]
public class MicrophoneDeviceDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.String)
        {
            EditorGUI.LabelField(position, label.text, "Use [MicrophoneDevice] on a string.");
            return;
        }

        string[] devices = Microphone.devices;
        const float refreshWidth = 70f;
        const float spacing = 2f;

        Rect fieldRect = position;
        fieldRect.width = Mathf.Max(0f, position.width - refreshWidth - spacing);

        Rect refreshRect = position;
        refreshRect.x = fieldRect.xMax + spacing;
        refreshRect.width = refreshWidth;

        if (devices.Length == 0)
        {
            property.stringValue = EditorGUI.TextField(fieldRect, label, property.stringValue);
            if (GUI.Button(refreshRect, "Refresh"))
                EditorWindow.focusedWindow?.Repaint();

            Rect helpRect = new Rect(position.x, position.y + EditorGUIUtility.singleLineHeight + 2f, position.width, EditorGUIUtility.singleLineHeight * 2f);
            EditorGUI.HelpBox(helpRect, "No microphones found. Connect a device and click Refresh.", MessageType.Warning);
            return;
        }

        var options = new List<string>(devices.Length + 2) { "(Default: first device)" };
        options.AddRange(devices);

        string current = property.stringValue;
        int selected = 0;

        if (!string.IsNullOrEmpty(current))
        {
            int found = Array.IndexOf(devices, current);
            if (found >= 0)
            {
                selected = found + 1;
            }
            else
            {
                options.Add($"{current} (not found)");
                selected = options.Count - 1;
            }
        }

        EditorGUI.BeginProperty(position, label, property);
        int next = EditorGUI.Popup(fieldRect, label.text, selected, options.ToArray());
        if (GUI.Button(refreshRect, "Refresh"))
            EditorWindow.focusedWindow?.Repaint();

        if (next != selected)
        {
            if (next == 0)
                property.stringValue = string.Empty;
            else if (next <= devices.Length)
                property.stringValue = devices[next - 1];
        }
        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (Microphone.devices.Length == 0)
            return EditorGUIUtility.singleLineHeight * 3f + 4f;

        return EditorGUIUtility.singleLineHeight;
    }
}
