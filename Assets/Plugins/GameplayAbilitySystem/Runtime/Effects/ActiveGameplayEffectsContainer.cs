using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Attributes;

namespace GameplayAbilitySystem.Effects
{
    /// <summary>One actor's effect applications, timers and per-tag modifier aggregators.</summary>
    public sealed class ActiveGameplayEffectsContainer
    {
        /// <summary>One live application, including its current timer after any duration refresh.</summary>
        public sealed class ActiveEffect
        {
            internal readonly GameplayEffectSpec Spec;

            public ActiveGameplayEffectHandle Handle { get; }
            public GameplayEffect Definition => Spec.Definition;
            public GameplayEffectLifetime Lifetime => Spec.Lifetime;
            public IReadOnlyGameplayTagContainer GrantedTags => Spec.GrantedTags;
            public double DurationSeconds { get; private set; }
            public double RemainingSeconds { get; internal set; }

            internal ActiveEffect(ActiveGameplayEffectHandle handle, GameplayEffectSpec spec)
            {
                Handle = handle;
                Spec = spec;
                ResetTimer(Lifetime == GameplayEffectLifetime.Infinite ? double.PositiveInfinity : spec.DurationSeconds);
            }

            internal void ResetTimer(double seconds)
            {
                DurationSeconds = seconds;
                RemainingSeconds = seconds;
            }
        }

        private readonly Dictionary<ActiveGameplayEffectHandle, ActiveEffect> effects = new();
        private readonly Dictionary<GameplayTag, AttributeAggregator> aggregators = new();
        private readonly List<ActiveGameplayEffectHandle> matches = new();
        private readonly GameplayTagCountContainer ownedTags;

        public AttributeSet Attributes { get; }
        public IReadOnlyGameplayTagCountContainer OwnedTags => ownedTags;
        public IReadOnlyCollection<ActiveEffect> Effects => effects.Values;

        public ActiveGameplayEffectsContainer(GameplayTagCountContainer ownedTags = null)
        {
            this.ownedTags = ownedTags ?? new GameplayTagCountContainer();
            Attributes = new AttributeSet(aggregators, this.ownedTags);
        }

        public ActiveGameplayEffectHandle ApplyEffect(
            GameplayEffectSpec spec, AttributeSet source = null, GameplayEffectContext context = null)
        {
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            spec.MarkApplied();
            if (spec.Lifetime == GameplayEffectLifetime.Instant)
            {
                context = GameplayEffectContext.Capture(context, source?.OwnerContext.SourceTags, ownedTags);
                ExecuteInstant(spec, source, spec.CreateEvaluationContext(context));
                return default;
            }

            if (TryReapply(spec, out var handle))
                return handle;

            handle = new ActiveGameplayEffectHandle(Guid.NewGuid());
            effects.Add(handle, new ActiveEffect(handle, spec));
            if (!spec.GrantedTags.IsEmpty)
                ownedTags.AddTags(spec.GrantedTags);
            foreach (var modifier in spec.Modifiers)
            {
                var tag = modifier.Attribute;
                if (!aggregators.TryGetValue(tag, out var aggregator))
                {
                    aggregator = new AttributeAggregator(ownedTags);
                    aggregators.Add(tag, aggregator);
                }
                aggregator.Add(handle, modifier);
                Attributes.StageRecalculation(tag);
            }

            Attributes.Commit();
            return handle;
        }

        private void ExecuteInstant(GameplayEffectSpec spec, AttributeSet source, GameplayEffectContext context)
        {
            try
            {
                foreach (var modifier in spec.Modifiers)
                    if (modifier.Matches(context, ownedTags))
                        Attributes.AddPermanent(modifier);

                var execution = new GameplayEffectExecution(spec, source, Attributes, context);
                foreach (var calculation in spec.Executions)
                    calculation.Execute(in execution);

                Attributes.ValidatePending();
            }
            catch
            {
                Attributes.DiscardPending();
                throw;
            }

            Attributes.Commit();
        }

        public bool CanPayCost(GameplayEffectSpec cost) => ApplyCost(cost, false, null, null);

        /// <summary>Stage the price, execute the optional effect and only then commit the owner's expenditure.</summary>
        public bool TryPayCost(GameplayEffectSpec cost, ActiveGameplayEffectsContainer target = null,
            GameplayEffectSpec effect = null) => ApplyCost(cost, true, target, effect);

        // Spend from the evaluated resource. A negative permanent Flat would scale the price with Increased/More.
        private bool ApplyCost(GameplayEffectSpec cost, bool commit, ActiveGameplayEffectsContainer target,
            GameplayEffectSpec effect)
        {
            if (cost == null)
                throw new ArgumentNullException(nameof(cost));
            if (effect != null && target == null)
                throw new ArgumentNullException(nameof(target));
            if (cost.Lifetime != GameplayEffectLifetime.Instant || cost.Executions.Length > 0 || cost.Modifiers.Length == 0)
                throw new InvalidOperationException($"Cost '{cost.Definition.name}' requires Instant modifiers without executions.");

            var context = cost.CreateEvaluationContext(Attributes.OwnerContext);
            try
            {
                foreach (var modifier in cost.Modifiers)
                {
                    if (modifier.Operation != AttributeOperation.Flat || modifier.Magnitude >= 0)
                        throw new InvalidOperationException($"Cost '{cost.Definition.name}' requires negative Flat modifiers.");

                    float price = -modifier.Magnitude;
                    if (modifier.Matches(context, ownedTags) && Attributes.Spend(modifier.Attribute, price) < price)
                        return false;
                }

                if (commit)
                {
                    cost.MarkApplied();
                    Attributes.ValidatePending();
                    // Self effects share the pending values and commit them as part of their own application.
                    if (effect != null)
                        target.ApplyEffect(effect, Attributes);
                    Attributes.Commit();
                }
                return true;
            }
            finally
            {
                Attributes.DiscardPending();
            }
        }

        private bool TryReapply(GameplayEffectSpec spec, out ActiveGameplayEffectHandle handle)
        {
            matches.Clear();
            foreach (var (key, effect) in effects)
                if (ReferenceEquals(effect.Definition, spec.Definition))
                    matches.Add(key);

            handle = matches.Count == 0 ? default : matches[0];
            if (spec.StackLimit > 0)
                return matches.Count >= spec.StackLimit;
            if (matches.Count == 0)
                return false;

            switch (spec.ReapplicationPolicy)
            {
                case GameplayEffectReapplicationPolicy.Ignore:
                    return true;
                case GameplayEffectReapplicationPolicy.Replace:
                    // Commit once, after the replacement is present, to preserve spent life.
                    foreach (var existing in matches)
                        StageRemoval(existing);
                    return false;
                case GameplayEffectReapplicationPolicy.RefreshDuration:
                    foreach (var existing in matches)
                    {
                        var effect = effects[existing];
                        if (effect.Lifetime == GameplayEffectLifetime.Duration)
                            effect.ResetTimer(spec.DurationSeconds);
                    }
                    return true;
                default:
                    throw new InvalidOperationException("Unsupported reapplication policy.");
            }
        }

        public bool IsEffectActive(ActiveGameplayEffectHandle handle) => effects.ContainsKey(handle);

        /// <summary>Zero for an inactive handle, positive infinity for an infinite effect.</summary>
        public double GetRemainingSeconds(ActiveGameplayEffectHandle handle) =>
            effects.TryGetValue(handle, out var effect) ? effect.RemainingSeconds : 0d;

        public double GetRemainingSecondsForTags(IReadOnlyGameplayTagContainer tags)
        {
            double remaining = 0;
            foreach (var effect in effects.Values)
                if (effect.GrantedTags.HasAny(tags))
                    remaining = Math.Max(remaining, effect.RemainingSeconds);
            return remaining;
        }

        public bool RemoveEffect(ActiveGameplayEffectHandle handle)
        {
            if (!StageRemoval(handle))
                return false;

            Attributes.Commit();
            return true;
        }

        private bool StageRemoval(ActiveGameplayEffectHandle handle)
        {
            if (!effects.Remove(handle, out var effect))
                return false;

            if (!effect.GrantedTags.IsEmpty)
                ownedTags.RemoveTags(effect.GrantedTags);

            foreach (var modifier in effect.Spec.Modifiers)
            {
                var tag = modifier.Attribute;
                // One application can modify the same attribute more than once.
                if (!aggregators.TryGetValue(tag, out var aggregator))
                    continue;

                aggregator.Remove(handle);
                if (aggregator.IsEmpty)
                    aggregators.Remove(tag);
                Attributes.StageRecalculation(tag);
            }
            return true;
        }

        public void AdvanceTime(double deltaSeconds)
        {
            if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (effects.Count == 0 || deltaSeconds == 0)
                return;

            matches.Clear();
            foreach (var (handle, effect) in effects)
            {
                if (effect.Lifetime != GameplayEffectLifetime.Duration)
                    continue;

                effect.RemainingSeconds -= deltaSeconds;
                if (effect.RemainingSeconds <= 0)
                    matches.Add(handle);
            }

            foreach (var handle in matches)
                StageRemoval(handle);
            if (matches.Count > 0)
                Attributes.Commit();
        }
    }
}
