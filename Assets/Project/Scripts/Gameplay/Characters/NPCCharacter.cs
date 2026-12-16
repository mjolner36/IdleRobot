using GameplayAbilitySystem.Abilities;
using UnityEngine;

namespace Idle.Gameplay.Characters
{
    [RequireComponent(typeof(AbilitySystemComponent))]
    public sealed class NPCCharacter : BaseCharacter
    {
        public override AbilitySystemComponent GetAbilitySystemComponent()
        {
            return GetComponent<AbilitySystemComponent>();
        }
    }
}
