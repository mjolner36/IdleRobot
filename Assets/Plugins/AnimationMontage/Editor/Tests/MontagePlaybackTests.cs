using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace AnimationMontages.Editor.Tests
{
    public sealed class MontagePlaybackTests
    {
        private readonly List<Object> objects = new();
        private Animator animator;
        private Transform hand;
        private Transform foot;
        private Transform head;
        private MontageTrack upper;
        private MontageTrack lower;

        [SetUp]
        public void SetUp()
        {
            var actor = Own(new GameObject("Actor"));
            actor.hideFlags = HideFlags.HideAndDontSave;
            var rig = Child(actor.transform, "Rig");
            hand = Child(rig, "Hand");
            foot = Child(rig, "Foot");
            head = Child(rig, "Head");
            animator = actor.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Each clip animates both siblings and the head. Only its selected bone should move.
            upper = new MontageTrack("Upper", Clip(2f, -10f), Mask("Rig/Hand"));
            lower = new MontageTrack("Lower", Clip(-20f, 4f), Mask("Rig/Foot"));
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = objects.Count - 1; i >= 0; i--)
                Object.DestroyImmediate(objects[i]);
            objects.Clear();
        }

        [Test]
        public void SamplerRespectsGenericTransformMasksWhenScrubbingBothWays()
        {
            using var sampler = new MontageSampler(animator, CreateMontage(upper, lower));
            sampler.Sample(0.75f);
            Assert.That(hand.localPosition.x, Is.EqualTo(1.5f).Within(0.0001f));
            Assert.That(foot.localPosition.x, Is.EqualTo(3f).Within(0.0001f));
            Assert.That(head.localPosition.x, Is.EqualTo(0f).Within(0.0001f));

            sampler.Sample(0.25f);
            Assert.That(hand.localPosition.x, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(foot.localPosition.x, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(head.localPosition.x, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void IndependentSlotsCanStopAndCompleteSeparately()
        {
            using var player = new MontagePlayer(animator);
            var first = player.Play(CreateMontage(upper));
            var second = player.Play(CreateMontage(lower));
            var endings = new List<MontageEndReason>();
            first.Ended += endings.Add;
            second.Ended += endings.Add;
            player.Tick(0.25f);
            Assert.That(player.Count, Is.EqualTo(2));
            Assert.That(first.Time, Is.EqualTo(0.25f));
            Assert.That(second.Time, Is.EqualTo(0.25f));

            first.Stop();
            first.Stop();
            Assert.That(player.IsSlotActive("Upper"), Is.False);
            Assert.That(player.IsSlotActive("Lower"), Is.True);
            Assert.That(player.Count, Is.EqualTo(1));
            player.Tick(0.75f);
            second.Stop();
            Assert.That(second.IsPlaying, Is.False);
            Assert.That(player.Count, Is.Zero);
            Assert.That(endings, Is.EqualTo(new[] { MontageEndReason.Cancelled, MontageEndReason.Completed }));
        }

        [Test]
        public void ReplacingOneTrackInterruptsTheWholeInstanceAndReleasesItsOtherSlot()
        {
            using var player = new MontagePlayer(animator);
            var previous = player.Play(CreateMontage(upper, lower));
            var endings = new List<MontageEndReason>();
            previous.Ended += endings.Add;
            Assert.That(player.Count, Is.EqualTo(1));
            Assert.That(player.IsSlotActive("Lower"), Is.True);

            var replacement = player.Play(CreateMontage(upper));
            previous.Stop();
            Assert.That(previous.IsPlaying, Is.False);
            Assert.That(endings, Is.EqualTo(new[] { MontageEndReason.Interrupted }));
            Assert.That(player.IsSlotActive("Lower"), Is.False);
            Assert.That(player.IsSlotActive("Upper"), Is.True);
            Assert.That(player.Count, Is.EqualTo(1));
            Assert.That(replacement.IsPlaying, Is.True);
        }

        [Test]
        public void InvalidRequestsLeaveCurrentPlaybackIntact()
        {
            using var player = new MontagePlayer(animator);
            var montage = CreateMontage(upper);
            var current = player.Play(montage);
            var duplicate = CreateMontage(upper, upper);
            Assert.That(player.CanPlay(null), Is.False);
            Assert.That(player.Play(null), Is.Null);
            Assert.That(player.CanPlay(duplicate), Is.False);
            Assert.That(player.Play(duplicate), Is.Null);
            Assert.That(player.CanPlay(montage, "Missing"), Is.False);
            Assert.That(player.Play(montage, "Missing"), Is.Null);
            player.Tick(0.25f);
            Assert.That(player.Count, Is.EqualTo(1));
            Assert.That(current.IsPlaying, Is.True);
            Assert.That(current.Time, Is.EqualTo(0.25f));
        }

        [Test]
        public void StopAllFromNotifyCancelsEverySlotOnceAndSuppressesLaterNotifies()
        {
            using var player = new MontagePlayer(animator);
            var montage = Own(ScriptableObject.CreateInstance<AnimationMontage>());
            montage.Configure(new[] { upper }, notifies: new[]
            {
                new MontageNotify("Cancel", 0.25f),
                new MontageNotify("Skipped", 0.5f)
            }, blendIn: 0f, blendOut: 0f);
            var first = player.Play(montage);
            var second = player.Play(CreateMontage(lower));
            var markers = new List<string>();
            var endings = new List<MontageEndReason>();
            first.Ended += endings.Add;
            second.Ended += endings.Add;
            first.Notified += marker =>
            {
                markers.Add(marker.Name);
                player.StopAll();
            };

            player.Tick(0.75f);
            player.Tick(1f);
            Assert.That(first.Time, Is.EqualTo(0.25f));
            Assert.That(markers, Is.EqualTo(new[] { "Cancel" }));
            Assert.That(endings, Is.EqualTo(new[] { MontageEndReason.Cancelled, MontageEndReason.Cancelled }));
            Assert.That(player.Count, Is.Zero);
        }

        [Test]
        public void DisposalReleasesOtherSlotsIfOneCallbackFails()
        {
            var player = new MontagePlayer(animator);
            var first = player.Play(CreateMontage(upper));
            var second = player.Play(CreateMontage(lower));
            second.Ended += _ => throw new System.InvalidOperationException();
            Assert.Throws<System.AggregateException>(player.Dispose);
            Assert.That(first.IsPlaying, Is.False);
            Assert.That(second.IsPlaying, Is.False);
            Assert.That(player.Count, Is.Zero);
        }

        [Test]
        public void CompletionHandlerCanStartTheNextInstanceInTheSameSlot()
        {
            using var player = new MontagePlayer(animator);
            var montage = CreateMontage(upper);
            var first = player.Play(montage);
            MontageInstance next = null;
            first.Ended += reason =>
            {
                if (reason == MontageEndReason.Completed)
                    next = player.Play(montage);
            };

            player.Tick(1f);
            Assert.That(next, Is.Not.Null);
            Assert.That(next.IsPlaying, Is.True);
            Assert.That(next.Time, Is.Zero);
            Assert.That(player.Count, Is.EqualTo(1));
            player.Tick(0.25f);
            Assert.That(next.Time, Is.EqualTo(0.25f));
        }

        private T Own<T>(T value) where T : Object
        {
            objects.Add(value);
            return value;
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private AnimationMontage CreateMontage(params MontageTrack[] tracks)
        {
            var montage = Own(ScriptableObject.CreateInstance<AnimationMontage>());
            montage.Configure(tracks, blendIn: 0f, blendOut: 0f);
            return montage;
        }

        private AnimationClip Clip(float handEnd, float footEnd)
        {
            var clip = Own(new AnimationClip());
            clip.SetCurve("Rig/Hand", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, handEnd));
            clip.SetCurve("Rig/Foot", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, footEnd));
            clip.SetCurve("Rig/Head", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 8f));
            return clip;
        }

        private AvatarMask Mask(string activePath)
        {
            string[] paths = { "", "Rig", "Rig/Hand", "Rig/Foot", "Rig/Head" };
            var mask = Own(new AvatarMask { transformCount = paths.Length });
            for (int i = 0; i < paths.Length; i++)
            {
                mask.SetTransformPath(i, paths[i]);
                mask.SetTransformActive(i, paths[i] == activePath);
            }
            return mask;
        }
    }
}
