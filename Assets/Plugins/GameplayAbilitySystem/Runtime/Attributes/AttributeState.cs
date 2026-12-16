using System;
using GameplayAbilitySystem.Effects;

namespace GameplayAbilitySystem.Attributes
{
    // Value copies let an instant execution stage changes without mutating committed values.
    internal struct AttributeState
    {
        private AttributeModifierTotals permanent;
        private double spent;

        internal bool HasPermanent { get; private set; }

        internal void AddPermanent(in GameplayEffectSpec.Modifier modifier)
        {
            permanent.Add(modifier);
            HasPermanent = true;
        }

        private float Total(AttributeAggregator active, GameplayEffectContext context, float baseValue)
        {
            var totals = permanent;
            active?.Accumulate(ref totals, context);
            return (float)totals.Evaluate(baseValue);
        }

        internal float Evaluate(AttributeAggregator active, GameplayEffectContext context, float baseValue = 0)
        {
            float total = Total(active, context, baseValue);
            if (!float.IsFinite(total))
                throw new InvalidOperationException("Attribute value must be finite.");

            return spent > 0 ? (float)Math.Max(0d, total - spent) : total;
        }

        internal float Spend(AttributeAggregator active, float amount, GameplayEffectContext context)
        {
            float available = Math.Max(0f, Evaluate(active, context));
            float taken = Math.Min(available, amount);
            if (taken > 0)
                spent = taken == available ? Total(active, context, 0) : spent + taken;
            return taken;
        }

        // A temporary debuff cannot erase damage to base life.
        internal void ClampSpent(AttributeAggregator active, GameplayEffectContext context)
        {
            if (spent > 0)
            {
                float capacity = Math.Max((float)permanent.Evaluate(0), Total(active, context, 0));
                spent = Math.Min(spent, Math.Max(0f, capacity));
            }
        }
    }
}
