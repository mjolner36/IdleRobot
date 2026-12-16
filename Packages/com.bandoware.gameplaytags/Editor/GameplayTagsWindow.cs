using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace BandoWare.GameplayTags.Editor
{
    internal sealed class GameplayTagsWindow : EditorWindow
    {
        private TagTree tree;
        private float panelHeight;

        [MenuItem("Tools/Gameplay Tags")]
        private static void Open()
        {
            GetWindow<GameplayTagsWindow>("Gameplay Tags");
        }

        private void OnEnable()
        {
            minSize = new Vector2(440, 320);
            GameplayTagsFileWatcher.TagsChanged += Refresh;
        }

        private void OnDisable()
        {
            GameplayTagsFileWatcher.TagsChanged -= Refresh;
        }

        private void Refresh()
        {
            tree?.Reload();
            Repaint();
        }

        private void OnGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("Exit Play Mode to edit gameplay tags.", MessageType.Info);
                return;
            }

            tree ??= new TagTree(BeginEdit);
            Rect bounds = new Rect(0, 0, position.width, position.height);
            if (GameplayTagManager.HasBeenReloaded && EditorSettings.enterPlayModeOptionsEnabled &&
                (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0)
            {
                // Loaded assets may still reference definitions from the previous registry.
                bounds.height -= 36;
                float y = bounds.yMax + 4;
                EditorGUI.HelpBox(new Rect(4, y, bounds.width - 124, 28),
                    "Refresh loaded tags before Play Mode.", MessageType.Info);
                using (new EditorGUI.DisabledScope(tree.HasPendingEdits))
                    if (GUI.Button(new Rect(bounds.width - 116, y + 2, 112, 24), "Reload Scripts"))
                        EditorUtility.RequestScriptReload();
            }

            tree.OnGUI(bounds);
            if (Event.current.type != EventType.Repaint)
                return;

            // Frame the selection only once the tree has received its smaller viewport.
            float height = tree.Panel?.GetHeight() ?? 0;
            if (height > panelHeight && tree.Panel is EditTagPanel or AddNewTagPanel { IsChild: true } &&
                tree.GetSelection().Count == 1)
            {
                tree.FrameItem(tree.GetSelection()[0]);
                Repaint();
            }
            panelHeight = height;
        }

        private void BeginEdit(GameplayTag tag)
        {
            if (tree.HasPendingEdits || tree.Panel is EditTagPanel current && current.OriginalName == tag.Name)
                return;

            try
            {
                var panel = new EditTagPanel(tag);
                panel.OnSaved += tree.OnEdited;
                tree.ShowPanel(panel);
                tree.SetSelection(new[] { tag.RuntimeIndex }, TreeViewSelectionOptions.RevealAndFrame);
                Repaint();
            }
            catch (System.Exception ex)
            {
                ShowNotification(new GUIContent(ex.Message));
            }
        }

        private sealed class TagTree : GameplayTagTreeViewBase
        {
            private readonly System.Action<GameplayTag> edit;

            internal TagTree(System.Action<GameplayTag> edit) : base(new TreeViewState<int>())
            {
                this.edit = edit;
                ExpandAll();
            }

            protected override void RowGUI(RowGUIArgs args)
            {
                Rect row = args.rowRect;
                row.xMin += GetContentIndent(args.item);
                var item = (GameplayTagTreeViewItem)args.item;
                Rect addButton = new Rect(row.xMax - 28, row.y + 2, 24, row.height - 4);
                Rect editButton = new Rect(addButton.x - 40, addButton.y, 40, addButton.height);
                row.xMax = editButton.x - 4;
                DoTagRowGUI(row, item);
                using (new EditorGUI.DisabledScope(HasPendingEdits || (!item.CanBeDeleted && item.Tag.Definition.SourceCount > 0)))
                    if (GUI.Button(editButton, "Edit", EditorStyles.miniButtonLeft))
                        edit(item.Tag);
                using (new EditorGUI.DisabledScope(HasPendingEdits))
                {
                    if (GUI.Button(addButton, GUIUtility.TempContent("+", "Add Child Tag"), EditorStyles.miniButtonRight))
                    {
                        CreateAddNewTagPanel(item.Tag);
                        SetSelection(new[] { item.id }, TreeViewSelectionOptions.RevealAndFrame);
                    }
                }
            }

            protected override void DoubleClickedItem(int id)
            {
                var item = FindItem(id);
                if (item != null)
                    edit(item.Tag);
            }

            internal void OnEdited(GameplayTag tag)
            {
                Reload();
                OnTagAdded(tag);
            }

            protected override void OnTagAdded(GameplayTag tag)
            {
                var item = FindItem(tag.RuntimeIndex);
                if (hasSearch && (item == null || !DoesItemMatchSearch(item, searchString)))
                    searchString = string.Empty;
                SetSelection(new[] { tag.RuntimeIndex }, TreeViewSelectionOptions.RevealAndFrame);
            }

            protected override void OnTagDeleted(GameplayTag tag)
            {
                SetSelection(System.Array.Empty<int>());
            }
        }
    }
}
