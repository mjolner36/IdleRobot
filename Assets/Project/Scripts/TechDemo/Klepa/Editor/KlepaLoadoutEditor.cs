using System;
using Idle.Gameplay.Characters;
using UnityEditor;
using UnityEngine;

namespace Klepa.Modular.Editor
{
    [CustomEditor(typeof(KlepaLoadout))]
    public sealed class KlepaLoadoutEditor : UnityEditor.Editor
    {
        static readonly string[] Labels =
            { "Голова", "Корпус", "Правая рука", "Левая рука", "Правая нога", "Левая нога" };
        string error;
        bool catalog;
        KlepaLoadout Kit => (KlepaLoadout)target;

        public override void OnInspectorGUI()
        {
            EditorGUILayout.LabelField("Сборка Клёпы", EditorStyles.boldLabel);
            if (Application.isPlaying && Kit.GetComponentInParent<PlayerCharacter>(true) != null)
            {
                EditorGUILayout.HelpBox("В режиме игры экипировку игрока задаёт PlayerState.", MessageType.Info);
                return;
            }

            using (new EditorGUI.DisabledScope(EditorUtility.IsPersistent(Kit)))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("База")) Change(() => Kit.SetPreset(0));
                    if (GUILayout.Button("По арту")) Change(() => Kit.SetPreset(4));
                    if (GUILayout.Button("Ринг")) Change(() => Kit.SetPreset(63));
                }
                EditorGUILayout.Space(6);
                for (int i = 0; i < Labels.Length; ++i)
                {
                    var slot = (Slot)i;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label(Labels[i], GUILayout.Width(94));
                        var current = Kit.Current(slot);
                        var part = (KlepaPart)EditorGUILayout.ObjectField(current, typeof(KlepaPart), false);
                        if (current != part) Change(() => part && part.slot == slot && Kit.Equip(part));
                        var other = Kit.Option(slot, current == Kit.Option(slot, false));
                        using (new EditorGUI.DisabledScope(!other))
                            if (GUILayout.Button(other ? other.displayName : "—", GUILayout.Width(92)))
                                Change(() => other.slot == slot && Kit.Equip(other));
                    }
                }
                if (GUILayout.Button("Обновить сетки из выбранных деталей"))
                    Change(RefreshParts);
            }
            if (EditorUtility.IsPersistent(Kit))
                EditorGUILayout.HelpBox("Откройте префаб или перетащите его на сцену.", MessageType.Info);
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
            catalog = EditorGUILayout.Foldout(catalog,"Два набора по умолчанию", true);
            if (catalog)
            {
                serializedObject.Update();
                EditorGUILayout.PropertyField(serializedObject.FindProperty("classic"), true);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("ring"), true);
                serializedObject.ApplyModifiedProperties();
            }
        }

        bool RefreshParts()
        {
            for (int i = 0; i < KlepaLoadout.SlotCount; ++i)
            {
                var part = Kit.Current((Slot)i);
                if (!Kit.CanEquip(part) || part.slot != (Slot)i) return false;
            }
            for (int i = 0; i < KlepaLoadout.SlotCount; ++i)
                Kit.Equip(Kit.Current((Slot)i));
            return true;
        }

        void Change(Func<bool> apply)
        {
            if (!Application.isPlaying)
                Undo.RegisterFullObjectHierarchyUndo(Kit.gameObject, "Сменить деталь Клёпы");
            if (!apply())
            {
                error = "Проверьте слот, имена креплений, слой, сетку и материал детали.";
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
