using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace BandoWare.GameplayTags
{
   internal class BuildGameplayTagSource : IGameplayTagSource
   {
      public string Name => "Build";

      public void RegisterTags(GameplayTagRegistrationContext context)
      {
         try
         {
            using FileStream file = File.OpenRead(Path.Combine(Application.streamingAssetsPath, "GameplayTags"));
            using BinaryReader reader = new(file);

            Read(reader, context);
         }
         catch (Exception e)
         {
            Debug.LogError($"Failed to load gameplay tags from StreamingAssets: {e.Message}");
         }
      }

      // Existing files contain just leaf names. An empty string introduces a former/current pair.
      internal void Read(BinaryReader reader, GameplayTagRegistrationContext context)
      {
         while (reader.BaseStream.Position < reader.BaseStream.Length)
         {
            string name = reader.ReadString();
            if (name.Length == 0)
               context.RegisterRedirect(reader.ReadString(), reader.ReadString());
            else
               context.RegisterTag(name, string.Empty, GameplayTagFlags.None, this);
         }
      }

#if UNITY_EDITOR
      internal static void Write(BinaryWriter writer, Dictionary<string, GameplayTagDefinition> names)
      {
         foreach (var (name, definition) in names)
         {
            if (name != definition.TagName)
            {
               writer.Write(string.Empty);
               writer.Write(name);
               writer.Write(definition.TagName);
            }
            else if (definition.RuntimeIndex > 0 && definition.Children.Length == 0)
               writer.Write(name);
         }
      }
#endif
   }
}
