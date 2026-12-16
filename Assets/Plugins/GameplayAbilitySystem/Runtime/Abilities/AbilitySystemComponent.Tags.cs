using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Effects;

namespace GameplayAbilitySystem.Abilities
{
    public sealed partial class AbilitySystemComponent
    {
        private readonly GameplayTagCountContainer ownedTags = new();
        private readonly Dictionary<GameplayTag, int> looseTags = new();

        public IReadOnlyGameplayTagCountContainer OwnedTags => ownedTags;

        public bool HasMatchingGameplayTag(GameplayTag tag) => GetGameplayTagCount(tag) > 0;

        public int GetGameplayTagCount(GameplayTag tag) =>
            tag.IsValid && !tag.IsNone ? ownedTags.GetTagCount(tag) : 0;

        public void AddLooseGameplayTag(GameplayTag tag)
        {
            if (!tag.IsValid || tag.IsNone)
                throw new ArgumentException("A registered gameplay tag is required.", nameof(tag));

            looseTags.TryGetValue(tag, out int count);
            looseTags[tag] = count + 1;
            ownedTags.AddTag(tag);
        }

        public bool RemoveLooseGameplayTag(GameplayTag tag)
        {
            if (!tag.IsValid || tag.IsNone || !looseTags.TryGetValue(tag, out int count))
                return false;

            if (count == 1)
                looseTags.Remove(tag);
            else
                looseTags[tag] = count - 1;
            ownedTags.RemoveTag(tag);
            return true;
        }

        internal bool MeetsRequirements(GameplayTagContainer required, GameplayTagContainer blocked,
            GameplayAbilityActivation activation)
        {
            if (!ownedTags.HasAll(required))
                return false;
            if (activation == null || activation.Owner != this || activation.GrantedTags == null)
                return !ownedTags.HasAny(blocked);

            // A cast may itself grant a blocking tag, e.g. State.Casting. Only ignore its own contribution.
            foreach (var tag in blocked.GetExplicitTags())
            {
                int count = ownedTags.GetTagCount(tag);
                foreach (var granted in activation.GrantedTags.GetExplicitTags())
                    if (granted == tag || granted.IsChildOf(tag))
                        count--;
                if (count > 0)
                    return false;
            }
            return true;
        }

        internal void BeginActivation(GameplayAbilityActivation activation)
        {
            if (activation.GrantedTags != null)
                ownedTags.AddTags(activation.GrantedTags);

            var cancel = activation.Spec.Ability.CancelAbilitiesWithTag;
            if (!cancel.IsEmpty)
                CancelAbilities(cancel, activation);
        }

        internal void EndActivation(GameplayAbilityActivation activation)
        {
            if (activation.GrantedTags != null)
                ownedTags.RemoveTags(activation.GrantedTags);
        }

        internal bool IsBlockedByActiveAbility(GameplayAbility candidate)
        {
            foreach (var spec in abilities.Values)
                if (spec.IsActive && spec.Ability != null && candidate.MatchesAny(spec.Ability.BlockAbilitiesWithTag))
                    return true;
            return false;
        }

        public bool IsAbilityOnCooldown(GameplayAbilitySpecHandle handle)
        {
            var cooldown = FindAbilitySpecFromHandle(handle)?.Ability?.CooldownEffect;
            return cooldown != null && ownedTags.HasAny(cooldown.GrantedTags);
        }

        public double GetCooldownTimeRemaining(GameplayAbilitySpecHandle handle)
        {
            var cooldown = FindAbilitySpecFromHandle(handle)?.Ability?.CooldownEffect;
            return cooldown == null ? 0d : activeEffects.GetRemainingSecondsForTags(cooldown.GrantedTags);
        }

        internal bool CheckOrCommitAbility(GameplayAbilitySpec spec, AbilitySystemComponent target,
            IReadOnlyDictionary<GameplayTag, float> setByCaller, GameplayAbilityActivation activation = null,
            GameplayEffectSpec effect = null)
        {
            var ability = spec.Ability;
            if (!ability.MeetsTagRequirements(this, target, activation) || IsAbilityOnCooldown(spec.Handle))
                return false;

            var cooldown = ability.CooldownEffect;
            if (cooldown != null && (cooldown.Lifetime != GameplayEffectLifetime.Duration || cooldown.GrantedTags.IsEmpty))
                throw new InvalidOperationException($"Cooldown '{cooldown.name}' requires Duration and at least one granted tag.");

            var cost = ability.CostEffect != null ? ability.CreateTaggedSpec(ability.CostEffect, setByCaller) : null;
            if (activation == null)
                return cost == null || activeEffects.CanPayCost(cost);

            // Resolve the whole cooldown before changing any resource.
            var timer = cooldown != null ? cooldown.CreateSpec(setByCaller) : null;
            if (cost != null)
            {
                if (!activeEffects.TryPayCost(cost, effect != null ? target?.activeEffects : null, effect))
                    return false;
            }
            else if (effect != null)
                ApplyGameplayEffectSpecToTarget(effect, target);

            if (timer != null)
                ApplyGameplayEffectSpecToSelf(timer);
            return true;
        }
    }
}
