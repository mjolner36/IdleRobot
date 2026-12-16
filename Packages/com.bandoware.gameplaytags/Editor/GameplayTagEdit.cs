using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandoWare.GameplayTags.Editor
{
    // A single edit can affect a branch spanning several source files.
    internal sealed class GameplayTagEdit
    {
        private readonly string directory;
        private readonly Dictionary<string, string> original;
        private readonly Dictionary<string, List<string>> sources = new();
        private readonly Dictionary<string, string> redirects = new();
        private readonly HashSet<string> names = new();
        private readonly string[] branch;
        private readonly string defaultFile;

        internal string OldName { get; }
        internal string Comment { get; }
        internal int ChildCount => branch.Length - 1;
        internal int SourceCount => sources.TryGetValue(OldName, out var paths) ? paths.Count : 1;

        internal static GameplayTagEdit Open(GameplayTag tag)
        {
            var readOnly = new List<string>();
            foreach (var registered in GameplayTagManager.GetAllTags())
                if (registered.Definition.GetAllSources().Any(s => s is not FileGameplayTagSource))
                    readOnly.Add(registered.Name);
            return new GameplayTagEdit(tag.Name, FileGameplayTagSource.DirectoryPath, readOnly);
        }

        internal GameplayTagEdit(string oldName, string directory, IEnumerable<string> readOnlyNames)
        {
            this.directory = directory;
            OldName = oldName;
            foreach (string name in readOnlyNames)
            {
                if (InBranch(name, oldName))
                    throw new InvalidOperationException($"'{name}' is defined in code and cannot be edited here.");
                names.UnionWith(GameplayTagUtility.GetHeirarchyNames(name));
            }

            original = Directory.GetFiles(directory, "*.json").OrderBy(p => p, StringComparer.Ordinal)
                .ToDictionary(p => p, File.ReadAllText);
            foreach (var (path, text) in original)
            {
                var root = JObject.Parse(text, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                foreach (var property in root.Properties())
                {
                    string name = property.Name;
                    if (!sources.TryGetValue(name, out var files))
                        sources[name] = files = new List<string>();
                    files.Add(path);
                    names.UnionWith(GameplayTagUtility.GetHeirarchyNames(name));
                    if (property.Value["FormerNames"] is JArray previous)
                        foreach (string alias in previous.Values<string>())
                        {
                            if (redirects.TryGetValue(alias, out string owner) && owner != name)
                                throw new InvalidOperationException($"Conflicting redirects for '{alias}'.");
                            redirects[alias] = name;
                        }
                    if (name == oldName)
                        Comment ??= (string)property.Value["Comment"];
                }
            }

            branch = names.Where(n => InBranch(n, oldName)).ToArray();
            defaultFile = sources.TryGetValue(oldName, out var paths) ? paths[0] :
                sources.FirstOrDefault(p => InBranch(p.Key, oldName)).Value?.First();
            if (defaultFile == null)
                throw new InvalidOperationException($"No editable source found for '{oldName}'.");
        }

        private static bool InBranch(string name, string root) =>
            name == root || name.StartsWith(root + ".", StringComparison.Ordinal);

        internal void Save(string newName, string comment)
        {
            GameplayTagUtility.ValidateName(newName);
            bool rename = newName != OldName;
            if (rename && (InBranch(newName, OldName) || names.Contains(newName)))
                throw new InvalidOperationException($"Cannot move '{OldName}' to '{newName}'. Choose an unused path outside this branch.");

            var changed = new Dictionary<string, JObject>();
            JObject FileFor(string path)
            {
                if (!changed.TryGetValue(path, out var root))
                    changed[path] = root = JObject.Parse(original[path]);
                return root;
            }

            foreach (string current in rename ? branch : new[] { OldName })
            {
                string next = newName + current.Substring(OldName.Length);
                foreach (string prefix in GameplayTagUtility.GetHeirarchyNames(next))
                {
                    if (!redirects.TryGetValue(prefix, out string owner))
                        continue;
                    // A former name may only be reclaimed by the same tag when renaming back.
                    if (!InBranch(prefix, newName) || owner != OldName + prefix.Substring(newName.Length))
                        throw new InvalidOperationException($"'{prefix}' is a former name of '{owner}'.");
                }

                if (sources.TryGetValue(current, out var paths))
                    foreach (string path in paths)
                        UpdateEntry(FileFor(path), current, next, comment);
                else
                    UpdateEntry(FileFor(defaultFile), current, next, comment);
            }

            // Moving the last child must not remove a previously valid, implicit parent.
            if (rename && GameplayTagUtility.TryGetParentName(OldName, out var parent) &&
                !sources.ContainsKey(parent) && !InBranch(newName, parent) &&
                !names.Any(n => n != parent && InBranch(n, parent) && !InBranch(n, OldName)))
                FileFor(defaultFile)[parent] = new JObject();

            Commit(changed);
        }

        private void UpdateEntry(JObject root, string current, string next, string comment)
        {
            var entry = (JObject)root[current] ?? new JObject();
            if (current != next)
            {
                var previous = (JArray)entry["FormerNames"] ?? new JArray();
                entry["FormerNames"] = new JArray(previous.Values<string>().Append(current).Where(n => n != next).Distinct());
                root.Remove(current);
            }
            if (current == OldName && comment != (Comment ?? string.Empty))
            {
                if (string.IsNullOrEmpty(comment))
                    entry.Remove("Comment");
                else
                    entry["Comment"] = comment;
            }
            root[next] = entry;
        }

        private void Commit(Dictionary<string, JObject> changed)
        {
            if (Directory.GetFiles(directory, "*.json").Length != original.Count ||
                original.Any(f => !File.Exists(f.Key) || File.ReadAllText(f.Key) != f.Value))
                throw new IOException("The tag files changed. Reopen the edit form and try again.");

            string suffix = "." + Guid.NewGuid().ToString("N");
            var replaced = new Stack<string>();
            try
            {
                foreach (var (path, data) in changed)
                    File.WriteAllText(path + suffix, data.ToString());
                foreach (string path in changed.Keys)
                {
                    File.Replace(path + suffix, path, path + suffix + ".bak");
                    replaced.Push(path);
                }
            }
            catch
            {
                foreach (string path in replaced)
                    File.Replace(path + suffix + ".bak", path, null);
                throw;
            }
            finally
            {
                foreach (string path in changed.Keys)
                    File.Delete(path + suffix);
            }
            foreach (string path in replaced)
                File.Delete(path + suffix + ".bak");
        }
    }
}
