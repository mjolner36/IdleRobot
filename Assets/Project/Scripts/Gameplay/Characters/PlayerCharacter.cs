using GameplayAbilitySystem.Abilities;
using UnityEngine;

namespace Idle.Gameplay.Characters
{
    public sealed class PlayerCharacter : BaseCharacter
    {
        [SerializeField] private PlayerState playerState;

        public override AbilitySystemComponent GetAbilitySystemComponent()
        {
            if (playerState == null)
                throw new UnassignedReferenceException($"Assign a PlayerState to '{name}' to access its ability system.");

            return playerState.GetAbilitySystemComponent();
        }
    }
}
