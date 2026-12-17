using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace AnimationMontages.Editor
{
    [CustomEditor(typeof(AnimationMontage))]
    public sealed class AnimationMontageEditor : UnityEditor.Editor
    {
        [OnOpenAsset(0)]
        private static bool OnOpenAsset(EntityId id, int line)
        {
            if (EditorUtility.EntityIdToObject(id) is not AnimationMontage montage)
                return false;

            MontageEditorWindow.Open(montage);
            return true;
        }

        public override void OnInspectorGUI()
        {
            var montage = (AnimationMontage)target;
            EditorGUILayout.Space();
            if (GUILayout.Button("Open Montage Editor", GUILayout.Height(28)))
                MontageEditorWindow.Open(montage);

            EditorGUILayout.LabelField("Timeline", $"{montage.Duration:0.###} s    /    {montage.Tracks.Count} slots");
            if (montage.ValidationError is string error)
                EditorGUILayout.HelpBox(error, MessageType.Warning);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
