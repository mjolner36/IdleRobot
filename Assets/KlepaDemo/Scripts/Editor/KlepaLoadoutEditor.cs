using System;
using Idle.Gameplay.Robots;
using UnityEditor;
using UnityEngine;
using BodyPart = Idle.Gameplay.Robots.BodyPart;

namespace Klepa.Modular.Editor
{
    [CustomEditor(typeof(KlepaLoadout))]
    public sealed class KlepaLoadoutEditor : UnityEditor.Editor
    {
        private static readonly string[] Labels =
            { "Head", "Body", "Right Arm", "Left Arm", "Right Leg", "Left Leg" };
        private string error;
        private bool catalog;
        private KlepaLoadout Kit => (KlepaLoadout)target;

        public override void OnInspectorGUI()
        {
            EditorGUILayout.LabelField("Klepa Loadout", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(EditorUtility.IsPersistent(Kit)))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Classic")) Change(() => Kit.SetPreset(0));
                    if (GUILayout.Button("Concept")) Change(() => Kit.SetPreset(4));
                    if (GUILayout.Button("Ring")) Change(() => Kit.SetPreset(63));
                }
                EditorGUILayout.Space(6);
                for (int i = 0; i < Labels.Length; ++i)
                {
                    var slot = (BodyPartSlot)i;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label(Labels[i], GUILayout.Width(94));
                        var current = Kit.Current(slot);
                        var part = (BodyPart)EditorGUILayout.ObjectField(current, typeof(BodyPart), false);
                        if (current != part) Change(() => part && part.slot == slot && Kit.Equip(part));
                        var other = Kit.Option(slot, current == Kit.Option(slot, false));
                        using (new EditorGUI.DisabledScope(!other))
                            if (GUILayout.Button(other ? other.displayName : "—", GUILayout.Width(110)))
                                Change(() => other.slot == slot && Kit.Equip(other));
                    }
                }
                if (GUILayout.Button("Refresh meshes from selected parts"))
                    Change(Kit.RefreshParts);
            }
            if (EditorUtility.IsPersistent(Kit))
                EditorGUILayout.HelpBox("Open the prefab or drag it into a scene.", MessageType.Info);
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
            catalog = EditorGUILayout.Foldout(catalog,"Default part sets", true);
            if (catalog)
            {
                serializedObject.Update();
                EditorGUILayout.PropertyField(serializedObject.FindProperty("classic"), true);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("ring"), true);
                serializedObject.ApplyModifiedProperties();
            }
        }

        private void Change(Func<bool> apply)
        {
            if (!Application.isPlaying)
                Undo.RegisterFullObjectHierarchyUndo(Kit.gameObject, "Change Klepa part");
            if (!apply())
            {
                error = "Check the slot, socket names, layer, mesh and material of the part.";
                return;
            }
            error = null;
            if (Application.isPlaying) return;
            EditorUtility.SetDirty(Kit);
            if (!PrefabUtility.IsPartOfPrefabInstance(Kit)) return;
            foreach (var c in Kit.GetComponentsInChildren<Component>(true))
                if (c is KlepaLoadout || c is MeshRenderer || c is MeshFilter || c is Transform)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }
    }
}
