using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Effects;
using UnityEngine;

namespace GameplayAbilitySystem.Abilities
{
    /// <summary>Shared definition. Keep state specific to a grant or activation off the asset.</summary>
    public abstract class GameplayAbility : ScriptableObject
    {
        [SerializeField, GameplayTagFilter("Ability")] private GameplayTag abilityTag;

        [Header("Commit")]
        [SerializeField, Tooltip("Instant effect with negative Flat costs. Paid by the owner once on commit.")]
        private GameplayEffect costEffect;
        [SerializeField, Tooltip("Duration effect. Its Granted Tags identify the shared cooldown.")]
        private GameplayEffect cooldownEffect;

        [Header("Activation")]
        [SerializeField] private GameplayTagContainer activationRequiredTags = new();
        [SerializeField] private GameplayTagContainer activationBlockedTags = new();
        [SerializeField] private GameplayTagContainer targetRequiredTags = new();
        [SerializeField] private GameplayTagContainer targetBlockedTags = new();
        [SerializeField, Tooltip("Granted to the owner for the lifetime of this activation.")]
        private GameplayTagContainer activationOwnedTags = new();
        [SerializeField, Tooltip("Prevent other matching abilities on this owner from starting while active.")]
        private GameplayTagContainer blockAbilitiesWithTag = new();
        [SerializeField, Tooltip("Interrupt matching abilities on this owner when activation starts.")]
        private GameplayTagContainer cancelAbilitiesWithTag = new();

        public GameplayTag AbilityTag => abilityTag;
        public GameplayEffect CostEffect => costEffect;
        public GameplayEffect CooldownEffect => cooldownEffect;
        internal IReadOnlyGameplayTagContainer ActivationOwnedTags => activationOwnedTags;
        internal IReadOnlyGameplayTagContainer BlockAbilitiesWithTag => blockAbilitiesWithTag;
        internal IReadOnlyGameplayTagContainer CancelAbilitiesWithTag => cancelAbilitiesWithTag;

        protected internal virtual AbilitySystemComponent ResolveTarget(AbilitySystemComponent owner, AbilitySystemComponent target) => target;

        protected internal GameplayEffectSpec CreateTaggedSpec(GameplayEffect effect,
            IReadOnlyDictionary<GameplayTag, float> setByCaller)
        {
            using var lease = GameplayTagContainerPool.Get(out var tags);
            if (abilityTag.IsValid && !abilityTag.IsNone)
                tags.AddTag(abilityTag);
            return effect.CreateSpec(setByCaller, dynamicAssetTags: tags);
        }

        internal bool MeetsTagRequirements(AbilitySystemComponent owner, AbilitySystemComponent target,
            GameplayAbilityActivation activation)
        {
            return owner.MeetsRequirements(activationRequiredTags, activationBlockedTags, activation)
                && (target == null ? targetRequiredTags.IsEmpty
                    : target.MeetsRequirements(targetRequiredTags, targetBlockedTags, activation));
        }

        internal bool MatchesAny(IReadOnlyGameplayTagContainer tags)
        {
            if (tags.IsEmpty || !abilityTag.IsValid || abilityTag.IsNone)
                return false;

            foreach (var tag in abilityTag.HierarchyTags)
                if (tags.HasTagExact(tag))
                    return true;
            return false;
        }

        protected internal virtual bool CanActivateAbility(GameplayAbilitySpec spec, AbilitySystemComponent target)
        {
            return true;
        }

        /// <summary>Complete immediately or retain this activation for an animation event or other callback.</summary>
        protected internal abstract void ActivateAbility(GameplayAbilityActivation activation);

        /// <summary>Build the optional completion effect without applying it. The ASC handles payment and delivery.</summary>
        protected internal virtual GameplayEffectSpec CreateCompletionEffect(GameplayAbilityActivation activation) => null;

        /// <summary>Called once on completion or cancellation. Use wasCancelled to skip pending work.</summary>
        protected internal virtual void EndAbility(GameplayAbilityActivation activation, bool wasCancelled)
        {
        }
    }
}
