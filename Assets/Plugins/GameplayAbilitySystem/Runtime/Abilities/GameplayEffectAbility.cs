using GameplayAbilitySystem.Effects;
using UnityEngine;

namespace GameplayAbilitySystem.Abilities
{
    [CreateAssetMenu(menuName = "Gameplay/Gameplay Ability", fileName = "GA_NewAbility")]
    public sealed class GameplayEffectAbility : GameplayAbility
    {
        [Header("Effect")]
        [SerializeField] private GameplayEffect effect;
        [SerializeField, Tooltip("Apply to the owner. Otherwise activation requires a target ASC.")]
        private bool targetSelf;
        [SerializeField, Tooltip("Wait for EndAbility before applying the effect. CancelAbility interrupts it.")]
        private bool waitForEnd;

        protected internal override AbilitySystemComponent ResolveTarget(AbilitySystemComponent owner, AbilitySystemComponent target) =>
            targetSelf ? owner : target;

        protected internal override bool CanActivateAbility(GameplayAbilitySpec spec, AbilitySystemComponent target)
        {
            return effect != null && target != null;
        }

        protected internal override void ActivateAbility(GameplayAbilityActivation activation)
        {
            if (!waitForEnd)
                activation.EndAbility();
        }

        protected internal override GameplayEffectSpec CreateCompletionEffect(GameplayAbilityActivation activation)
        {
            return CreateTaggedSpec(effect, activation.SetByCaller);
        }
    }
}
