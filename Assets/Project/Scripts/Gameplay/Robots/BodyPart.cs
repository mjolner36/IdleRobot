using System;
using UnityEngine;

namespace Idle.Gameplay.Robots
{
    // Numeric values are serialized in body parts and model mounts.
    public enum BodyPartSlot
    {
        Head = 0,
        Body = 1,
        RightArm = 2,
        LeftArm = 3,
        RightLeg = 4,
        LeftLeg = 5,
        Lenses = 6
    }

    [CreateAssetMenu(menuName = "Gameplay/Robots/Body Part", fileName = "BodyPart")]
    public sealed class BodyPart : ScriptableObject
    {
        public const int SlotCount = (int)BodyPartSlot.Lenses + 1;

        [Serializable]
        public sealed class Piece
        {
            [Tooltip("Exact name of the animated socket. For example, Wrist.R")]
            public string socket;
            [Min(0)] public int layer;
            public Mesh mesh;
            public Material material;
            public Vector3 localPosition;
            public Vector3 localEuler;
            public Vector3 localScale = Vector3.one;
        }

        public BodyPartSlot slot;
        public string displayName;
        [Tooltip("All rigid pieces of this replacement. Any unlisted sockets remain animated but empty.")]
        public Piece[] pieces = Array.Empty<Piece>();
    }
}
