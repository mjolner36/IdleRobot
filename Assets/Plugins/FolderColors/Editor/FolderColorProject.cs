using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FolderColors
{
    [InitializeOnLoad]
#if UNITY_7000_0_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class FolderColorProject
    {
        // Keep the plugin movable without storing a machine-specific asset path.
        internal const string SettingsGuid = "21408355682841afbb7795532ec03347";
        private const string MenuPath = "Assets/Set Color";
        private static FolderColorSettings settings;
        private static Texture icon;
        private static HashSet<string> previewFolders;
        private static Color previewColor;

        static FolderColorProject()
        {
            EditorApplication.delayCall += Load;
            EditorApplication.projectChanged += Load;
            EditorApplication.projectWindowItemOnGUI += DrawItem;
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        private static void Load()
        {
            if (!settings)
                settings = AssetDatabase.LoadAssetAtPath<FolderColorSettings>(AssetDatabase.GUIDToAssetPath(SettingsGuid));

            EditorApplication.RepaintProjectWindow();
        }

        private static void OnUndoRedo()
        {
            if (settings)
                AssetDatabase.SaveAssetIfDirty(settings);

            EditorApplication.RepaintProjectWindow();
        }

        private static bool IsFolder(string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return path.StartsWith("Assets/", System.StringComparison.Ordinal) && AssetDatabase.IsValidFolder(path);
        }

        [MenuItem(MenuPath, true)]
        private static bool Validate() => settings && Selection.assetGUIDs.Any(IsFolder);

        [MenuItem(MenuPath, false, 20)]
        private static void Open()
        {
            var folders = Selection.assetGUIDs.Where(IsFolder).ToHashSet();
            if (settings && folders.Count > 0)
                FolderColorWindow.Open(settings, folders);
        }

        internal static void Preview(HashSet<string> folders = null, Color color = default)
        {
            previewFolders = folders;
            previewColor = color;
            EditorApplication.RepaintProjectWindow();
        }

        private static void DrawItem(string guid, Rect rect)
        {
            if (Event.current.type != EventType.Repaint || !settings || string.IsNullOrEmpty(guid))
                return;

            Color color;
            if (previewFolders != null && previewFolders.Contains(guid))
                color = previewColor;
            else if (!settings.TryGetColor(guid, out color))
                return;

            // A list row starts at the icon. A grid cell includes the caption below it.
            float size = rect.height <= 20 ? 16 : Mathf.Min(rect.width, rect.height);
            DrawIcon(new Rect(rect.x, rect.y, size, size), color);
        }

        internal static void DrawIcon(Rect rect, Color color)
        {
            if (!icon)
                icon = EditorGUIUtility.IconContent("Folder On Icon").image;

            GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true, 0, color, 0, 0);
        }
    }
}
