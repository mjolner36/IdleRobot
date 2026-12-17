using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AnimationMontages.Editor
{
    public sealed partial class MontageEditorWindow
    {
        private bool editBones;

        private void DrawMask(SerializedProperty field)
        {
            EditorGUILayout.PropertyField(field, new GUIContent("Bone mask"));
            var mask = field.objectReferenceValue as AvatarMask;
            if (!mask)
            {
                var animator = montage.PreviewPrefab ? montage.PreviewPrefab.GetComponentInChildren<Animator>(true) : null;
                using var disabled = new EditorGUI.DisabledScope(!animator);
                GUILayout.Space(8);
                if (UI.TextButton(EditorGUILayout.GetControlRect(false, 27), "Create mask from preview…",
                    "Use the preview Animator's hierarchy."))
                {
                    string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(montage));
                    string path = EditorUtility.SaveFilePanelInProject("New bone mask", montage.name + "_Mask",
                        "mask", "Save a new Avatar Mask", folder);
                    if (string.IsNullOrEmpty(path))
                        return;
                    if (AssetDatabase.LoadMainAssetAtPath(path))
                    {
                        EditorUtility.DisplayDialog("New bone mask", "Choose a new file name to keep the existing mask.", "OK");
                        return;
                    }

                    var created = CreateMask(animator);
                    AssetDatabase.CreateAsset(created, path);
                    field.objectReferenceValue = created;
                    editBones = true;
                }
                return;
            }

            if (mask.transformCount == 0 || !AssetDatabase.GetAssetPath(mask).EndsWith(".mask", StringComparison.OrdinalIgnoreCase))
            {
                if (GUILayout.Button("Show mask in Inspector"))
                    Selection.activeObject = mask;
                return;
            }

            editBones = EditorGUILayout.Foldout(editBones, "Edit shared mask", true);
            if (!editBones)
                return;

            using var readOnly = new EditorGUI.DisabledScope(!AssetDatabase.IsOpenForEdit(mask));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("All"))
                    SetBranch(mask, "", true);
                if (GUILayout.Button("None"))
                    SetBranch(mask, "", false);
                if (GUILayout.Button("Save mask"))
                    AssetDatabase.SaveAssetIfDirty(mask);
            }

            for (int i = 0; i < mask.transformCount; i++)
            {
                string path = mask.GetTransformPath(i);
                string label = path.Length == 0 ? "Root" : Path.GetFileName(path);
                var row = EditorGUILayout.GetControlRect();
                foreach (char c in path)
                    if (c == '/')
                        row.xMin += 10f;
                bool enabled = mask.GetTransformActive(i);
                if (EditorGUI.ToggleLeft(row, new GUIContent(label, path + "\nToggle this bone and its children."), enabled) != enabled)
                    SetBranch(mask, path, !enabled);
            }
        }

        internal static AvatarMask CreateMask(Animator animator)
        {
            var bones = animator.GetComponentsInChildren<Transform>(true);
            var mask = new AvatarMask { transformCount = bones.Length };
            for (int i = 0; i < bones.Length; i++)
            {
                // AddTransformPath includes the Animator's name when the prefab has a parent.
                mask.SetTransformPath(i, AnimationUtility.CalculateTransformPath(bones[i], animator.transform));
                mask.SetTransformActive(i, true);
            }
            return mask;
        }

        private void SetBranch(AvatarMask mask, string branch, bool enabled)
        {
            Undo.RecordObject(mask, "Change montage mask");
            string prefix = branch + "/";
            for (int i = 0; i < mask.transformCount; i++)
            {
                string path = mask.GetTransformPath(i);
                if (branch.Length == 0 || path == branch || path.StartsWith(prefix, StringComparison.Ordinal))
                    mask.SetTransformActive(i, enabled);
            }
            EditorUtility.SetDirty(mask);
            preview.Dispose();
            Repaint();
        }
    }
}
