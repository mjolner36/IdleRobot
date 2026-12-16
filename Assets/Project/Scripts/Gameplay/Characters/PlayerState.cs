using GameplayAbilitySystem.Abilities;
using UnityEngine;

namespace Idle.Gameplay.Characters
{
    [RequireComponent(typeof(AbilitySystemComponent))]
    public sealed class PlayerState : MonoBehaviour, IAbilitySystemInterface
    {
        public AbilitySystemComponent GetAbilitySystemComponent()
        {
            return GetComponent<AbilitySystemComponent>();
        }
    }
}
