using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Attributes;
using GameplayAbilitySystem.Effects;
using NUnit.Framework;
using UnityEngine;

namespace GameplayAbilitySystem.Editor.Tests
{
    public sealed class RuntimeGameplayEffectTests
    {
        private readonly List<GameplayEffect> definitions = new();
        private GameplayTag attribute;
        private GameplayTag condition;

        [SetUp]
        public void SetUp()
        {
            // Reuse unrelated leaves from the host registry without registering any test tags.
            attribute = default;
            foreach (var tag in GameplayTagManager.GetAllTags())
            {
                if (tag.IsNone || !tag.IsValid || !tag.IsLeaf)
                    continue;
                if (attribute.IsNone)
                    attribute = tag;
                else
                {
                    condition = tag;
                    return;
                }
            }
            Assert.Ignore("Two registered leaf tags are needed for the gameplay effect tests.");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var definition in definitions)
                Object.DestroyImmediate(definition);
            definitions.Clear();
        }

        [Test]
        public void DivisorsAddAcrossApplicationsAndRespectOverride()
        {
            var effects = new ActiveGameplayEffectsContainer();
            var first = Create(new[]
            {
                new GameplayEffectModifierDefinition(attribute, AttributeOperation.Flat, 2f),
                new GameplayEffectModifierDefinition(attribute, AttributeOperation.Increased, 0.5f),
                new GameplayEffectModifierDefinition(attribute, AttributeOperation.More, 0.25f),
                new GameplayEffectModifierDefinition(attribute, AttributeOperation.DivideAdditive, 0.5f)
            });
            var second = Create(new[] { new GameplayEffectModifierDefinition(attribute, AttributeOperation.DivideAdditive, 0.5f) });
            var forced = Create(new[] { new GameplayEffectModifierDefinition(attribute, AttributeOperation.Override, 7f) });

            var a = effects.ApplyEffect(first.CreateSpec());
            var b = effects.ApplyEffect(second.CreateSpec());
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 6f), Is.EqualTo(7.5f));
            var c = effects.ApplyEffect(forced.CreateSpec());
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 6f), Is.EqualTo(7f));
            effects.RemoveEffect(c);
            effects.RemoveEffect(b);
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 6f), Is.EqualTo(10f));
            effects.RemoveEffect(a);
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 6f), Is.EqualTo(6f));
        }

        [TestCase(-1f)]
        [TestCase(-2f)]
        public void NonPositiveDivisorLeavesValueUnscaled(float fraction)
        {
            var effects = new ActiveGameplayEffectsContainer();
            var effect = Create(new[] { new GameplayEffectModifierDefinition(attribute, AttributeOperation.DivideAdditive, fraction) });
            effects.ApplyEffect(effect.CreateSpec());
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 4f), Is.EqualTo(4f));
        }

        [Test]
        public void OwnerRequirementTracksLiveTagsIndependentlyOfBothQueryParticipants()
        {
            var ownedTags = new GameplayTagCountContainer();
            var effects = new ActiveGameplayEffectsContainer(ownedTags);
            var bonus = Create(new[] { new GameplayEffectModifierDefinition(attribute, AttributeOperation.Flat, 4f) }, condition);
            effects.ApplyEffect(bonus.CreateSpec());
            var tags = new GameplayTagContainer { condition };
            var withCondition = new GameplayEffectContext(tags, tags);
            var empty = new GameplayEffectContext();

            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 1f, withCondition), Is.EqualTo(1f));
            ownedTags.AddTag(condition);
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 1f, empty), Is.EqualTo(5f));
            ownedTags.RemoveTag(condition);
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 1f, withCondition), Is.EqualTo(1f));
        }

        [Test]
        public void DefinitionSnapshotsInputAndKeepsSourceAndTargetConditionsSeparate()
        {
            var tags = new GameplayTagContainer { condition };
            var required = new GameplayTagRequirements(null, tags);
            var modifiers = new[]
            {
                new GameplayEffectModifierDefinition(attribute, AttributeOperation.Flat, 2f, sourceTagRequirements: required),
                new GameplayEffectModifierDefinition(attribute, AttributeOperation.Flat, 4f, targetTagRequirements: required)
            };
            tags.Clear();
            var bonus = Create(modifiers);
            modifiers[0] = default;

            var effects = new ActiveGameplayEffectsContainer();
            effects.ApplyEffect(bonus.CreateSpec());
            tags.AddTag(condition);
            var sourceOnly = new GameplayEffectContext(sourceTags: tags);
            var targetOnly = new GameplayEffectContext(targetTags: tags);
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 1f), Is.EqualTo(1f));
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 1f, sourceOnly), Is.EqualTo(3f));
            Assert.That(effects.Attributes.EvaluateWithBaseValue(attribute, 1f, targetOnly), Is.EqualTo(5f));
        }

        private GameplayEffect Create(GameplayEffectModifierDefinition[] modifiers, GameplayTag ownerTag = default)
        {
            var definition = GameplayEffect.CreateRuntimeInfinite("Test", modifiers, ownerTag);
            definitions.Add(definition);
            return definition;
        }
    }
}
