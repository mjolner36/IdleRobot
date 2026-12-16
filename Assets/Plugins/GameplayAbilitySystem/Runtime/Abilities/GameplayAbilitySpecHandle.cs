using System;

namespace GameplayAbilitySystem.Abilities
{
    /// <summary>Identifies one grant, including across repeated activations.</summary>
    public readonly struct GameplayAbilitySpecHandle : IEquatable<GameplayAbilitySpecHandle>
    {
        private readonly Guid id;

        internal GameplayAbilitySpecHandle(Guid id)
        {
            this.id = id;
        }

        public bool IsValid => id != Guid.Empty;

        public bool Equals(GameplayAbilitySpecHandle other) => id == other.id;
        public override bool Equals(object obj) => obj is GameplayAbilitySpecHandle other && Equals(other);
        public override int GetHashCode() => id.GetHashCode();
        public static bool operator ==(GameplayAbilitySpecHandle left, GameplayAbilitySpecHandle right) => left.Equals(right);
        public static bool operator !=(GameplayAbilitySpecHandle left, GameplayAbilitySpecHandle right) => !left.Equals(right);
    }
}
