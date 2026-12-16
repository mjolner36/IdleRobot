using GameplayAbilitySystem.Abilities;
using UnityEngine;

namespace Idle.Gameplay.Characters
{
    public abstract class BaseCharacter : MonoBehaviour, IAbilitySystemInterface
    {
        public abstract AbilitySystemComponent GetAbilitySystemComponent();
    }
}
