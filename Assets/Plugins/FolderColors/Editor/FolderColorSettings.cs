using System;
using System.Collections.Generic;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("FolderColors.Editor.Tests")]

namespace FolderColors
{
    internal sealed class FolderColorSettings : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            public string guid;
            public string hex;
        }

        [SerializeField, HideInInspector] private List<Entry> folders = new();
        [SerializeField, HideInInspector] private List<string> palette = new();
        private Dictionary<string, Color> cache;

        internal IReadOnlyList<string> Palette => palette;

        // Undo and asset reimports can both replace the serialized lists.
        private void OnValidate() => cache = null;

        internal bool TryGetColor(string guid, out Color color)
        {
            if (cache == null)
            {
                cache = new Dictionary<string, Color>();
                foreach (var entry in folders)
                {
                    if (!string.IsNullOrEmpty(entry.guid) &&
                        ColorUtility.TryParseHtmlString("#" + entry.hex, out var value))
                        cache[entry.guid] = value;
                }
            }

            return cache.TryGetValue(guid, out color);
        }

        internal void SetColor(HashSet<string> guids, Color? color)
        {
            folders.RemoveAll(entry => guids.Contains(entry.guid));
            cache = null;
            if (!color.HasValue)
                return;

            var hex = SaveSwatch(color.Value);
            foreach (var guid in guids)
                folders.Add(new Entry { guid = guid, hex = hex });

            // Stable order keeps unrelated entries in place in Git.
            folders.Sort((a, b) => string.CompareOrdinal(a.guid, b.guid));
        }

        internal string SaveSwatch(Color color)
        {
            var hex = ColorUtility.ToHtmlStringRGB(color);
            if (!palette.Contains(hex))
                palette.Add(hex);
            return hex;
        }

        internal void RemoveSwatch(string hex) => palette.Remove(hex);
    }
}
