using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Attributes;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("GameplayAbilitySystem.Editor")]

namespace GameplayAbilitySystem.Effects
{
    [Serializable]
    public struct GameplayEffectModifierDefinition
    {
        [SerializeField, GameplayTagFilter("Attribute")] internal GameplayTag attribute;
        [SerializeField] internal AttributeOperation operation;
        [SerializeField] internal bool useSetByCaller;
        [SerializeField, Tooltip("For Increased and More, 0.2 means +20%. DivideAdditive adds 0.2 to the divisor.")]
        internal float magnitude;
        [SerializeField, Tooltip("Only used by Override. Higher layers win.")]
        internal int layer;
        [SerializeField, Tooltip("Tags required or forbidden on the source during attribute evaluation.")]
        internal GameplayTagRequirements sourceTagRequirements;
        [SerializeField, Tooltip("Tags required or forbidden on the target during attribute evaluation.")]
        internal GameplayTagRequirements targetTagRequirements;

        public GameplayEffectModifierDefinition(GameplayTag attribute, AttributeOperation operation, float magnitude,
            GameplayTagRequirements sourceTagRequirements = default, GameplayTagRequirements targetTagRequirements = default)
        {
            this = default;
            this.attribute = attribute;
            this.operation = operation;
            this.magnitude = magnitude;
            this.sourceTagRequirements = GameplayEffectContext.SnapshotRequirements(sourceTagRequirements);
            this.targetTagRequirements = GameplayEffectContext.SnapshotRequirements(targetTagRequirements);
        }

        internal GameplayEffectSpec.Modifier Resolve(
            string effectName, int index, GameplayEffectLifetime lifetime,
            IReadOnlyDictionary<GameplayTag, float> setByCaller, GameplayTag requiredOwnerTag = default)
        {
            if (!attribute.IsValid || attribute.IsNone)
                throw new InvalidOperationException($"'{effectName}' modifier {index} requires a valid attribute tag.");

            if (!Enum.IsDefined(typeof(AttributeOperation), operation))
                throw new InvalidOperationException($"'{effectName}' modifier {index} has an invalid operation.");

            if (lifetime == GameplayEffectLifetime.Instant && operation == AttributeOperation.Override)
                throw new InvalidOperationException($"'{effectName}' modifier {index} cannot use Override on an Instant effect.");

            float value = magnitude;
            if (useSetByCaller && (setByCaller == null || !setByCaller.TryGetValue(attribute, out value)))
                throw new ArgumentException($"'{effectName}' requires a SetByCaller value for attribute '{attribute}'.", nameof(setByCaller));

            if (!float.IsFinite(value))
                throw new InvalidOperationException($"'{effectName}' modifier {index} requires a finite magnitude.");

            return new GameplayEffectSpec.Modifier(this, value, requiredOwnerTag);
        }
    }
}
