using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Effects;

namespace GameplayAbilitySystem.Attributes
{
    /// <summary>Active modifiers for one tag, in application order for equal-layer overrides.</summary>
    internal sealed class AttributeAggregator
    {
        private readonly IReadOnlyGameplayTagContainer ownedTags;
        private readonly List<(ActiveGameplayEffectHandle Handle, GameplayEffectSpec.Modifier Modifier)> modifiers = new();

        internal AttributeAggregator(IReadOnlyGameplayTagContainer ownedTags)
        {
            this.ownedTags = ownedTags;
        }

        internal bool IsEmpty => modifiers.Count == 0;

        internal void Add(ActiveGameplayEffectHandle handle, in GameplayEffectSpec.Modifier modifier)
        {
            modifiers.Add((handle, modifier));
        }

        internal void Remove(ActiveGameplayEffectHandle handle)
        {
            for (int i = modifiers.Count - 1; i >= 0; i--)
                if (modifiers[i].Handle == handle)
                    modifiers.RemoveAt(i);
        }

        internal void Accumulate(ref AttributeModifierTotals totals, GameplayEffectContext context)
        {
            foreach (var entry in modifiers)
                if (entry.Modifier.Matches(context, ownedTags))
                    totals.Add(entry.Modifier);
        }
    }
}
