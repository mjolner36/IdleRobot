using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using Idle.Gameplay.Inventory;
using Klepa.Modular;
using UnityEngine;
using UnityEngine.AI;

namespace Idle.Gameplay.Characters
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class PlayerCharacter : BaseCharacter
    {
        [SerializeField] private KlepaLoadout model;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform cameraPivot;

        public PlayerState PlayerState { get; private set; }
        internal KlepaLoadout Model => model;

        internal void Initialize(PlayerState state)
        {
            PlayerState = state;
            if (isActiveAndEnabled)
                BindEquipment();
        }

        private void OnEnable()
        {
            animator.Play("Base Layer.Idle", 0, 0f);
            if (PlayerState)
                BindEquipment();
        }

        private void BindEquipment()
        {
            var equipment = PlayerState.Equipment;
            equipment.BindModel(model);
            equipment.OnEquipmentChanged += DisplaySlot;
            for (int i = 0; i < KlepaLoadout.SlotCount; i++)
                DisplaySlot(PlayerEquipment.GetSlotTag((Slot)i));
        }

        private void DisplaySlot(GameplayTag slot)
        {
            model.Equip(PlayerState.Equipment.GetEquipped(slot).BodyPart);
        }

        private void OnDisable()
        {
            if (!PlayerState)
                return;

            PlayerState.Equipment.OnEquipmentChanged -= DisplaySlot;
            PlayerState.Equipment.BindModel(null);
        }

        private void LateUpdate()
        {
            // The camera offset is authored under this pivot in world-aligned axes.
            cameraPivot.rotation = Quaternion.identity;
        }

        public override AbilitySystemComponent GetAbilitySystemComponent()
        {
            if (PlayerState == null)
                throw new UnassignedReferenceException($"Initialize '{name}' with a PlayerState to access its ability system.");

            return PlayerState.GetAbilitySystemComponent();
        }
    }
}
