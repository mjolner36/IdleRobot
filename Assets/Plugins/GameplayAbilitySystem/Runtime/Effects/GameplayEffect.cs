using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Attributes;
using UnityEngine;

namespace GameplayAbilitySystem.Effects
{
    public enum GameplayEffectLifetime
    {
        Instant,
        Infinite,
        Duration
    }

    public enum GameplayEffectReapplicationPolicy
    {
        Ignore,
        Replace,
        RefreshDuration
    }

    [CreateAssetMenu(menuName = "Gameplay/Gameplay Effect")]
    public sealed class GameplayEffect : ScriptableObject
    {
        [SerializeField, Tooltip("Describes this effect, including its damage type. Added to source tags when creating an evaluation context; does not grant tags to the target.")]
        private GameplayTagContainer assetTags = new();
        [SerializeField, Tooltip("Tags granted to the target while a Duration or Infinite effect is active.")]
        private GameplayTagContainer grantedTags = new();
        [SerializeField] private GameplayEffectLifetime lifetime;
        [SerializeField] private float durationSeconds = 1f;
        [SerializeField]
        private GameplayEffectModifierDefinition[] modifiers = Array.Empty<GameplayEffectModifierDefinition>();
        [SerializeField, Tooltip("Calculations executed on application. Supported by Instant effects.")]
        private GameplayEffectExecutionCalculation[] executionCalculations = Array.Empty<GameplayEffectExecutionCalculation>();

        [Header("Stacking")]
        [SerializeField, Min(0), Tooltip("Maximum simultaneous instances on one target. 0 uses Reapplication Policy. At the limit, new applications are ignored. Ignored for Instant effects.")]
        private int stackLimit;
        [SerializeField, Tooltip("How to handle another application when Stack Limit is 0.")]
        private GameplayEffectReapplicationPolicy reapplicationPolicy;

        public IReadOnlyGameplayTagContainer AssetTags => assetTags;
        public IReadOnlyGameplayTagContainer GrantedTags => grantedTags;
        public GameplayEffectLifetime Lifetime => lifetime;

        public GameplayEffectSpec CreateSpec(
            IReadOnlyDictionary<GameplayTag, float> setByCaller = null,
            double? durationOverrideSeconds = null,
            IReadOnlyGameplayTagContainer dynamicAssetTags = null)
        {
            double duration = ResolveDuration(durationOverrideSeconds);
            if (!Enum.IsDefined(typeof(GameplayEffectReapplicationPolicy), reapplicationPolicy))
                throw new InvalidOperationException($"'{name}' has an invalid reapplication policy.");

            if (stackLimit < 0)
                throw new InvalidOperationException($"'{name}' requires a nonnegative stack limit.");

            if (lifetime == GameplayEffectLifetime.Instant && !grantedTags.IsEmpty)
                throw new InvalidOperationException($"'{name}' cannot grant persistent tags as an Instant effect.");
            if (modifiers.Length == 0 && executionCalculations.Length == 0 && grantedTags.IsEmpty)
                throw new InvalidOperationException($"'{name}' has no modifiers, executions or granted tags.");
            if (executionCalculations.Length != 0 && lifetime != GameplayEffectLifetime.Instant)
                throw new InvalidOperationException($"'{name}' execution calculations require an Instant effect.");

            foreach (var calculation in executionCalculations)
                if (calculation == null)
                    throw new InvalidOperationException($"'{name}' contains a missing execution calculation.");

            var resolved = modifiers.Length == 0
                ? Array.Empty<GameplayEffectSpec.Modifier>()
                : new GameplayEffectSpec.Modifier[modifiers.Length];
            for (int i = 0; i < resolved.Length; i++)
                resolved[i] = modifiers[i].Resolve(name, i, lifetime, setByCaller);

            var executions = executionCalculations.Length == 0
                ? Array.Empty<GameplayEffectExecutionCalculation>()
                : (GameplayEffectExecutionCalculation[])executionCalculations.Clone();
            return new GameplayEffectSpec(this, lifetime, duration, stackLimit, reapplicationPolicy,
                resolved, executions, setByCaller, dynamicAssetTags);
        }

        private double ResolveDuration(double? durationOverrideSeconds)
        {
            if (!Enum.IsDefined(typeof(GameplayEffectLifetime), lifetime))
                throw new InvalidOperationException($"'{name}' has an invalid lifetime.");

            if (durationOverrideSeconds.HasValue && lifetime != GameplayEffectLifetime.Duration)
                throw new ArgumentException("Only Duration effects can override their duration.", nameof(durationOverrideSeconds));

            if (lifetime != GameplayEffectLifetime.Duration)
                return 0;

            double duration = durationOverrideSeconds ?? durationSeconds;
            if (!double.IsFinite(duration) || duration <= 0)
                throw new InvalidOperationException($"'{name}' requires a finite positive duration.");

            return duration;
        }
    }
}
