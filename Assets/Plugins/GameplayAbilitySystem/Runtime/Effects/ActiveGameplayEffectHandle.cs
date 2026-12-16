using System;

namespace GameplayAbilitySystem.Effects
{
    public readonly struct ActiveGameplayEffectHandle : IEquatable<ActiveGameplayEffectHandle>
    {
        private readonly Guid id;

        internal ActiveGameplayEffectHandle(Guid id)
        {
            this.id = id;
        }

        /// <summary>Whether this identifies an application. Check IsEffectActive on the target ASC for liveness.</summary>
        public bool IsValid => id != Guid.Empty;

        public bool Equals(ActiveGameplayEffectHandle other) => id == other.id;
        public override bool Equals(object obj) => obj is ActiveGameplayEffectHandle other && Equals(other);
        public override int GetHashCode() => id.GetHashCode();
        public override string ToString() => id.ToString("N");
        public static bool operator ==(ActiveGameplayEffectHandle left, ActiveGameplayEffectHandle right) => left.Equals(right);
        public static bool operator !=(ActiveGameplayEffectHandle left, ActiveGameplayEffectHandle right) => !left.Equals(right);
    }
}
