using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Attributes;
using UnityEngine;

namespace GameplayAbilitySystem.Effects
{
    /// <summary>Shared logic for an Instant effect. Keep per-application state in Execute.</summary>
    public abstract class GameplayEffectExecutionCalculation : ScriptableObject
    {
        protected internal abstract void Execute(in GameplayEffectExecution execution);
    }

    /// <summary>Access to the current execution. Only the container can commit or discard pending changes.</summary>
    public readonly ref struct GameplayEffectExecution
    {
        public AttributeSet Source { get; }
        public AttributeSet Target { get; }
        public GameplayEffectContext Context { get; }
        public IReadOnlyDictionary<GameplayTag, float> SetByCaller { get; }

        internal GameplayEffectExecution(GameplayEffectSpec spec, AttributeSet source, AttributeSet target,
            GameplayEffectContext context)
        {
            Source = source;
            Target = target;
            Context = context;
            SetByCaller = spec.SetByCaller;
        }

        /// <summary>Stage a resource cost on the target and return the amount actually spent.</summary>
        public float Spend(GameplayTag resource, float amount)
        {
            if (!resource.IsValid || resource.IsNone)
                throw new ArgumentException("A registered resource tag is required.", nameof(resource));
            if (!float.IsFinite(amount) || amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            return Target.Spend(resource, amount);
        }

        /// <summary>Borrow the supplied tag buffer for evaluations during this execution. Do not retain the context.</summary>
        public GameplayEffectContext WithSourceTags(GameplayTagContainer tags) =>
            new(Context, tags ?? throw new ArgumentNullException(nameof(tags)));
    }
}
