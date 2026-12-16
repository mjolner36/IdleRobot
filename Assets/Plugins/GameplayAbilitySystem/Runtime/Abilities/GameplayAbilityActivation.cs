using System.Collections.Generic;
using BandoWare.GameplayTags;

namespace GameplayAbilitySystem.Abilities
{
    /// <summary>One use of a granted ability. Late callbacks cannot end a subsequent activation.</summary>
    public sealed class GameplayAbilityActivation
    {
        public GameplayAbilitySpec Spec { get; }
        public AbilitySystemComponent Owner => Spec.Owner;
        public AbilitySystemComponent Target { get; }
        public IReadOnlyDictionary<GameplayTag, float> SetByCaller { get; }
        public bool IsActive => Spec.Activation == this;
        public bool IsCommitted { get; private set; }
        internal GameplayTagContainer GrantedTags { get; }

        internal GameplayAbilityActivation(GameplayAbilitySpec spec, AbilitySystemComponent target,
            IReadOnlyDictionary<GameplayTag, float> setByCaller)
        {
            Spec = spec;
            Target = target;
            var tags = spec.Ability.ActivationOwnedTags;
            if (!tags.IsEmpty)
                GrantedTags = new GameplayTagContainer(tags);
            if (setByCaller != null)
                SetByCaller = new Dictionary<GameplayTag, float>(setByCaller);
        }

        /// <summary>Pay early, once. Cancellation after this point does not refund the cost or cooldown.</summary>
        public bool CommitAbility() => Commit(completing: false);

        internal bool Commit(bool completing)
        {
            if (!IsActive || Owner == null || !Owner.isActiveAndEnabled || Spec.Ability == null)
                return false;
            if (!ReferenceEquals(Target, null) && (Target == null || !Target.isActiveAndEnabled))
                return false;

            var effect = completing ? Spec.Ability.CreateCompletionEffect(this) : null;
            if (IsCommitted)
            {
                if (effect != null)
                    Owner.ApplyGameplayEffectSpecToTarget(effect, Target);
                return true;
            }

            IsCommitted = Owner.CheckOrCommitAbility(Spec, Target, SetByCaller, this, effect);
            return IsCommitted;
        }

        public bool EndAbility() => Spec.Finish(this, false);
        public bool CancelAbility() => Spec.Finish(this, true);
    }
}
