using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;

namespace GameplayAbilitySystem.Abilities
{
    /// <summary>One grant on one ASC. The same definition can be granted multiple times.</summary>
    public sealed class GameplayAbilitySpec
    {
        private bool checkingActivation;
        private bool finishing;

        public GameplayAbilitySpecHandle Handle { get; } = new(Guid.NewGuid());
        public AbilitySystemComponent Owner { get; }
        public GameplayAbility Ability { get; }
        public int Level { get; }
        public GameplayAbilityActivation Activation { get; private set; }
        public bool IsActive => Activation != null;

        internal GameplayAbilitySpec(AbilitySystemComponent owner, GameplayAbility ability, int level)
        {
            Owner = owner;
            Ability = ability;
            Level = level;
        }

        internal bool CanActivate(AbilitySystemComponent target, IReadOnlyDictionary<GameplayTag, float> setByCaller)
        {
            if (checkingActivation || IsActive || !Owner.isActiveAndEnabled || Ability == null)
                return false;

            checkingActivation = true;
            try
            {
                target = Ability.ResolveTarget(Owner, target);
                if (!ReferenceEquals(target, null) && (target == null || !target.isActiveAndEnabled))
                    return false;
                // A custom check may revoke the grant or disable its owner.
                return !Owner.IsBlockedByActiveAbility(Ability) && Ability.CanActivateAbility(this, target)
                    && Owner != null && Owner.isActiveAndEnabled && Ability != null
                    && Owner.FindAbilitySpecFromHandle(Handle) == this
                    && Owner.CheckOrCommitAbility(this, target, setByCaller);
            }
            finally
            {
                checkingActivation = false;
            }
        }

        internal bool TryActivate(AbilitySystemComponent target, IReadOnlyDictionary<GameplayTag, float> setByCaller)
        {
            if (!CanActivate(target, setByCaller))
                return false;

            var activation = new GameplayAbilityActivation(this, Ability.ResolveTarget(Owner, target), setByCaller);
            Activation = activation;
            try
            {
                Owner.BeginActivation(activation);
                if (!activation.IsActive)
                    return false;

                Ability.ActivateAbility(activation);
                return activation.IsActive || activation.IsCommitted;
            }
            catch
            {
                activation.CancelAbility();
                throw;
            }
        }

        internal bool Finish(GameplayAbilityActivation activation, bool wasCancelled)
        {
            if (Activation != activation || finishing)
                return false;

            finishing = true;
            bool committed = false;
            try
            {
                committed = !wasCancelled && activation.Commit(completing: true);
            }
            finally
            {
                // Detach before user code runs so cleanup cannot finish this activation twice.
                Activation = null;
                finishing = false;
                Owner.EndActivation(activation);
                if (Ability != null)
                    Ability.EndAbility(activation, !committed);
            }
            return wasCancelled || committed;
        }
    }
}
