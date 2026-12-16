using System;

namespace BandoWare.GameplayTags
{
    /// <summary>Limits the tag picker to a root tag and its descendants.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class GameplayTagFilterAttribute : Attribute
    {
        public string RootTag { get; }

        public GameplayTagFilterAttribute(string rootTag)
        {
            RootTag = rootTag;
        }
    }
}
