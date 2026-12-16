using System;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace BandoWare.GameplayTags.Editor
{
#if UNITY_7000_0_OR_NEWER
   [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
   public class GameplayTagTreeView : GameplayTagTreeViewBase
   {
      private static GUIContent s_TempContent = new();
      private Action m_OnSelectionChange;
      private SerializedProperty m_TagNameProperty;

      public GameplayTagTreeView(TreeViewState<int> treeViewState, SerializedProperty tagProperty, Action onSelectionChange, string rootTag = null)
      : base(treeViewState, rootTag)
      {
         m_OnSelectionChange = onSelectionChange;
         m_TagNameProperty = tagProperty.FindPropertyRelative("m_Name");
         m_TagNameProperty.serializedObject.Update();

         SelectStoredTag();
      }

      private void SelectStoredTag()
      {
         if (TryResolveStoredTag(m_TagNameProperty, out GameplayTag tag) && FindItem(tag.RuntimeIndex) != null)
            SetSelection(new[] { tag.RuntimeIndex }, TreeViewSelectionOptions.RevealAndFrame);
         else
            SetSelection(Array.Empty<int>());
      }

      protected override void OnTagDeleted(GameplayTag tag)
      {
         if (ReferencesTag(m_TagNameProperty, tag))
         {
            m_TagNameProperty.stringValue = null;
            m_TagNameProperty.serializedObject.ApplyModifiedProperties();
         }

         SelectStoredTag();
      }

      protected override void OnTagAdded(GameplayTag tag)
      {
         SelectStoredTag();
      }

      protected override void OnToolbarGUI()
      {
         if (ToolbarButton("Reset"))
         {
            m_TagNameProperty.stringValue = null;
            m_TagNameProperty.serializedObject.ApplyModifiedProperties();
            SetSelection(Array.Empty<int>());
         }
      }

      protected override bool CanMultiSelect(TreeViewItem<int> item)
      {
         return false;
      }

      protected override void RowGUI(RowGUIArgs args)
      {
         bool isNone = args.item is not GameplayTagTreeViewItem;
         float indent = GetContentIndent(args.item);
         Rect rect = args.rowRect;
         rect.xMin += indent;

         if (isNone)
         {
            if (GUI.Button(rect, args.label, EditorStyles.label))
            {
               m_TagNameProperty.stringValue = null;
               m_TagNameProperty.serializedObject.ApplyModifiedProperties();

               m_OnSelectionChange?.Invoke();
            }

            return;
         }

         GameplayTagTreeViewItem item = args.item as GameplayTagTreeViewItem;

         Rect selectRect = rect;
         selectRect.xMax -= DeleteButtonWidth;
         if (GUI.Button(selectRect, s_TempContent, EditorStyles.label))
         {
            m_TagNameProperty.stringValue = item.Tag.Name;
            m_TagNameProperty.serializedObject.ApplyModifiedProperties();

            m_OnSelectionChange?.Invoke();
         }

         DoTagRowGUI(rect, item);
      }
   }
}
