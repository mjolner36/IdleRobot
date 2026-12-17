using System;
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Attributes;
using GameplayAbilitySystem.Effects;
using UnityEngine;
using UnityEngine.Pool;

namespace GameplayAbilitySystem.Abilities
{
    [Serializable]
    public sealed partial class AbilitySystemComponent
    {
        [SerializeField] private GameplayEffect[] startingEffects = Array.Empty<GameplayEffect>();
        [SerializeField] private GameplayAbility[] startingAbilities = Array.Empty<GameplayAbility>();

        private readonly ActiveGameplayEffectsContainer activeEffects;
        private readonly Dictionary<GameplayAbilitySpecHandle, GameplayAbilitySpec> abilities = new();
        [NonSerialized] private bool initialized;

        public bool IsActive { get; private set; }
        /// <summary>The current in-world representative of this owner, if any. Grants belong to the ASC.</summary>
        public IAbilitySystemInterface Avatar { get; private set; }
        public event Action<IAbilitySystemInterface> AvatarChanged;
        public AttributeSet AttributeSet => activeEffects.Attributes;
        public IReadOnlyCollection<ActiveGameplayEffectsContainer.ActiveEffect> ActiveGameplayEffects => activeEffects.Effects;
        public IReadOnlyCollection<GameplayAbilitySpec> ActivatableAbilities => abilities.Values;

        public AbilitySystemComponent() : this(true)
        {
        }

        public AbilitySystemComponent(bool initiallyActive)
        {
            activeEffects = new ActiveGameplayEffectsContainer(ownedTags);
            IsActive = initiallyActive;
        }

        public void SetAvatar(IAbilitySystemInterface avatar)
        {
            if (avatar != null && avatar.GetAbilitySystemComponent() != this)
                throw new ArgumentException("The avatar must use this ability system.", nameof(avatar));

            if (ReferenceEquals(Avatar, avatar))
                return;

            Avatar = avatar;
            AvatarChanged?.Invoke(avatar);
        }

        public void Initialize()
        {
            if (initialized)
                return;

            initialized = true;
            foreach (var effect in startingEffects)
                ApplyGameplayEffectToSelf(effect);
            foreach (var ability in startingAbilities)
                GiveAbility(ability);
        }

        public void Activate() => IsActive = true;

        public void Deactivate()
        {
            // Cancel callbacks must not be able to start another ability while the owner is disabled.
            IsActive = false;
            CancelAllAbilities();
        }

        public void Tick(double deltaTime)
        {
            if (IsActive)
                activeEffects.AdvanceTime(deltaTime);
        }

        public GameplayAbilitySpecHandle GiveAbility(GameplayAbility ability, int level = 1)
        {
            if (ability == null)
                throw new ArgumentNullException(nameof(ability));
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level));

            var spec = new GameplayAbilitySpec(this, ability, level);
            abilities.Add(spec.Handle, spec);
            return spec.Handle;
        }

        public GameplayAbilitySpec FindAbilitySpecFromHandle(GameplayAbilitySpecHandle handle) =>
            abilities.TryGetValue(handle, out var spec) ? spec : null;

        public bool CanActivateAbility(GameplayAbilitySpecHandle handle, AbilitySystemComponent target = null,
            IReadOnlyDictionary<GameplayTag, float> setByCaller = null) =>
            abilities.TryGetValue(handle, out var spec) && spec.CanActivate(target, setByCaller);

        public bool TryActivateAbility(GameplayAbilitySpecHandle handle, AbilitySystemComponent target = null,
            IReadOnlyDictionary<GameplayTag, float> setByCaller = null)
        {
            return abilities.TryGetValue(handle, out var spec) && spec.TryActivate(target, setByCaller);
        }

        /// <summary>Try all grants matching a tag or its descendants, including duplicate grants.</summary>
        public bool TryActivateAbilitiesByTag(GameplayTag tag, AbilitySystemComponent target = null,
            IReadOnlyDictionary<GameplayTag, float> setByCaller = null)
        {
            if (!tag.IsValid || tag.IsNone)
                return false;

            // Activation callbacks may change the list of grants.
            using var lease = ListPool<GameplayAbilitySpecHandle>.Get(out var matches);
            foreach (var spec in abilities.Values)
            {
                if (spec.Ability == null)
                    continue;

                var abilityTag = spec.Ability.AbilityTag;
                if (abilityTag.IsValid && !abilityTag.IsNone && (abilityTag == tag || abilityTag.IsChildOf(tag)))
                    matches.Add(spec.Handle);
            }

            bool activated = false;
            foreach (var handle in matches)
                activated |= TryActivateAbility(handle, target, setByCaller);
            return activated;
        }

        public bool IsAbilityActive(GameplayAbilitySpecHandle handle) =>
            FindAbilitySpecFromHandle(handle)?.IsActive == true;

        public bool EndAbility(GameplayAbilitySpecHandle handle) =>
            FindAbilitySpecFromHandle(handle)?.Activation?.EndAbility() == true;

        public bool CancelAbility(GameplayAbilitySpecHandle handle) =>
            FindAbilitySpecFromHandle(handle)?.Activation?.CancelAbility() == true;

        public bool ClearAbility(GameplayAbilitySpecHandle handle)
        {
            if (!abilities.Remove(handle, out var spec))
                return false;

            spec.Activation?.CancelAbility();
            return true;
        }

        public void CancelAllAbilities() => CancelAbilities(null, null);

        private void CancelAbilities(IReadOnlyGameplayTagContainer filter, GameplayAbilityActivation except)
        {
            if (abilities.Count == 0)
                return;

            using var lease = ListPool<GameplayAbilityActivation>.Get(out var active);
            foreach (var spec in abilities.Values)
                if (spec.IsActive && spec.Activation != except &&
                    (filter == null || (spec.Ability != null && spec.Ability.MatchesAny(filter))))
                    active.Add(spec.Activation);

            List<Exception> errors = null;
            foreach (var activation in active)
            {
                try
                {
                    activation.CancelAbility();
                }
                catch (Exception error)
                {
                    (errors ??= new List<Exception>()).Add(error);
                }
            }
            if (errors != null)
                throw new AggregateException("One or more abilities failed to cancel.", errors);
        }

        public ActiveGameplayEffectHandle ApplyGameplayEffectToSelf(
            GameplayEffect effect,
            IReadOnlyDictionary<GameplayTag, float> setByCaller = null,
            double? durationOverrideSeconds = null,
            GameplayEffectContext context = null,
            IReadOnlyGameplayTagContainer dynamicAssetTags = null)
        {
            return ApplyGameplayEffectToTarget(effect, this, setByCaller, durationOverrideSeconds, context, dynamicAssetTags);
        }

        public ActiveGameplayEffectHandle ApplyGameplayEffectToTarget(
            GameplayEffect effect, AbilitySystemComponent target,
            IReadOnlyDictionary<GameplayTag, float> setByCaller = null,
            double? durationOverrideSeconds = null,
            GameplayEffectContext context = null,
            IReadOnlyGameplayTagContainer dynamicAssetTags = null)
        {
            if (effect == null)
                throw new ArgumentNullException(nameof(effect));

            var spec = effect.CreateSpec(setByCaller, durationOverrideSeconds, dynamicAssetTags);
            return ApplyGameplayEffectSpecToTarget(spec, target, context);
        }

        public ActiveGameplayEffectHandle ApplyGameplayEffectSpecToSelf(
            GameplayEffectSpec spec, GameplayEffectContext context = null)
        {
            return ApplyGameplayEffectSpecToTarget(spec, this, context);
        }

        public ActiveGameplayEffectHandle ApplyGameplayEffectSpecToTarget(
            GameplayEffectSpec spec, AbilitySystemComponent target, GameplayEffectContext context = null)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            return target.activeEffects.ApplyEffect(spec, AttributeSet, context);
        }

        public bool RemoveActiveGameplayEffect(ActiveGameplayEffectHandle handle) =>
            activeEffects.RemoveEffect(handle);

        public bool IsEffectActive(ActiveGameplayEffectHandle handle) => activeEffects.IsEffectActive(handle);

        public double GetGameplayEffectTimeRemaining(ActiveGameplayEffectHandle handle) =>
            activeEffects.GetRemainingSeconds(handle);
    }
}
