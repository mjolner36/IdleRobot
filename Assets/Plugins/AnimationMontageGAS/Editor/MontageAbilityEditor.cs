using System;
using UnityEditor;
using UnityEngine;

namespace AnimationMontages.GAS.Editor
{
    [CustomEditor(typeof(MontageAbility), true)]
    public sealed class MontageAbilityEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", "startSection");

            var montage = serializedObject.FindProperty("montage").objectReferenceValue as AnimationMontage;
            var start = serializedObject.FindProperty("startSection");
            if (montage)
            {
                var options = new string[montage.Sections.Count + 1];
                options[0] = "Beginning";
                for (int i = 0; i < montage.Sections.Count; i++)
                    options[i + 1] = montage.Sections[i].Name;

                int current = string.IsNullOrEmpty(start.stringValue) ? 0 : Array.IndexOf(options, start.stringValue, 1);
                int selected = EditorGUILayout.Popup("Start Section", current, options);
                if (selected >= 0 && current != selected)
                    start.stringValue = selected == 0 ? "" : options[selected];
                if (montage.ValidationError is string error)
                    EditorGUILayout.HelpBox(error, MessageType.Warning);
                else if (selected < 0)
                    EditorGUILayout.HelpBox($"Missing start section '{start.stringValue}'.", MessageType.Warning);

                if (GUILayout.Button("Open Montage Editor"))
                    AssetDatabase.OpenAsset(montage);
            }
            else
                EditorGUILayout.HelpBox("Assign a montage to enable this ability.", MessageType.Info);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
