using Idle.Gameplay.Robots;
using UnityEngine;

namespace Klepa.Modular
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RobotModel))]
    public sealed class KlepaLoadout : MonoBehaviour
    {
        [SerializeField] private BodyPart[] equipped = new BodyPart[BodyPart.SlotCount];
        [SerializeField] private BodyPart[] classic = new BodyPart[BodyPart.SlotCount];
        [SerializeField] private BodyPart[] ring = new BodyPart[BodyPart.SlotCount];

        public RobotModel Model => GetComponent<RobotModel>();

        private void Awake()
        {
            RefreshParts();
        }

        public BodyPart Current(BodyPartSlot slot) => Get(equipped, slot);
        public BodyPart Option(BodyPartSlot slot, bool alternate) => Get(alternate ? ring : classic, slot);

        private static BodyPart Get(BodyPart[] parts, BodyPartSlot slot)
        {
            int index = (int)slot;
            return (uint)index < BodyPart.SlotCount && index < parts.Length ? parts[index] : null;
        }

        public bool Equip(BodyPart part)
        {
            if (!part || (uint)part.slot >= equipped.Length || !Model.Equip(part))
                return false;

            equipped[(int)part.slot] = part;
            return true;
        }

        public bool SetVariant(BodyPartSlot slot, bool alternate)
        {
            var part = Option(slot, alternate);
            return part && part.slot == slot && Equip(part);
        }

        public bool RefreshParts() => ApplyParts(equipped);

        // Six bits select the variants. Lenses always come from the classic set.
        public bool SetPreset(int mask)
        {
            if ((uint)mask >= 64)
                return false;

            var parts = new BodyPart[BodyPart.SlotCount];
            for (int i = 0; i < parts.Length; i++)
                parts[i] = Option((BodyPartSlot)i, (mask & (1 << i)) != 0);

            return ApplyParts(parts);
        }

        private bool ApplyParts(BodyPart[] parts)
        {
            if (equipped.Length != BodyPart.SlotCount)
                return false;

            var model = Model;
            for (int i = 0; i < parts.Length; i++)
            {
                if (!model.CanEquip(parts[i]) || (int)parts[i].slot != i)
                    return false;
            }

            foreach (var part in parts)
                Equip(part);

            return true;
        }
    }
}
