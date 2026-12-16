using System.Collections.Generic;
using GameplayAbilitySystem.Attributes;
using GameplayAbilitySystem.Effects;
using UnityEditor;
using UnityEngine;

namespace GameplayAbilitySystem.Editor
{
    [CustomPropertyDrawer(typeof(GameplayEffectModifierDefinition))]
    public sealed class GameplayEffectModifierDrawer : PropertyDrawer
    {
        private static readonly GUIContent SourceLabel = new("Magnitude Source");
        private static readonly GUIContent[] Sources =
        {
            new("Constant"),
            new("Set By Caller")
        };

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded)
                return height;

            foreach (SerializedProperty field in GetVisibleFields(property))
            {
                height += EditorGUI.GetPropertyHeight(field, true) + EditorGUIUtility.standardVerticalSpacing;
            }

            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            using var scope = new EditorGUI.PropertyScope(position, label, property);
            var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, scope.content, true);
            if (!property.isExpanded)
                return;

            int previousIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel++;
            try
            {
                foreach (SerializedProperty field in GetVisibleFields(property))
                {
                    row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
                    row.height = EditorGUI.GetPropertyHeight(field, true);
                    if (field.name == "useSetByCaller")
                        DrawSource(row, field);
                    else
                        EditorGUI.PropertyField(row, field, true);
                }
            }
            finally
            {
                EditorGUI.indentLevel = previousIndent;
            }
        }

        private static IEnumerable<SerializedProperty> GetVisibleFields(SerializedProperty property)
        {
            yield return property.FindPropertyRelative("attribute");
            yield return property.FindPropertyRelative("operation");

            SerializedProperty source = property.FindPropertyRelative("useSetByCaller");
            yield return source;
            if (source.hasMultipleDifferentValues || !source.boolValue)
                yield return property.FindPropertyRelative("magnitude");

            SerializedProperty operation = property.FindPropertyRelative("operation");
            if (!operation.hasMultipleDifferentValues && operation.intValue == (int)AttributeOperation.Override)
                yield return property.FindPropertyRelative("layer");

            yield return property.FindPropertyRelative("sourceTagRequirements");
            yield return property.FindPropertyRelative("targetTagRequirements");
        }

        private static void DrawSource(Rect position, SerializedProperty source)
        {
            using var scope = new EditorGUI.PropertyScope(position, SourceLabel, source);
            bool previousMixedValue = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = source.hasMultipleDifferentValues;
            int selected = source.hasMultipleDifferentValues ? -1 : source.boolValue ? 1 : 0;
            EditorGUI.BeginChangeCheck();
            selected = EditorGUI.Popup(position, scope.content, selected, Sources);
            if (EditorGUI.EndChangeCheck())
                source.boolValue = selected == 1;

            EditorGUI.showMixedValue = previousMixedValue;
        }
    }
}
