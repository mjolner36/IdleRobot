using System;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Attributes;
using GameplayAbilitySystem.Effects;
using UnityEngine;

namespace Idle.Gameplay.Inventory
{
    public enum AffixOperation
    {
        Flat,
        Increased,
        More,
        DivideAdditive
    }

    [Serializable]
    public struct ItemAffix
    {
        [SerializeField, GameplayTagFilter("Attribute")] private GameplayTag attribute;
        [SerializeField] private AffixOperation operation;
        [SerializeField, Tooltip("Flat uses units. Other operations use fractions, e.g. 0.2 for 20%.")]
        private float magnitude;
        [SerializeField, GameplayTagFilter("DamageType")] private GameplayTag damageTypeTag;
        [SerializeField, Tooltip("Optional Attack.* or Ability.* source tag.")] private GameplayTag skillTag;
        [SerializeField, GameplayTagFilter("Ailment")] private GameplayTag ailmentTag;
        [SerializeField, GameplayTagFilter("State")] private GameplayTag conditionTag;

        internal GameplayTag ConditionTag => conditionTag;
        internal bool IsEmpty => attribute.IsNone || magnitude == 0f;

        internal bool TryCreateModifier(out GameplayEffectModifierDefinition modifier)
        {
            modifier = default;
            if (!float.IsFinite(magnitude) || !IsUnder(attribute, "Attribute") ||
                (!damageTypeTag.IsNone && !IsUnder(damageTypeTag, "DamageType")) ||
                (!skillTag.IsNone && !IsUnder(skillTag, "Attack") && !IsUnder(skillTag, "Ability")) ||
                (!ailmentTag.IsNone && !IsUnder(ailmentTag, "Ailment")) ||
                (!conditionTag.IsNone && !IsUnder(conditionTag, "State")))
                return false;

            // Damage is evaluated once per damage type. A flat bonus must be counted only once.
            if (operation == AffixOperation.Flat && attribute == GameplayTagManager.RequestTag("Attribute.Damage") &&
                (damageTypeTag.IsNone || !damageTypeTag.IsLeaf))
                return false;

            AttributeOperation op;
            switch (operation)
            {
                case AffixOperation.Flat: op = AttributeOperation.Flat; break;
                case AffixOperation.Increased: op = AttributeOperation.Increased; break;
                case AffixOperation.More: op = AttributeOperation.More; break;
                case AffixOperation.DivideAdditive: op = AttributeOperation.DivideAdditive; break;
                default: return false;
            }

            using var lease = GameplayTagContainerPool.Get(out var required);
            if (!damageTypeTag.IsNone)
                required.AddTag(damageTypeTag);
            if (!skillTag.IsNone)
                required.AddTag(skillTag);
            if (!ailmentTag.IsNone)
                required.AddTag(ailmentTag);

            modifier = new GameplayEffectModifierDefinition(attribute, op, magnitude,
                new GameplayTagRequirements(null, required));
            return true;
        }

        private static bool IsUnder(GameplayTag tag, string root) =>
            tag.IsValid && !tag.IsNone && GameplayTagManager.RequestTag(root, out var parent) && tag.IsChildOf(parent);
    }
}
