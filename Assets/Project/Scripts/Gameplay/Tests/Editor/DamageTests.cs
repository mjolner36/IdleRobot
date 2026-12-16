using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using GameplayAbilitySystem.Attributes;
using GameplayAbilitySystem.Effects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idle.Gameplay.Tests
{
    public sealed class DamageTests
    {
        [TestCase(false, 360f)]
        [TestCase(true, 268f)]
        public void MixedDamageUsesTheCorrectModifiersPerElement(bool useBonuses, float expectedLife)
        {
            var life = GameplayTagManager.RequestTag("Attribute.CurrentLife");
            var health = GameplayEffect.CreateRuntimeInfinite("Health", new[]
            {
                new GameplayEffectModifierDefinition(life, AttributeOperation.Flat, 500f)
            });
            var attacker = new AbilitySystemComponent();
            var target = new AbilitySystemComponent();
            try
            {
                target.ApplyGameplayEffectToSelf(health);
                if (useBonuses)
                {
                    attacker.ApplyGameplayEffectToSelf(Load("MeleeDamageIncreased20"));
                    attacker.ApplyGameplayEffectToSelf(Load("ElementalDamageIncreased10"));
                    attacker.ApplyGameplayEffectToSelf(Load("ColdDamageIncreased15"));
                    attacker.ApplyGameplayEffectToSelf(Load("ColdStrikeDamageIncreased25"));
                }

                var amounts = new Dictionary<GameplayTag, float>
                {
                    [GameplayTagManager.RequestTag("DamageType.Elemental.Cold")] = 100f,
                    [GameplayTagManager.RequestTag("DamageType.Elemental.Fire")] = 40f
                };
                var tags = new GameplayTagContainer { "Ability.ColdStrike" };
                attacker.ApplyGameplayEffectToTarget(Load("ColdMeleeDamage"), target, amounts, dynamicAssetTags: tags);
                Assert.IsTrue(target.AttributeSet.TryGetValue(life, out float remaining));
                Assert.AreEqual(expectedLife, remaining, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(health);
            }
        }

        private static GameplayEffect Load(string name) =>
            AssetDatabase.LoadAssetAtPath<GameplayEffect>($"Assets/Project/Data/Gameplay/Effects/GE_{name}.asset");
    }
}
