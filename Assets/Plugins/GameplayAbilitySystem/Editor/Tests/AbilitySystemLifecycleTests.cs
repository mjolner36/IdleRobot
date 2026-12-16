using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using GameplayAbilitySystem.Attributes;
using GameplayAbilitySystem.Effects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GameplayAbilitySystem.Editor.Tests
{
    public sealed class AbilitySystemLifecycleTests
    {
        private sealed class DeferredAbility : GameplayAbility
        {
            internal int Cancellations { get; private set; }
            internal int Completions { get; private set; }

            protected override void ActivateAbility(GameplayAbilityActivation activation)
            {
                // Keep the activation pending until the caller simulates the completion event.
            }

            protected override void EndAbility(GameplayAbilityActivation activation, bool wasCancelled)
            {
                if (wasCancelled)
                    Cancellations++;
                else
                    Completions++;
            }
        }

        private AbilitySystemComponent owner;
        private DeferredAbility ability;
        private GameplayAbilitySpecHandle handle;

        [SetUp]
        public void SetUp()
        {
            owner = new AbilitySystemComponent();
            ability = ScriptableObject.CreateInstance<DeferredAbility>();
            handle = owner.GiveAbility(ability);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(ability);
        }

        [Test]
        public void DeactivationCancelsAllUsesAndPreservesGrantsForReactivation()
        {
            var second = owner.GiveAbility(ability);
            Assert.That(owner.IsActive, Is.True);
            Assert.That(owner.TryActivateAbility(handle), Is.True);
            Assert.That(owner.TryActivateAbility(second), Is.True);
            var original = owner.FindAbilitySpecFromHandle(handle);
            var pending = original.Activation;

            owner.Deactivate();
            owner.Deactivate();
            Assert.That(owner.IsActive, Is.False);
            Assert.That(ability.Cancellations, Is.EqualTo(2));
            Assert.That(pending.IsActive, Is.False);
            Assert.That(owner.IsAbilityActive(second), Is.False);
            Assert.That(owner.CanActivateAbility(handle), Is.False);
            Assert.That(owner.TryActivateAbility(handle), Is.False);
            Assert.That(owner.ActivatableAbilities.Count, Is.EqualTo(2));
            Assert.That(owner.FindAbilitySpecFromHandle(handle), Is.SameAs(original));

            owner.Activate();
            Assert.That(owner.IsActive, Is.True);
            Assert.That(owner.TryActivateAbility(handle), Is.True);
            Assert.That(pending.EndAbility(), Is.False);
            Assert.That(owner.EndAbility(handle), Is.True);
            Assert.That(ability.Completions, Is.EqualTo(1));
        }

        [Test]
        public void InactiveTargetBlocksActivationUntilReenabled()
        {
            var target = new AbilitySystemComponent();
            target.Deactivate();
            Assert.That(owner.CanActivateAbility(handle, target), Is.False);
            Assert.That(owner.TryActivateAbility(handle, target), Is.False);
            Assert.That(owner.IsAbilityActive(handle), Is.False);

            target.Activate();
            Assert.That(owner.TryActivateAbility(handle, target), Is.True);
            Assert.That(owner.EndAbility(handle), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TargetDeactivatedDuringUseBlocksCompletionEvenAfterEarlyCommit(bool commitEarly)
        {
            var target = new AbilitySystemComponent();
            Assert.That(owner.TryActivateAbility(handle, target), Is.True);
            var pending = owner.FindAbilitySpecFromHandle(handle).Activation;
            if (commitEarly)
                Assert.That(pending.CommitAbility(), Is.True);

            target.Deactivate();
            if (!commitEarly)
                Assert.That(pending.CommitAbility(), Is.False);
            Assert.That(pending.EndAbility(), Is.False);
            Assert.That(pending.IsCommitted, Is.EqualTo(commitEarly));
            Assert.That(pending.IsActive, Is.False);
            Assert.That(ability.Cancellations, Is.EqualTo(1));
            Assert.That(ability.Completions, Is.Zero);
        }

        [Test]
        public void TickPausesDurationWithoutRemovingTheEffectAndResumesFromRemainingTime()
        {
            var tag = ExistingTag();
            var effect = GameplayEffect.CreateRuntimeInfinite("Timed bonus", new[]
            {
                new GameplayEffectModifierDefinition(tag, AttributeOperation.Flat, 10f)
            });
            try
            {
                using var settings = new SerializedObject(effect);
                settings.FindProperty("lifetime").intValue = (int)GameplayEffectLifetime.Duration;
                settings.FindProperty("durationSeconds").floatValue = 3f;
                settings.ApplyModifiedPropertiesWithoutUndo();

                var bonus = owner.ApplyGameplayEffectToSelf(effect);
                owner.Tick(0.75);
                Assert.That(owner.GetGameplayEffectTimeRemaining(bonus), Is.EqualTo(2.25));
                owner.Deactivate();
                owner.Tick(10);
                Assert.That(owner.IsEffectActive(bonus), Is.True);
                Assert.That(owner.GetGameplayEffectTimeRemaining(bonus), Is.EqualTo(2.25));
                Assert.That(owner.AttributeSet.EvaluateWithBaseValue(tag, 1f), Is.EqualTo(11f));

                owner.Activate();
                owner.Tick(2.25);
                Assert.That(owner.IsEffectActive(bonus), Is.False);
                Assert.That(owner.AttributeSet.EvaluateWithBaseValue(tag, 1f), Is.EqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(effect);
            }
        }

        private static GameplayTag ExistingTag()
        {
            foreach (var tag in GameplayTagManager.GetAllTags())
                if (tag.IsValid && !tag.IsNone && tag.IsLeaf)
                    return tag;

            Assert.Ignore("A registered leaf tag is needed for the duration test.");
            return default;
        }
    }
}
