using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Effects;

namespace GameplayAbilitySystem.Attributes
{
    /// <summary>Permanent values and resource expenditure for one actor, indexed by gameplay tag.</summary>
    public sealed class AttributeSet
    {
        private readonly Dictionary<GameplayTag, AttributeState> attributes = new();
        private readonly Dictionary<GameplayTag, AttributeState> pending = new();
        private readonly IReadOnlyDictionary<GameplayTag, AttributeAggregator> aggregators;

        internal GameplayEffectContext OwnerContext { get; }

        internal AttributeSet(IReadOnlyDictionary<GameplayTag, AttributeAggregator> aggregators,
            IReadOnlyGameplayTagContainer ownedTags)
        {
            this.aggregators = aggregators;
            OwnerContext = GameplayEffectContext.ForOwner(ownedTags);
        }

        public bool TryGetValue(GameplayTag tag, out float value, GameplayEffectContext context = null)
        {
            var state = GetState(tag);
            var active = GetAggregator(tag);
            value = state.Evaluate(active, context ?? OwnerContext);
            return state.HasPermanent || active != null;
        }

        /// <summary>Evaluate a temporary base, e.g. one damage component, without changing the stored value.</summary>
        public float EvaluateWithBaseValue(GameplayTag tag, float baseValue, GameplayEffectContext context = null)
        {
            if (!tag.IsValid || tag.IsNone)
                throw new ArgumentException("A valid attribute tag is required.", nameof(tag));
            if (!float.IsFinite(baseValue))
                throw new ArgumentOutOfRangeException(nameof(baseValue));

            return GetState(tag).Evaluate(GetAggregator(tag), context ?? OwnerContext, baseValue);
        }

        private AttributeAggregator GetAggregator(GameplayTag tag) =>
            aggregators.TryGetValue(tag, out var aggregator) ? aggregator : null;

        // Later executions in the same hit must see earlier, uncommitted changes.
        private AttributeState GetState(GameplayTag tag)
        {
            if (pending.Count == 0 || !pending.TryGetValue(tag, out var state))
                attributes.TryGetValue(tag, out state);
            return state;
        }

        internal void AddPermanent(in GameplayEffectSpec.Modifier modifier)
        {
            var state = GetState(modifier.Attribute);
            state.AddPermanent(modifier);
            pending[modifier.Attribute] = state;
        }

        internal float Spend(GameplayTag resource, float amount)
        {
            if (amount <= 0)
                return 0;

            var state = GetState(resource);
            float taken = state.Spend(GetAggregator(resource), amount, OwnerContext);
            if (taken > 0)
                pending[resource] = state;
            return taken;
        }

        // Defer clamping until all modifiers of a replacement or expiry batch have changed.
        internal void StageRecalculation(GameplayTag tag)
        {
            if (!pending.ContainsKey(tag) && attributes.TryGetValue(tag, out var state))
                pending[tag] = state;
        }

        internal void Commit()
        {
            foreach (var entry in pending)
            {
                var tag = entry.Key;
                var state = entry.Value;
                var active = GetAggregator(tag);
                if (!state.HasPermanent && active == null)
                {
                    attributes.Remove(tag);
                    continue;
                }

                state.ClampSpent(active, OwnerContext);
                attributes[tag] = state;
            }
            pending.Clear();
        }

        internal void ValidatePending()
        {
            foreach (var (tag, state) in pending)
                state.Evaluate(GetAggregator(tag), OwnerContext);
        }

        internal void DiscardPending() => pending.Clear();
    }
}
