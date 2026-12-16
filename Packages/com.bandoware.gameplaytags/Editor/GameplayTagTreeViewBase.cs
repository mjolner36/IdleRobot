using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace BandoWare.GameplayTags.Editor
{
   internal interface ITagPanel
   {
      event Action OnClose;
      float GetHeight();
      void OnGUI(Rect rect);
   }

   public class GameplayTagTreeViewItem : TreeViewItem<int>
   {
      public GameplayTag Tag => m_Tag;

      public string DisplayName => Tag.Label;

      public bool IsIncluded { get; set; }

      public bool IsExplicitIncluded { get; set; }

      public bool CanBeDeleted { get; set; }

      private GameplayTag m_Tag;

      public GameplayTagTreeViewItem(int id, GameplayTag tag)
         : base(id, tag.HierarchyLevel, tag.Label)
      {
         m_Tag = tag;

         foreach (IGameplayTagSource source in tag.Definition.GetAllSources())
         {
            if (source is IDeleteTagHandler)
               CanBeDeleted = true;
         }
      }
   }

#if UNITY_7000_0_OR_NEWER
   [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
   internal class GUIUtility
   {
      private static GUIContent s_TempContent;

      public static GUIContent TempContent(string text, string tooltip = null)
      {
         s_TempContent ??= new GUIContent();
         s_TempContent.text = text;
         s_TempContent.tooltip = tooltip;
         s_TempContent.image = null;
         return s_TempContent;
      }

      public static GUIContent TempContent(Texture image, string tooltip = null)
      {
         s_TempContent ??= new GUIContent();
         s_TempContent.image = image;
         s_TempContent.tooltip = tooltip;
         s_TempContent.text = null;
         return s_TempContent;
      }

      public static GUIContent TempContent(string text, Texture image, string tooltip = null)
      {
         s_TempContent ??= new GUIContent();
         s_TempContent.text = text;
         s_TempContent.image = image;
         s_TempContent.tooltip = tooltip;
         return s_TempContent;
      }
   }

#if UNITY_7000_0_OR_NEWER
   [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
   public abstract class GameplayTagTreeViewBase : TreeViewPopupContent.TreeView
   {
      protected const float DeleteButtonWidth = 24;

      public bool IsEmpty => m_IsEmpty;

      private static Styles s_Styles;
      private SearchField m_SearchField;
      private bool m_IsEmpty;
      internal ITagPanel Panel { get; private set; }
      internal bool HasPendingEdits => Panel is EditTagPanel { HasChanges: true } or AddNewTagPanel { HasChanges: true };
      private readonly string m_RootTag;
      private Dictionary<string, string> m_ResolvedAliases;

      public GameplayTagTreeViewBase(TreeViewState<int> treeViewState, string rootTag = null)
         : base(treeViewState)
      {
         m_RootTag = rootTag;
         m_SearchField = new SearchField();
         showAlternatingRowBackgrounds = true;
         rowHeight = 24;

         Reload();
      }

      public override void OnGUI(Rect rect)
      {
         s_Styles ??= new Styles();

         Rect toolbarRect = rect;
         toolbarRect.height = EditorStyles.toolbar.fixedHeight * 2;
         ToolbarGUI(toolbarRect);

         rect.yMin += toolbarRect.height;

         // The toolbar and active form stay fixed while only the rows scroll.
         if (Panel != null)
         {
            Rect panelRect = rect;
            panelRect.height = Panel.GetHeight();
            rect.yMin += panelRect.height;
            Panel.OnGUI(panelRect);
         }

         rect.height = Mathf.Clamp(rect.height, 0, GetTotalHeight());
         base.OnGUI(rect);
      }

      private void ToolbarGUI(Rect rect)
      {
         Rect topRect = rect;
         rect.height = EditorStyles.toolbar.fixedHeight;
         Rect bottomRect = rect;
         bottomRect.y += rect.height;
         rect.height = EditorStyles.toolbar.fixedHeight;

         GUILayout.BeginArea(topRect);
         GUILayout.BeginHorizontal(EditorStyles.toolbar);

         if (ToolbarButton("Expand All"))
            ExpandAll();

         if (ToolbarButton("Collapse All"))
            CollapseAll();

         OnToolbarGUI();

         GUILayout.FlexibleSpace();

         using (new EditorGUI.DisabledScope(HasPendingEdits))
         {
            if (Panel is not AddNewTagPanel && (rect.width >= 420
               ? ToolbarButton("+ Add Tag")
               : ToolbarButton(s_Styles.AddNewTagIcon, "Add New Tag")))
               CreateAddNewTagPanel();
         }

         GUILayout.EndHorizontal();
         GUILayout.EndArea();

         GUILayout.BeginArea(bottomRect);
         GUILayout.BeginHorizontal(EditorStyles.toolbar);

         GUILayout.Space(4);

         searchString = m_SearchField.OnToolbarGUI(searchString);

         GUILayout.Space(4);

         GUILayout.EndHorizontal();
         GUILayout.EndArea();
      }

      internal void ShowPanel(ITagPanel panel)
      {
         GUI.FocusControl(null);
         Panel = panel;
         panel.OnClose += () =>
         {
            GUI.FocusControl(null);
            Panel = null;
         };
      }

      internal void CreateAddNewTagPanel(GameplayTag parent = default)
      {
         var panel = new AddNewTagPanel(parent);
         panel.OnTagAdded += tag =>
         {
            Reload();
            OnTagAdded(tag);
         };
         ShowPanel(panel);
      }

      private void CreateDeleteTagPanel(GameplayTag tag)
      {
         var panel = new DeleteTagPanel(tag);
         panel.OnTagDeleted += () =>
         {
            Reload();
            OnTagDeleted(tag);
         };
         ShowPanel(panel);
      }

      protected virtual void OnTagDeleted(GameplayTag tag)
      { }

      protected virtual void OnTagAdded(GameplayTag tag)
      { }

      protected virtual void OnToolbarGUI()
      { }

      // Deletion reloads the registry before notifying the picker. Keep the old names
      // for this popup only, without modifying the asset when the picker opens.
      protected bool TryResolveStoredTag(SerializedProperty property, out GameplayTag tag)
      {
         string name = property.stringValue;
         if (!GameplayTagManager.RequestTag(name, out tag))
            return false;

         if (name != tag.Name)
            (m_ResolvedAliases ??= new())[name] = tag.Name;
         return true;
      }

      protected bool ReferencesTag(SerializedProperty property, GameplayTag tag)
      {
         string name = property.stringValue;
         if (m_ResolvedAliases != null && m_ResolvedAliases.TryGetValue(name, out string resolved))
            name = resolved;
         return string.Equals(name, tag.Name, StringComparison.OrdinalIgnoreCase);
      }

      protected void DoTagRowGUI(Rect rect, GameplayTagTreeViewItem item)
      {
         bool isMouseOver = rect.Contains(Event.current.mousePosition);

         Rect deleteButtonRect = rect;
         deleteButtonRect.xMin = deleteButtonRect.xMax - DeleteButtonWidth;

         Color prevColor = GUI.color;
         GUI.color = item.CanBeDeleted ? prevColor : new Color(1, 1, 1, 0.3f);
         string tooltip = item.CanBeDeleted ? "Delete Tag" : "Tag cannot be deleted (Read-Only)";

         GUIContent deleteButtonContent = GUIUtility.TempContent(s_Styles.DeleteTagIcon, tooltip);
         using (new EditorGUI.DisabledScope(HasPendingEdits))
            if (GUI.Button(deleteButtonRect, deleteButtonContent, EditorStyles.label) && item.CanBeDeleted)
               CreateDeleteTagPanel(item.Tag);

         GUI.color = prevColor;

         rect.xMax -= DeleteButtonWidth;

         Rect labelRect = rect;
         labelRect.height = EditorGUIUtility.singleLineHeight;
         labelRect.center = new Vector2(labelRect.center.x, rect.center.y);

         string label = hasSearch ? item.Tag.Name : item.displayName;
         string description = item.Tag.Description;

         if (item.Tag.Definition.SourceCount > 0)
         {
            string sourceText;

            if (item.Tag.Definition.SourceCount == 1)
               sourceText = item.Tag.Definition.GetSource(0).Name;
            else
               sourceText = "(Multiple Sources)";

            string sourceTooltip = string.Empty;

            if (isMouseOver)
            {
               sourceTooltip = "Sources:\n";
               for (int i = 0; i < item.Tag.Definition.SourceCount; i++)
               {
                  IGameplayTagSource source = item.Tag.Definition.GetSource(i);
                  if (source is not IDeleteTagHandler)
                     sourceTooltip += $"{source.Name} (Read-Only)\n";
                  else
                     sourceTooltip += $"{source.Name}\n";
               }

               sourceTooltip = sourceTooltip.TrimEnd();
            }

            float labelWidth = GUI.skin.label.CalcSize(GUIUtility.TempContent(label)).x;
            GUIContent sourceContent = GUIUtility.TempContent(sourceText, sourceTooltip);
            float sourceWidth = Mathf.Ceil(s_Styles.TagSourceLabel.CalcSize(sourceContent).x);
            if (labelWidth + sourceWidth + 8 <= labelRect.width)
            {
               Rect sourceRect = labelRect;
               sourceRect.xMin = sourceRect.xMax - sourceWidth;
               labelRect.xMax = sourceRect.xMin - 8;
               GUI.Label(sourceRect, sourceContent, s_Styles.TagSourceLabel);
            }
            else if (isMouseOver)
            {
               description = $"{item.Tag.Name}\n{description}\n{sourceTooltip}";
            }
         }

         GUI.Label(labelRect, GUIUtility.TempContent(label, description));
      }

      protected bool ToolbarButton(string text)
      {
         return GUILayout.Button(text, EditorStyles.toolbarButton, GUILayout.ExpandWidth(false));
      }

      protected bool ToolbarButton(Texture texture, string tooltip = null)
      {
         return GUILayout.Button(GUIUtility.TempContent(texture, tooltip), EditorStyles.toolbarButton, GUILayout.ExpandWidth(false));
      }

      protected override bool DoesItemMatchSearch(TreeViewItem<int> item, string search)
      {
         GameplayTagTreeViewItem tagItem = item as GameplayTagTreeViewItem;
         bool nameMatches = tagItem.Tag.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

         if (nameMatches)
            return true;

         for (int i = 0; i < tagItem.Tag.Definition.SourceCount; i++)
         {
            IGameplayTagSource source = tagItem.Tag.Definition.GetSource(i);
            if (source.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
               return true;
         }

         return false;
      }

      protected override TreeViewItem<int> BuildRoot()
      {
         TreeViewItem<int> root = new(-2, -1, "<Root>");
         m_IsEmpty = true;

         List<TreeViewItem<int>> items = new();
         bool filtered = !string.IsNullOrEmpty(m_RootTag);
         bool hasRoot = GameplayTagManager.RequestTag(m_RootTag, out GameplayTag rootTag);

         foreach (GameplayTag tag in GameplayTagManager.GetAllTags())
         {
            if (filtered && (!hasRoot || (tag != rootTag && !tag.IsChildOf(rootTag))))
               continue;

            var item = new GameplayTagTreeViewItem(tag.RuntimeIndex, tag);
            if (hasRoot)
               item.depth -= rootTag.HierarchyLevel;
            items.Add(item);
            m_IsEmpty = false;
         }

         SetupParentsAndChildrenFromDepths(root, items);
         return root;
      }

      protected GameplayTagTreeViewItem FindItem(int runtimeTagIndex)
      {
         return FindItem(runtimeTagIndex, rootItem) as GameplayTagTreeViewItem;
      }

      protected class Styles
      {
         public readonly GUIStyle SearchField;
         public readonly GUIStyle TagSourceLabel;
         public readonly Texture AddNewTagIcon;
         public readonly Texture DeleteTagIcon;

         public Styles()
         {
            SearchField = new GUIStyle("SearchTextField");

            TagSourceLabel = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
            {
               alignment = TextAnchor.MiddleRight,
               fontSize = 10,
               padding = new RectOffset(0, 4, 0, 0)
            };

            AddNewTagIcon = EditorGUIUtility.IconContent("Toolbar Plus").image;
            DeleteTagIcon = EditorGUIUtility.IconContent("Toolbar Minus").image;
         }
      }
   }
}
