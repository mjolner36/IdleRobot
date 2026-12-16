using System;
using UnityEditor;
using UnityEngine;

namespace BandoWare.GameplayTags.Editor
{
    internal sealed class EditTagPanel : ITagPanel
    {
        private const float FormHeight = 128;
        private readonly GameplayTagEdit edit;
        private readonly GUIStyle background = new(EditorStyles.toolbar) { fixedHeight = 0 };
        private readonly GUIStyle title = new(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
        private readonly GUIStyle commentStyle = new(EditorStyles.textArea) { wordWrap = true };
        private string tagName;
        private string comment;
        private string error;

        public event Action OnClose;
        internal event Action<GameplayTag> OnSaved;
        internal string OriginalName => edit.OldName;
        internal bool HasChanges => tagName != edit.OldName || comment != (edit.Comment ?? string.Empty);

        internal EditTagPanel(GameplayTag tag)
        {
            edit = GameplayTagEdit.Open(tag);
            tagName = edit.OldName;
            comment = edit.Comment ?? string.Empty;
        }

        public float GetHeight() => FormHeight + (error != null || tagName != edit.OldName ? 36 : 0);

        public void OnGUI(Rect rect)
        {
            GUI.Box(rect, GUIContent.none, background);
            var line = new Rect(rect.x + 16, rect.y + 5, rect.width - 32, 20);
            string heading = edit.SourceCount == 1 ? "Edit Tag" : $"Edit Tag in {edit.SourceCount} files";
            EditorGUI.LabelField(line, heading, title);

            line.y += 23;
            var input = line;
            input.xMin += 76;
            EditorGUI.BeginChangeCheck();
            EditorGUI.LabelField(line, "Name");
            tagName = EditorGUI.TextField(input, tagName);
            line.y += 23;
            input.y = line.y;
            input.height = 44;
            EditorGUI.LabelField(line, "Comment");
            comment = EditorGUI.TextArea(input, comment, commentStyle);
            if (EditorGUI.EndChangeCheck())
                error = null;

            if (rect.height > FormHeight)
            {
                var message = new Rect(line.x, input.yMax + 4, line.width, 32);
                if (error != null)
                    EditorGUI.HelpBox(message, error, MessageType.Error);
                else if (tagName != edit.OldName)
                    EditorGUI.HelpBox(message, edit.ChildCount == 0
                        ? "Existing references will follow the new name."
                        : $"This also renames {edit.ChildCount} child {(edit.ChildCount == 1 ? "tag" : "tags")}. Existing references will follow.",
                        MessageType.Info);
            }

            var button = new Rect(rect.center.x - 78, rect.yMax - 26, 76, 20);
            using (new EditorGUI.DisabledScope(!HasChanges))
                if (GUI.Button(button, "Save"))
                    Save();
            button.x += 80;
            if (GUI.Button(button, "Cancel"))
                OnClose?.Invoke();
        }

        private void Save()
        {
            try
            {
                edit.Save(tagName, comment);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return;
            }

            OnClose?.Invoke();
            GameplayTagManager.ReloadTags();
            OnSaved?.Invoke(GameplayTagManager.RequestTag(tagName));
        }
    }
}
