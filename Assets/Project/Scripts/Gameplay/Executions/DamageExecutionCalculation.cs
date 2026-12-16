using System;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Attributes;
using GameplayAbilitySystem.Effects;
using UnityEngine;

namespace Idle.Gameplay.Executions
{
    [CreateAssetMenu(menuName = "Gameplay/Executions/Damage Calculation")]
    public sealed class DamageExecutionCalculation : GameplayEffectExecutionCalculation
    {
        // Only registry lookups are cached on this shared asset. A registry reload changes the root.
        [NonSerialized] private DamageTags tags;

        private sealed class DamageTags
        {
            internal readonly GameplayTag Root = Require("DamageType");
            internal readonly GameplayTag Damage = Require("Attribute.Damage");
            internal readonly GameplayTag Resistance = Require("Attribute.DamageResistance");
            internal readonly GameplayTag Reduction = Require("Attribute.DamageReduction");
            internal readonly GameplayTag Chance = Require("Attribute.CriticalChance");
            internal readonly GameplayTag Bonus = Require("Attribute.CriticalDamage");
            internal readonly GameplayTag Shield = Require("Attribute.Shield");
            internal readonly GameplayTag Life = Require("Attribute.CurrentLife");
            internal readonly GameplayTag Coefficient = Require("Data.DamageCoefficient");

            internal static GameplayTag Require(string name) =>
                GameplayTagManager.RequestTag(name, out var tag)
                    ? tag
                    : throw new InvalidOperationException($"Damage calculation requires '{name}'.");
        }

        protected override void Execute(in GameplayEffectExecution execution)
        {
            var source = execution.Source;
            var target = execution.Target;
            if (source == null)
                throw new InvalidOperationException("Damage requires the attacker's AttributeSet.");

            if (tags == null || tags.Root != DamageTags.Require("DamageType"))
                tags = new DamageTags();

            if (!target.TryGetValue(tags.Life, out _))
                throw new InvalidOperationException("Initialize Attribute.CurrentLife before receiving damage.");

            float coefficient = execution.SetByCaller.TryGetValue(tags.Coefficient, out var value) ? value : 1f;
            if (coefficient <= 0 || execution.SetByCaller.Count == 0)
                return;

            // Strip the template's types. Conditions see only the types delivered by this hit.
            using var componentLease = GameplayTagContainerPool.Get(out var componentTags);
            foreach (var tag in execution.Context.SourceTags.GetExplicitTags())
                if (tag != tags.Root && !tag.IsChildOf(tags.Root))
                    componentTags.AddTag(tag);

            using var hitLease = GameplayTagContainerPool.Get(out var hitTags);
            hitTags.AddTags(componentTags);
            var component = execution.WithSourceTags(componentTags);
            double total = 0;
            foreach (var entry in execution.SetByCaller)
            {
                var type = entry.Key;
                if (entry.Value <= 0 || !type.IsLeaf || !type.IsChildOf(tags.Root))
                    continue;

                componentTags.AddTag(type);
                hitTags.AddTag(type);
                float outgoing = source.EvaluateWithBaseValue(tags.Damage, entry.Value, component);
                double resistance = Percent(target, tags.Resistance, component);
                double reduction = Percent(target, tags.Reduction, component);
                total += Math.Max(0d, outgoing) * coefficient * (1d - resistance) * (1d - reduction);
                componentTags.RemoveTag(type);
            }

            if (total <= 0)
                return;

            var hit = execution.WithSourceTags(hitTags);
            double chance = Percent(source, tags.Chance, hit);
            if (chance >= 1d || (chance > 0 && UnityEngine.Random.value < chance))
            {
                source.TryGetValue(tags.Bonus, out var bonus, hit);
                total *= 1d + Math.Max(0d, bonus) / 100d;
            }

            if (!double.IsFinite(total) || total > float.MaxValue)
                throw new InvalidOperationException("Calculated damage must fit in a finite float.");

            float damage = (float)total;
            float absorbed = execution.Spend(tags.Shield, damage);
            execution.Spend(tags.Life, damage - absorbed);
        }

        private static double Percent(AttributeSet actor, GameplayTag attribute, GameplayEffectContext context)
        {
            actor.TryGetValue(attribute, out var value, context);
            return Math.Clamp(value, 0f, 100f) / 100d;
        }
    }
}
