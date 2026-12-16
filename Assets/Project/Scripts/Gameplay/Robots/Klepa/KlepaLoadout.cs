using System;
using UnityEngine;

namespace Klepa.Modular
{
    [DisallowMultipleComponent]
    public sealed class KlepaLoadout : MonoBehaviour
    {
        public const int SlotCount = (int)Slot.Lenses + 1;

        [Serializable]
        public sealed class Mount
        {
            public Slot slot;
            public string socket;
            public int layer;
            public MeshFilter filter;
            public MeshRenderer renderer;
        }

        // Permanent renderer children. Joint transforms are never moved or replaced by Equip.
        [SerializeField, HideInInspector] Mount[] mounts = Array.Empty<Mount>();
        [SerializeField, HideInInspector] KlepaPart[] equipped = new KlepaPart[SlotCount];
        [SerializeField] KlepaPart[] classic = new KlepaPart[SlotCount];
        [SerializeField] KlepaPart[] ring = new KlepaPart[SlotCount];

        static KlepaPart Get(KlepaPart[] parts, Slot slot)
        {
            int index = (int)slot;
            return parts != null && (uint)index < SlotCount && index < parts.Length ? parts[index] : null;
        }

        public KlepaPart Current(Slot slot) => Get(equipped, slot);
        public KlepaPart Option(Slot slot, bool alternate) => Get(alternate ? ring : classic, slot);

        public Transform GetSocket(string socket)
        {
            foreach (var m in mounts)
                if (m.socket == socket && m.filter) return m.filter.transform.parent;
            return null;
        }

        public bool CanEquip(KlepaPart part)
        {
            if (!part || (uint)part.slot >= SlotCount || (int)part.slot >= equipped.Length ||
                part.pieces == null || part.pieces.Length == 0)
                return false;
            for (int i = 0; i < part.pieces.Length; ++i)
            {
                var p = part.pieces[i];
                if (p == null || !p.mesh || !p.material || p.mesh.subMeshCount != 1 ||
                    p.localScale.x <= 0 || p.localScale.y <= 0 || p.localScale.z <= 0)
                    return false;
                for (int j = 0; j < i; ++j)
                    if (part.pieces[j].socket == p.socket && part.pieces[j].layer == p.layer)
                        return false;
                bool matched = false;
                foreach (var m in mounts)
                    if (m.slot == part.slot && m.socket == p.socket && m.layer == p.layer &&
                        m.renderer && m.filter) { matched = true; break; }
                if (!matched) return false;
            }
            return true;
        }

        public bool Equip(KlepaPart part)
        {
            if (!CanEquip(part)) return false;
            Apply(part);
            return true;
        }

        public bool SetVariant(Slot slot, bool alternate)
        {
            var part = Option(slot, alternate);
            return part && part.slot == slot && Equip(part);
        }

        // All 64 six-bit demo presets use the same pair of lenses from the classic set.
        public bool SetPreset(int mask)
        {
            if ((uint)mask >= 64) return false;
            for (int i = 0; i < SlotCount; ++i)
            {
                var p = Option((Slot)i, (mask & (1 << i)) != 0);
                if (!CanEquip(p) || (int)p.slot != i) return false;
            }
            for (int i = 0; i < SlotCount; ++i)
                Apply(Option((Slot)i, (mask & (1 << i)) != 0));
            return true;
        }

        void Apply(KlepaPart part)
        {
            foreach (var m in mounts)
            {
                if (m.slot != part.slot) continue;
                KlepaPart.Piece p = null;
                foreach (var piece in part.pieces)
                {
                    if (piece.socket != m.socket || piece.layer != m.layer) continue;
                    p = piece;
                    break;
                }
                if (p == null)
                {
                    m.renderer.enabled = false;
                    m.filter.sharedMesh = null;
                    m.renderer.sharedMaterial = null;
                    continue;
                }
                var t = m.filter.transform;
                t.localPosition = p.localPosition;
                t.localRotation = Quaternion.Euler(p.localEuler);
                t.localScale = p.localScale;
                m.filter.sharedMesh = p.mesh;
                m.renderer.sharedMaterial = p.material;
                m.renderer.enabled = true;
            }
            equipped[(int)part.slot] = part;
        }

        void Awake()
        {
            foreach (var part in equipped) if (CanEquip(part)) Apply(part);
        }

#if UNITY_EDITOR
        public void Configure(Mount[] sockets, KlepaPart[] standard, KlepaPart[] sport)
        {
            if (sockets == null || standard?.Length != SlotCount || sport?.Length != SlotCount)
                throw new ArgumentException($"Klepa requires {SlotCount} part slots.");
            mounts = sockets;
            classic = standard;
            ring = sport;
            equipped = new KlepaPart[SlotCount];
            if (!SetPreset(4)) throw new ArgumentException("Incompatible Klepa parts.");
        }
#endif
    }
}
