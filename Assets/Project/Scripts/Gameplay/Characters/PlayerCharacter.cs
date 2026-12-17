using AnimationMontages;
using AnimationMontages.GAS;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using Idle.Gameplay.Inventory;
using Idle.Gameplay.Robots;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace Idle.Gameplay.Characters
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class PlayerCharacter : BaseCharacter, IMontageAvatar
    {
        [SerializeField] private RobotModel model;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform cameraPivot;

        public MontagePlayer Montages { get; private set; }
        public PlayerState PlayerState { get; private set; }
        internal RobotModel Model => model;

        internal void Initialize(PlayerState state)
        {
            PlayerState = state;
            if (isActiveAndEnabled)
                BindPlayerState();
        }

        private void OnEnable()
        {
            Montages = new MontagePlayer(animator);
            animator.Play("Base Layer.Idle", 0, 0f);
            if (PlayerState)
                BindPlayerState();
        }

        private void BindPlayerState()
        {
            PlayerState.ASC.SetAvatar(this);
            var equipment = PlayerState.Equipment;
            equipment.BindModel(model);
            equipment.OnEquipmentChanged += DisplaySlot;
            for (int i = 0; i < BodyPart.SlotCount; i++)
                DisplaySlot(PlayerEquipment.GetSlotTag((BodyPartSlot)i));
        }

        private void DisplaySlot(GameplayTag slot)
        {
            model.Equip(PlayerState.Equipment.GetEquipped(slot).BodyPart);
        }

        private void OnDisable()
        {
            Montages?.Dispose();
            Montages = null;
            if (!PlayerState)
                return;

            if (ReferenceEquals(PlayerState.ASC.Avatar, this))
                PlayerState.ASC.SetAvatar(null);

            PlayerState.Equipment.OnEquipmentChanged -= DisplaySlot;
            PlayerState.Equipment.BindModel(null);
        }

        private void Update()
        {
            Montages.Tick(Time.deltaTime);
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true)
                TryBasicAttack();
        }

        public bool TryBasicAttack()
        {
            return PlayerState && ReferenceEquals(PlayerState.ASC.Avatar, this) &&
                PlayerState.ASC.TryActivateAbilitiesByTag(GameplayTagManager.RequestTag("Ability.BasicAttack"));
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
