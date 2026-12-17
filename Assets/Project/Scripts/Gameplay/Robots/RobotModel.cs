using System;
using UnityEngine;

namespace Idle.Gameplay.Robots
{
    [DisallowMultipleComponent]
    public sealed class RobotModel : MonoBehaviour
    {
        [Serializable]
        public sealed class Mount
        {
            public BodyPartSlot slot;
            public string socket;
            public int layer;
            public MeshFilter filter;
            public MeshRenderer renderer;
        }

        [SerializeField] private Mount[] mounts = Array.Empty<Mount>();

        public Transform GetSocket(string socket)
        {
            foreach (var mount in mounts)
            {
                if (mount.socket == socket && mount.filter)
                    return mount.filter.transform.parent;
            }

            return null;
        }

        public bool CanEquip(BodyPart part)
        {
            if (!part || (uint)part.slot >= BodyPart.SlotCount || part.pieces == null || part.pieces.Length == 0)
                return false;

            for (int i = 0; i < part.pieces.Length; i++)
            {
                var piece = part.pieces[i];
                if (piece == null || !piece.mesh || !piece.material || piece.mesh.subMeshCount != 1 ||
                    piece.localScale.x <= 0 || piece.localScale.y <= 0 || piece.localScale.z <= 0)
                    return false;

                for (int j = 0; j < i; j++)
                {
                    if (part.pieces[j].socket == piece.socket && part.pieces[j].layer == piece.layer)
                        return false;
                }

                if (!HasMount(part.slot, piece))
                    return false;
            }

            return true;
        }

        private bool HasMount(BodyPartSlot slot, BodyPart.Piece piece)
        {
            foreach (var mount in mounts)
            {
                if (mount.slot == slot && mount.socket == piece.socket && mount.layer == piece.layer &&
                    mount.renderer && mount.filter)
                    return true;
            }

            return false;
        }

        public bool Equip(BodyPart part)
        {
            if (!CanEquip(part))
                return false;

            // Only change the visual children. The animator owns the joint transforms.
            foreach (var mount in mounts)
            {
                if (mount.slot != part.slot)
                    continue;

                var piece = FindPiece(part, mount);
                mount.renderer.enabled = piece != null;
                mount.filter.sharedMesh = piece?.mesh;
                mount.renderer.sharedMaterial = piece?.material;
                if (piece == null)
                    continue;

                var visual = mount.filter.transform;
                visual.SetLocalPositionAndRotation(piece.localPosition, Quaternion.Euler(piece.localEuler));
                visual.localScale = piece.localScale;
            }

            return true;
        }

        private static BodyPart.Piece FindPiece(BodyPart part, Mount mount)
        {
            foreach (var piece in part.pieces)
            {
                if (piece.socket == mount.socket && piece.layer == mount.layer)
                    return piece;
            }

            return null;
        }
    }
}
