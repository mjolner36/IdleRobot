using System.IO;
using UnityEditor;

namespace BandoWare.GameplayTags.Editor
{
   [InitializeOnLoad]
#if UNITY_7000_0_OR_NEWER
   [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
   public static class GameplayTagsFileWatcher
   {
      internal static event System.Action TagsChanged;
      private static FileSystemWatcher s_FileWatcher;
      private static volatile bool s_ReloadPending;

      static GameplayTagsFileWatcher()
      {
         if (!Directory.Exists(FileGameplayTagSource.DirectoryPath))
            return;

         s_FileWatcher = new FileSystemWatcher(FileGameplayTagSource.DirectoryPath, "*.json");
         s_FileWatcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName;
         s_FileWatcher.Changed += OnFileChanged;
         s_FileWatcher.Created += OnFileChanged;
         s_FileWatcher.Deleted += OnFileChanged;
         s_FileWatcher.Renamed += OnFileChanged;
         s_FileWatcher.EnableRaisingEvents = true;
         EditorApplication.update += ReloadPendingTags;
         AssemblyReloadEvents.beforeAssemblyReload += StopWatching;
         EditorApplication.quitting += StopWatching;
      }

      // FileSystemWatcher runs on a worker thread. Keep all Unity calls on the editor thread.
      private static void OnFileChanged(object sender, FileSystemEventArgs e)
      {
         s_ReloadPending = true;
      }

      private static void ReloadPendingTags()
      {
         if (!s_ReloadPending || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

         s_ReloadPending = false;
         GameplayTagManager.ReloadTags();
         TagsChanged?.Invoke();
      }

      private static void StopWatching()
      {
         EditorApplication.update -= ReloadPendingTags;
         AssemblyReloadEvents.beforeAssemblyReload -= StopWatching;
         EditorApplication.quitting -= StopWatching;
         s_FileWatcher.Dispose();
      }
   }
}
