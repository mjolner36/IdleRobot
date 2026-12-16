using System;
using GameplayAbilitySystem.Effects;

namespace GameplayAbilitySystem.Attributes
{
    // A copy of the permanent totals is the starting point for each contextual query.
    internal struct AttributeModifierTotals
    {
        private double flat;
        private double increased;
        private double? more;
        private double divideAdditive;
        private float? overrideValue;
        private int overrideLayer;

        internal void Add(in GameplayEffectSpec.Modifier modifier)
        {
            switch (modifier.Operation)
            {
                case AttributeOperation.Flat:
                    flat += modifier.Magnitude;
                    break;
                case AttributeOperation.Increased:
                    increased += modifier.Magnitude;
                    break;
                case AttributeOperation.More:
                    double factor = Math.Max(0d, 1d + modifier.Magnitude);
                    more = factor == 0 ? 0 : (more ?? 1d) * factor;
                    break;
                case AttributeOperation.DivideAdditive:
                    divideAdditive += modifier.Magnitude;
                    break;
                case AttributeOperation.Override:
                    // Active modifiers are visited in application order, including ties within a GE.
                    if (!overrideValue.HasValue || modifier.Layer >= overrideLayer)
                    {
                        overrideLayer = modifier.Layer;
                        overrideValue = modifier.Magnitude;
                    }
                    break;
            }
        }

        internal double Evaluate(float baseValue)
        {
            if (overrideValue.HasValue)
                return overrideValue.Value;

            double sum = baseValue + flat;
            if (sum == 0 || increased <= -1d || more == 0)
                return 0;

            // A non-positive divisor contributes no scaling.
            double divisor = divideAdditive > -1d ? 1d + divideAdditive : 1d;
            return sum * (1d + increased) * (more ?? 1d) / divisor;
        }
    }
}
