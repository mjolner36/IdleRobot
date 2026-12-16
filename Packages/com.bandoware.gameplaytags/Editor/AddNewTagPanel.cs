using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BandoWare.GameplayTags.Editor
{
   internal class AddNewTagPanel : ITagPanel
   {
      private const int k_NewFileOptionIndex = 0;
      private const string k_NameControl = "GameplayTags.NewTag.Name";
      private readonly string m_InitialName;
      private bool m_FocusName;

      internal bool IsChild => m_InitialName.Length != 0;
      internal bool HasChanges => m_NewTagName != m_InitialName || !string.IsNullOrEmpty(m_NewTagComment);

      public event Action OnClose;
      public event Action<GameplayTag> OnTagAdded;

      private bool HasError => !string.IsNullOrEmpty(m_ValidationError);

      private string m_NewTagName;
      private string m_NewTagComment;
      private string m_NewSourceFileName = string.Empty;
      private string[] m_SourceFileNameOptions;
      private FileGameplayTagSource[] m_SourceFileOptions;
      private int m_SelectedSourceFileIndex;
      private string m_ValidationError;

      private GUIStyle m_PanelStyle;
      private GUIStyle m_PanelTitleStyle;

      public AddNewTagPanel(GameplayTag parent = default)
      {
         m_PanelStyle = new GUIStyle(EditorStyles.toolbar)
         {
            fixedHeight = 0,
            padding = new RectOffset(32, 32, 0, 0)
         };

         m_PanelTitleStyle = new GUIStyle(EditorStyles.boldLabel)
         {
            fontSize = 13,
            alignment = TextAnchor.MiddleCenter,
            margin = new RectOffset(0, 0, 4, 4)
         };

         List<string> sourceFileOptions = new() { "New File" };
         List<FileGameplayTagSource> sourceFileList = new() { null };

         foreach (FileGameplayTagSource source in FileGameplayTagSource.GetAllFileSources())
         {
            sourceFileOptions.Add(source.Name);
            sourceFileList.Add(source);
         }

         m_SourceFileNameOptions = sourceFileOptions.ToArray();
         m_SourceFileOptions = sourceFileList.ToArray();
         var defaults = GetDefaults(parent);
         m_InitialName = defaults.Prefix;
         m_SelectedSourceFileIndex = IsChild
            ? Math.Max(0, Array.IndexOf(m_SourceFileNameOptions, defaults.Source))
            : Mathf.Min(1, m_SourceFileNameOptions.Length - 1);

         if (m_SelectedSourceFileIndex == k_NewFileOptionIndex)
            m_NewSourceFileName = "DefaultGameplayTags.json";

         m_NewTagName = m_InitialName;
         m_NewTagComment = string.Empty;
         m_FocusName = IsChild;
      }

      internal static (string Prefix, string Source) GetDefaults(GameplayTag parent)
      {
         if (parent.IsNone)
            return (string.Empty, null);

         static string FileName(GameplayTag tag)
         {
            foreach (var source in tag.Definition.GetAllSources())
               if (source is FileGameplayTagSource file)
                  return file.Name;
            return null;
         }

         // Implicit parents have no file of their own. Use the first file in that branch.
         string source = FileName(parent);
         if (source == null)
         {
            foreach (var child in parent.ChildTags)
            {
               source = FileName(child);
               if (source != null)
                  break;
            }
         }
         return (parent.Name + ".", source);
      }

      public void OnGUI(Rect rect)
      {
         GUILayout.BeginArea(rect, m_PanelStyle);
         GUILayout.FlexibleSpace();

         GUILayout.Label(IsChild ? "Add Child Tag" : "Add New Tag", m_PanelTitleStyle);

         float previousLabelWidth = EditorGUIUtility.labelWidth;
         EditorGUIUtility.labelWidth = 90;

         EditorGUI.BeginChangeCheck();
         Rect nameRect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), GUIUtility.TempContent("Name"));
         GUI.SetNextControlName(k_NameControl);
         m_NewTagName = GUI.TextField(nameRect, m_NewTagName, EditorStyles.textField);
         if (m_FocusName && Event.current.type == EventType.Repaint)
         {
            GUI.FocusControl(k_NameControl);
            int id = UnityEngine.GUIUtility.keyboardControl;
            var editor = (TextEditor)UnityEngine.GUIUtility.GetStateObject(typeof(TextEditor), id);
            editor.DetectFocusChange();
            editor.MoveTextEnd();
            m_FocusName = false;
         }
         m_NewTagComment = EditorGUILayout.TextField("Comment", m_NewTagComment);

         GUILayout.BeginHorizontal();

         m_SelectedSourceFileIndex = EditorGUILayout.Popup("Source File", m_SelectedSourceFileIndex, m_SourceFileNameOptions);

         if (m_SelectedSourceFileIndex == k_NewFileOptionIndex)
            m_NewSourceFileName = EditorGUILayout.TextField(GUIContent.none, m_NewSourceFileName);

         GUILayout.EndHorizontal();

         EditorGUIUtility.labelWidth = previousLabelWidth;

         if (EditorGUI.EndChangeCheck())
            m_ValidationError = null;

         if (HasError)
            EditorGUILayout.HelpBox(m_ValidationError, MessageType.Error);

         GUILayout.Space(10);

         GUILayout.BeginHorizontal();
         GUILayout.FlexibleSpace();

         bool add;
         using (new EditorGUI.DisabledScope(IsChild && m_NewTagName == m_InitialName))
            add = GUILayout.Button("Add");
         if (add)
         {
            ValidateFields();

            if (!HasError)
            {
               try
               {
                  FileGameplayTagSource source = GetOrCreateFileTagSource();
                  source.AddTag(m_NewTagName, m_NewTagComment);

                  GameplayTagManager.ReloadTags();

                  GameplayTag addedTag = GameplayTagManager.RequestTag(m_NewTagName);

                  if (!addedTag.IsValid)
                  {
                     Debug.LogError("Tag was added but could not be found after reloading.");
                     return;
                  }

                  OnTagAdded?.Invoke(addedTag);
               }
               catch (Exception e)
               {
                  m_ValidationError = $"Failed to add tag: {e.Message}";
               }

               if (!HasError)
                  OnClose?.Invoke();
            }
         }

         if (GUILayout.Button("Cancel"))
            OnClose?.Invoke();

         GUILayout.FlexibleSpace();
         GUILayout.EndHorizontal();

         GUILayout.FlexibleSpace();
         GUILayout.EndArea();
      }

      public float GetHeight()
      {
         if (HasError)
            return 160;

         return 140;
      }

      private FileGameplayTagSource GetOrCreateFileTagSource()
      {
         if (m_SelectedSourceFileIndex != k_NewFileOptionIndex)
         {
            FileGameplayTagSource source = m_SourceFileOptions[m_SelectedSourceFileIndex];
            if (!source.TryLoad())
               throw new IOException("Could not read the latest tag file.");
            return source;
         }

         string filePath = Path.Combine(FileGameplayTagSource.DirectoryPath, m_NewSourceFileName);
         filePath = Path.GetFullPath(filePath);
         filePath = Path.ChangeExtension(filePath, ".json");

         FileGameplayTagSource newSource = new(filePath);

         if (!newSource.TryLoad())
            throw new Exception("Failed to create new source file.");

         return newSource;
      }

      private void ValidateFields()
      {
         m_ValidationError = null;

         if (!GameplayTagUtility.IsNameValid(m_NewTagName, out m_ValidationError))
            return;

         foreach (string prefix in GameplayTagUtility.GetHeirarchyNames(m_NewTagName))
         {
            if (GameplayTagManager.RequestTag(prefix, out var tag) && tag.Name != prefix)
            {
               m_ValidationError = $"'{prefix}' is a former name of '{tag.Name}'.";
               return;
            }
         }

         if (m_SelectedSourceFileIndex == k_NewFileOptionIndex)
         {
            if (string.IsNullOrWhiteSpace(m_NewSourceFileName) ||
               m_NewSourceFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
               string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(m_NewSourceFileName)))
            {
               m_ValidationError = "Enter a file name without a folder path.";
               return;
            }

            string extension = Path.GetExtension(m_NewSourceFileName);
            if (!string.IsNullOrEmpty(extension) && !extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
               m_ValidationError = "Invalid file extension. Must be .json or can be omitted.";
               return;
            }

            string filePath = Path.Combine(FileGameplayTagSource.DirectoryPath, m_NewSourceFileName);
            filePath = Path.GetFullPath(filePath);
            filePath = Path.ChangeExtension(filePath, ".json");

            if (File.Exists(filePath))
            {
               m_ValidationError = "A source file with this name already exists.";
               return;
            }

            if (!Directory.Exists(Path.GetDirectoryName(filePath)))
            {
               m_ValidationError = "The specified directory does not exist.";
               return;
            }

            if (!filePath.StartsWith(FileGameplayTagSource.DirectoryPath, StringComparison.OrdinalIgnoreCase))
            {
               m_ValidationError = $"Source file must be created inside the '{FileGameplayTagSource.DirectoryPath}' directory.";
               return;
            }
         }
         else
         {
            FileGameplayTagSource source = m_SourceFileOptions[m_SelectedSourceFileIndex];
            if (source == null)
            {
               m_ValidationError = "Invalid source file selection.";
               return;
            }

            if (!File.Exists(source.FilePath))
            {
               m_ValidationError = "The selected source file no longer exists.";
               return;
            }
         }
      }
   }
}
