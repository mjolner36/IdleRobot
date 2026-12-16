using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using GameplayAbilitySystem.Effects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Idle.Gameplay.Inventory
{
    internal static class AffixEffectBuilder
    {
        internal struct Effect
        {
            internal GameplayEffect Definition;
            internal ActiveGameplayEffectHandle Handle;
        }

        // Implicits and rolled affixes share an effect when they have the same owner condition.
        internal static bool TryBuild(ItemDefinition item, out Effect[] effects)
        {
            effects = Array.Empty<Effect>();
            var groups = new Dictionary<GameplayTag, List<GameplayEffectModifierDefinition>>();
            if (!Collect(item.Implicits) || !Collect(item.Affixes))
                return false;

            effects = new Effect[groups.Count];
            int index = 0;
            try
            {
                foreach (var (condition, modifiers) in groups)
                {
                    string name = condition.IsNone ? item.name : $"{item.name} ({condition})";
                    effects[index++].Definition = GameplayEffect.CreateRuntimeInfinite(name, modifiers, condition);
                }
            }
            catch
            {
                Release(null, effects);
                throw;
            }

            return true;

            bool Collect(IReadOnlyList<ItemAffix> affixes)
            {
                foreach (var affix in affixes)
                {
                    if (affix.IsEmpty)
                        continue;
                    if (!affix.TryCreateModifier(out var modifier))
                        return false;

                    var condition = affix.ConditionTag.IsNone ? GameplayTag.None : affix.ConditionTag;
                    if (!groups.TryGetValue(condition, out var group))
                    {
                        group = new List<GameplayEffectModifierDefinition>();
                        groups.Add(condition, group);
                    }
                    group.Add(modifier);
                }
                return true;
            }
        }

        internal static void Apply(AbilitySystemComponent asc, Effect[] effects)
        {
            for (int i = 0; i < effects.Length; i++)
                effects[i].Handle = asc.ApplyGameplayEffectToSelf(effects[i].Definition);
        }

        internal static void Release(AbilitySystemComponent asc, Effect[] effects)
        {
            foreach (var effect in effects)
            {
                if (asc != null && effect.Handle.IsValid)
                    asc.RemoveActiveGameplayEffect(effect.Handle);

                if (effect.Definition == null)
                    continue;
                if (Application.isPlaying)
                    Object.Destroy(effect.Definition);
                else
                    Object.DestroyImmediate(effect.Definition);
            }
        }
    }
}
