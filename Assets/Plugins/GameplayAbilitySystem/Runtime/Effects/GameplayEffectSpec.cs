using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Attributes;

namespace GameplayAbilitySystem.Effects
{
    /// <summary>One use of a GameplayEffect. Magnitudes, conditions, input tags and parameters are snapshots.</summary>
    public sealed class GameplayEffectSpec
    {
        internal readonly struct Modifier
        {
            internal readonly GameplayTag Attribute;
            internal readonly AttributeOperation Operation;
            internal readonly float Magnitude;
            internal readonly int Layer;
            private readonly GameplayTagRequirements source;
            private readonly GameplayTagRequirements target;

            internal Modifier(in GameplayEffectModifierDefinition definition, float magnitude)
            {
                Attribute = definition.attribute;
                Operation = definition.operation;
                Magnitude = magnitude;
                Layer = definition.layer;
                source = Snapshot(definition.sourceTagRequirements);
                target = Snapshot(definition.targetTagRequirements);
            }

            internal bool Matches(GameplayEffectContext context) =>
                Matches(context.SourceTags, source) && Matches(context.TargetTags, target);

            private static bool Matches(IReadOnlyGameplayTagContainer tags, GameplayTagRequirements requirements) =>
                requirements.IsEmpty || (tags.HasAll(requirements.RequiredTags) && !tags.HasAny(requirements.ForbiddenTags));

            private static GameplayTagRequirements Snapshot(GameplayTagRequirements requirements) =>
                requirements.IsEmpty ? default : new GameplayTagRequirements(
                    GameplayEffectContext.SnapshotTags(requirements.ForbiddenTags),
                    GameplayEffectContext.SnapshotTags(requirements.RequiredTags));
        }

        private bool applied;
        internal GameplayEffect Definition { get; }
        internal GameplayEffectLifetime Lifetime { get; }
        internal readonly Modifier[] Modifiers;
        internal readonly GameplayEffectExecutionCalculation[] Executions;
        internal readonly Dictionary<GameplayTag, float> SetByCaller;

        public double DurationSeconds { get; }
        public GameplayEffectReapplicationPolicy ReapplicationPolicy { get; }
        public int StackLimit { get; }
        public IReadOnlyGameplayTagContainer AssetTags { get; }
        public IReadOnlyGameplayTagContainer GrantedTags { get; }

        internal GameplayEffectSpec(
            GameplayEffect definition, GameplayEffectLifetime lifetime, double durationSeconds,
            int stackLimit, GameplayEffectReapplicationPolicy policy, Modifier[] modifiers,
            GameplayEffectExecutionCalculation[] executions, IReadOnlyDictionary<GameplayTag, float> parameters,
            IReadOnlyGameplayTagContainer dynamicAssetTags)
        {
            Definition = definition;
            Lifetime = lifetime;
            DurationSeconds = durationSeconds;
            StackLimit = stackLimit;
            ReapplicationPolicy = policy;
            Modifiers = modifiers;
            Executions = executions;

            var tags = GameplayEffectContext.SnapshotTags(definition.AssetTags);
            if (dynamicAssetTags != null)
                tags.AddTags(dynamicAssetTags);
            AssetTags = tags;
            GrantedTags = GameplayEffectContext.SnapshotTags(definition.GrantedTags);

            if (executions.Length > 0)
                SetByCaller = new Dictionary<GameplayTag, float>(parameters?.Count ?? 0);
            if (parameters == null)
                return;

            foreach (var entry in parameters)
            {
                if (!entry.Key.IsValid || entry.Key.IsNone || !float.IsFinite(entry.Value))
                    throw new ArgumentException("SetByCaller requires valid tags and finite values.", nameof(parameters));

                // Ordinary modifiers have already resolved their numbers.
                SetByCaller?.Add(entry.Key, entry.Value);
            }
        }

        public GameplayEffectContext CreateEvaluationContext(GameplayEffectContext context = null)
        {
            context ??= GameplayEffectContext.Empty;
            if (AssetTags.IsEmpty)
                return context;

            var combined = new GameplayTagContainer(context.SourceTags);
            combined.AddTags(AssetTags);
            return new GameplayEffectContext(context, combined);
        }

        internal void MarkApplied()
        {
            if (applied)
                throw new InvalidOperationException("Create a new spec for each application.");
            applied = true;
        }
    }
}
