using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace FolderColors.Tests
{
    public sealed class FolderColorSettingsTests
    {
        private FolderColorSettings settings;
        private static Color32 Coral => new(255, 117, 102, 255);

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<FolderColorSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void PluginCanFindSharedSettingsByGuid()
        {
            var path = AssetDatabase.GUIDToAssetPath(FolderColorProject.SettingsGuid);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<FolderColorSettings>(path));
        }

        [Test]
        public void ChangingAndResettingOneFolderPreservesOtherFoldersAndSavedColors()
        {
            settings.SetColor(new HashSet<string> { "a", "b" }, Coral);
            Assert.IsTrue(settings.TryGetColor("a", out _));
            settings.SetColor(new HashSet<string> { "a" }, Color.blue);
            Assert.IsTrue(settings.TryGetColor("a", out var blue));
            Assert.AreEqual(Color.blue, blue);

            settings.SetColor(new HashSet<string> { "a" }, null);
            Assert.IsFalse(settings.TryGetColor("a", out _));
            Assert.IsTrue(settings.TryGetColor("b", out var other));
            Assert.AreEqual(Coral, (Color32)other);
            CollectionAssert.AreEqual(new[] { "FF7566", "0000FF" }, settings.Palette);
        }

        [Test]
        public void SwatchesAreUniqueAndRemovingOneLeavesFolderColorIntact()
        {
            settings.SaveSwatch(Coral);
            settings.SetColor(new HashSet<string> { "a" }, Coral);
            Assert.AreEqual(1, settings.Palette.Count);
            settings.RemoveSwatch("FF7566");
            Assert.IsEmpty(settings.Palette);
            Assert.IsTrue(settings.TryGetColor("a", out var color));
            Assert.AreEqual(Coral, (Color32)color);
        }

        [Test]
        public void TextAssetRoundTripPreservesGuidAndPalette()
        {
            var guid = AssetDatabase.AssetPathToGUID(Path.GetDirectoryName(
                AssetDatabase.GUIDToAssetPath(FolderColorProject.SettingsGuid)).Replace('\\', '/'));
            Assert.IsNotEmpty(guid);
            settings.SetColor(new HashSet<string> { guid }, Coral);
            var path = FileUtil.GetUniqueTempPathInProject();
            FolderColorSettings loaded = null;
            try
            {
                InternalEditorUtility.SaveToSerializedFileAndForget(new Object[] { settings }, path, true);
                loaded = (FolderColorSettings)InternalEditorUtility.LoadSerializedFileAndForget(path)[0];
                Assert.IsTrue(loaded.TryGetColor(guid, out var color));
                Assert.AreEqual(Coral, (Color32)color);
                CollectionAssert.AreEqual(settings.Palette, loaded.Palette);
            }
            finally
            {
                Object.DestroyImmediate(loaded);
                File.Delete(path);
            }
        }
    }
}
