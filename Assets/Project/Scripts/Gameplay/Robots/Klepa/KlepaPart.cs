using System;
using UnityEngine;

namespace Klepa.Modular
{
    // Serialized indices. The first six slots also encode the demo preset bits.
    public enum Slot
    {
        Head = 0,
        Body = 1,
        RightArm = 2,
        LeftArm = 3,
        RightLeg = 4,
        LeftLeg = 5,
        Lenses = 6
    }

    [CreateAssetMenu(menuName = "Klepa/Part", fileName = "KlepaPart")]
    public sealed class KlepaPart : ScriptableObject
    {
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

        public Slot slot;
        public string displayName;
        [Tooltip("All rigid pieces of this replacement. Any unlisted sockets remain animated but empty.")]
        public Piece[] pieces = Array.Empty<Piece>();
    }
}
