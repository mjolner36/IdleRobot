using GameplayAbilitySystem.Abilities;
using Idle.Gameplay.Inventory;
using UnityEngine;

namespace Idle.Gameplay.Characters
{
    [DisallowMultipleComponent]
    public sealed class PlayerState : MonoBehaviour, IAbilitySystemInterface
    {
        [SerializeField] private AbilitySystemComponent asc = new(initiallyActive: false);

        [Header("Items")]
        [SerializeField] private PlayerEquipment equipment = new();
        [SerializeField] private PlayerInventory inventory = new();

        public AbilitySystemComponent ASC => asc;
        public PlayerInventory Inventory => inventory;
        public PlayerEquipment Equipment => equipment;

        private void Awake()
        {
            inventory.Validate();
            asc.Initialize();
            equipment.Initialize(inventory, asc);
        }

        private void OnEnable() => asc.Activate();
        private void Update() => asc.Tick(Time.deltaTime);
        private void OnDisable() => asc.Deactivate();

        private void OnDestroy() => equipment.Dispose();

        public AbilitySystemComponent GetAbilitySystemComponent() => asc;
    }
}
