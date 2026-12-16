using GameplayAbilitySystem.Abilities;
using UnityEngine;

namespace Idle.Gameplay.Characters
{
    public sealed class NPCCharacter : BaseCharacter
    {
        [SerializeField] private AbilitySystemComponent asc = new(initiallyActive: false);

        public AbilitySystemComponent ASC => asc;

        private void Awake() => asc.Initialize();
        private void OnEnable() => asc.Activate();
        private void Update() => asc.Tick(Time.deltaTime);
        private void OnDisable() => asc.Deactivate();

        public override AbilitySystemComponent GetAbilitySystemComponent() => asc;
    }
}
