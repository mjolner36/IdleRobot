using GameplayAbilitySystem.Abilities;
using UnityEngine;

namespace AnimationMontages.GAS
{
    public interface IMontageAvatar : IAbilitySystemInterface
    {
        MontagePlayer Montages { get; }
    }

    /// <summary>Keep the grant active until its montage finishes. Playback state lives on the avatar.</summary>
    [CreateAssetMenu(menuName = "Gameplay/Abilities/Montage", fileName = "GA_Montage")]
    public class MontageAbility : GameplayAbility
    {
        [Header("Animation")]
        [SerializeField] private AnimationMontage montage;
        [SerializeField, Tooltip("Leave empty to play from the beginning.")]
        private string startSection;

        public AnimationMontage Montage => montage;
        public string StartSection => startSection;

        protected override bool CanActivateAbility(GameplayAbilitySpec spec, AbilitySystemComponent target)
        {
            return spec.Owner.Avatar is IMontageAvatar avatar &&
                avatar.Montages?.CanPlay(montage, startSection) == true;
        }

        protected override void ActivateAbility(GameplayAbilityActivation activation)
        {
            var avatar = activation.Owner.Avatar as IMontageAvatar;
            var instance = avatar?.Montages?.Play(montage, startSection, activation);
            if (instance == null || !activation.IsActive || !ReferenceEquals(avatar, activation.Owner.Avatar))
            {
                instance?.Stop();
                activation.CancelAbility();
                return;
            }

            void OnAvatarChanged(IAbilitySystemInterface current)
            {
                if (!ReferenceEquals(avatar, current))
                    instance.Stop();
            }

            activation.Owner.AvatarChanged += OnAvatarChanged;
            instance.Notified += marker =>
            {
                if (activation.IsActive && ReferenceEquals(avatar, activation.Owner.Avatar))
                    OnMontageNotify(activation, instance, marker);
            };
            instance.Ended += reason =>
            {
                activation.Owner.AvatarChanged -= OnAvatarChanged;
                if (!activation.IsActive)
                    return;

                if (reason == MontageEndReason.Completed && ReferenceEquals(avatar, activation.Owner.Avatar))
                    activation.EndAbility();
                else
                    activation.CancelAbility();
            };
        }

        protected virtual void OnMontageNotify(GameplayAbilityActivation activation, MontageInstance instance,
            MontageNotify marker)
        {
        }

        protected override void EndAbility(GameplayAbilityActivation activation, bool wasCancelled)
        {
            if (activation.Owner.Avatar is IMontageAvatar avatar)
                avatar.Montages?.FindByOwner(activation)?.Stop();
        }
    }
}
