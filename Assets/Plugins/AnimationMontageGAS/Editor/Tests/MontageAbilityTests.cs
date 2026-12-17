using GameplayAbilitySystem.Abilities;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AnimationMontages.GAS.Editor.Tests
{
    public sealed class MontageAbilityTests
    {
        private sealed class TestAvatar : IMontageAvatar, System.IDisposable
        {
            private readonly GameObject actor = new("Montage avatar") { hideFlags = HideFlags.HideAndDontSave };
            public AbilitySystemComponent ASC { get; } = new();
            public MontagePlayer Montages { get; }
            public GameplayAbilitySpecHandle Handle { get; }

            public TestAvatar(MontageAbility ability)
            {
                Montages = new MontagePlayer(actor.AddComponent<Animator>());
                ASC.SetAvatar(this);
                Handle = ASC.GiveAbility(ability);
            }

            public AbilitySystemComponent GetAbilitySystemComponent() => ASC;

            public GameplayAbilityActivation Activate()
            {
                Assert.That(ASC.TryActivateAbility(Handle), Is.True);
                return ASC.FindAbilitySpecFromHandle(Handle).Activation;
            }

            public void Dispose()
            {
                ASC.Deactivate();
                Montages.Dispose();
                Object.DestroyImmediate(actor);
            }
        }

        private AnimationClip clip;
        private AnimationMontage montage;
        private MontageAbility ability;

        [SetUp]
        public void SetUp()
        {
            clip = new AnimationClip();
            clip.SetCurve("", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 1f));
            montage = ScriptableObject.CreateInstance<AnimationMontage>();
            montage.Configure(new[] { new MontageTrack("Body", clip) }, new[]
            {
                new MontageSection("Start", 0.25f),
                new MontageSection("Exit", 0.75f)
            });
            ability = ScriptableObject.CreateInstance<MontageAbility>();
            using var settings = new SerializedObject(ability);
            settings.FindProperty("montage").objectReferenceValue = montage;
            settings.FindProperty("startSection").stringValue = "Start";
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(ability);
            Object.DestroyImmediate(montage);
            Object.DestroyImmediate(clip);
        }

        [Test]
        public void GrantCommitsOnlyAfterPlaybackFromConfiguredSectionCompletes()
        {
            using var avatar = new TestAvatar(ability);
            var activation = avatar.Activate();
            var playback = avatar.Montages.FindByOwner(activation);
            Assert.That(playback.Time, Is.EqualTo(0.25f));
            Assert.That(avatar.ASC.TryActivateAbility(avatar.Handle), Is.False);
            avatar.Montages.Tick(0.5f);
            Assert.That(activation.IsActive, Is.True);
            Assert.That(activation.IsCommitted, Is.False);
            avatar.Montages.Tick(0.25f);
            Assert.That(activation.IsCommitted, Is.True);
            Assert.That(activation.IsActive, Is.False);
            Assert.That(avatar.Montages.Count, Is.Zero);
        }

        [Test]
        public void SlotInterruptionCancelsGrantAndLeavesReplacementPlaying()
        {
            using var avatar = new TestAvatar(ability);
            var activation = avatar.Activate();
            var replacement = avatar.Montages.Play(montage);
            Assert.That(activation.IsActive, Is.False);
            Assert.That(activation.IsCommitted, Is.False);
            Assert.That(replacement.IsPlaying, Is.True);
            Assert.That(avatar.Montages.Count, Is.EqualTo(1));
        }

        [Test]
        public void CancellingThroughAscStopsOnlyThatActivationAndAllowsReplay()
        {
            using var avatar = new TestAvatar(ability);
            var first = avatar.Activate();
            var playback = avatar.Montages.FindByOwner(first);
            Assert.That(avatar.ASC.CancelAbility(avatar.Handle), Is.True);
            Assert.That(playback.IsPlaying, Is.False);
            Assert.That(first.IsCommitted, Is.False);
            var second = avatar.Activate();
            Assert.That(first.EndAbility(), Is.False);
            Assert.That(avatar.Montages.FindByOwner(second).IsPlaying, Is.True);
        }

        [Test]
        public void SharedAbilityKeepsPlaybackAndSectionOverridesPerAvatar()
        {
            using var first = new TestAvatar(ability);
            using var second = new TestAvatar(ability);
            var a = first.Activate();
            var b = second.Activate();
            Assert.That(first.Montages.FindByOwner(b), Is.Null);
            var loop = first.Montages.FindByOwner(a);
            Assert.That(loop.SetNextSection("Start", "Start"), Is.True);
            first.Montages.Tick(0.75f);
            second.Montages.Tick(0.75f);
            Assert.That(loop.CurrentSection, Is.EqualTo("Start"));
            Assert.That(a.IsActive, Is.True);
            Assert.That(b.IsCommitted, Is.True);
            Assert.That(second.Montages.Count, Is.Zero);
        }

        [Test]
        public void DetachingAvatarStopsLoopOnOriginalAnimator()
        {
            using var avatar = new TestAvatar(ability);
            var activation = avatar.Activate();
            var playback = avatar.Montages.FindByOwner(activation);
            playback.SetNextSection("Start", "Start");
            avatar.ASC.SetAvatar(avatar);
            Assert.That(playback.IsPlaying, Is.True);
            avatar.ASC.SetAvatar(null);
            Assert.That(playback.IsPlaying, Is.False);
            Assert.That(activation.IsActive, Is.False);
            Assert.That(activation.IsCommitted, Is.False);
            Assert.That(avatar.Montages.Count, Is.Zero);
        }

        [Test]
        public void MissingMontageRejectsActivationBeforeStartingPlayback()
        {
            using var settings = new SerializedObject(ability);
            settings.FindProperty("montage").objectReferenceValue = null;
            settings.ApplyModifiedPropertiesWithoutUndo();
            using var avatar = new TestAvatar(ability);
            Assert.That(avatar.ASC.CanActivateAbility(avatar.Handle), Is.False);
            Assert.That(avatar.ASC.TryActivateAbility(avatar.Handle), Is.False);
            Assert.That(avatar.Montages.Count, Is.Zero);
        }
    }
}
