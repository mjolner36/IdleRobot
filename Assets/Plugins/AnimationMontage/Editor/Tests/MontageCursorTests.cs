using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace AnimationMontages.Editor.Tests
{
    public sealed class MontageCursorTests
    {
        private AnimationMontage montage;
        private AnimationClip clip;
        private MontageTrack[] tracks;
        private readonly List<string> received = new();

        [SetUp]
        public void SetUp()
        {
            received.Clear();
            clip = new AnimationClip();
            clip.SetCurve("", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 1f));
            montage = ScriptableObject.CreateInstance<AnimationMontage>();
            tracks = new[] { new MontageTrack("Body", clip) };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(montage);
            Object.DestroyImmediate(clip);
        }

        private void Record(MontageNotify marker) => received.Add(marker.Name);

        [Test]
        public void ZeroDeltaDispatchesOnlyPendingEntryEventsAndCompletionIsFinal()
        {
            montage.Configure(tracks, notifies: new[]
            {
                new MontageNotify("End", 1f),
                new MontageNotify("First", 0f),
                new MontageNotify("Second", 0f)
            });
            Assert.That(montage.Duration, Is.EqualTo(1f));

            var cursor = new MontageCursor(montage);
            cursor.Advance(0f, Record);
            cursor.Advance(0f, Record);
            Assert.That(cursor.Time, Is.Zero);
            Assert.That(cursor.RemainingTime, Is.EqualTo(1f));
            Assert.That(received, Is.EqualTo(new[] { "First", "Second" }));

            cursor.Advance(1f, Record);
            cursor.Advance(1f, Record);
            Assert.That(cursor.IsComplete, Is.True);
            Assert.That(cursor.RemainingTime, Is.Zero);
            Assert.That(received, Is.EqualTo(new[] { "First", "Second", "End" }));
        }

        [Test]
        public void PreludeAndUnsortedSectionsUseTimelineOrderAtConfiguredRate()
        {
            montage.Configure(tracks, new[]
            {
                new MontageSection("Outro", 0.75f),
                new MontageSection("Intro", 0.25f),
                new MontageSection("Middle", 0.5f)
            }, new[]
            {
                new MontageNotify("Middle", 0.5f),
                new MontageNotify("Prelude", 0.125f),
                new MontageNotify("Intro", 0.25f),
                new MontageNotify("Outro", 0.75f)
            }, playRate: 2f);
            var cursor = new MontageCursor(montage);
            Assert.That(cursor.CurrentSection, Is.Empty);
            Assert.That(cursor.RemainingTime, Is.EqualTo(0.5f));

            cursor.Advance(0.125f, Record);
            Assert.That(cursor.CurrentSection, Is.EqualTo("Intro"));
            cursor.Advance(0.25f, Record);
            Assert.That(cursor.CurrentSection, Is.EqualTo("Outro"));
            Assert.That(cursor.RemainingTime, Is.EqualTo(0.125f));
            Assert.That(received, Is.EqualTo(new[] { "Prelude", "Intro", "Middle", "Outro" }));
        }

        [Test]
        public void SectionJumpConsumesOnlyPlayedTimeAndSkipsBypassedMarkers()
        {
            montage.Configure(tracks, new[]
            {
                new MontageSection("A", 0f, "C"),
                new MontageSection("B", 0.25f),
                new MontageSection("C", 0.75f)
            }, new[]
            {
                new MontageNotify("B", 0.25f),
                new MontageNotify("InsideB", 0.5f),
                new MontageNotify("A", 0f),
                new MontageNotify("C", 0.75f)
            });
            var cursor = new MontageCursor(montage);
            Assert.That(cursor.RemainingTime, Is.EqualTo(0.5f));
            cursor.Advance(0.375f, Record);
            Assert.That(cursor.Time, Is.EqualTo(0.875f));
            Assert.That(received, Is.EqualTo(new[] { "A", "C" }));
            Assert.That(cursor.JumpToSection("C"), Is.True);
            Assert.That(cursor.JumpToSection("Missing"), Is.False);
            cursor.Advance(0f, Record);
            Assert.That(cursor.Time, Is.EqualTo(0.75f));
            Assert.That(received, Is.EqualTo(new[] { "A", "C", "C" }));
        }

        [Test]
        public void OverridesAreLocalAndCanExitLoopSequentiallyOrStopAtBoundary()
        {
            montage.Configure(tracks, new[]
            {
                new MontageSection("Repeat", 0.25f, "Repeat"),
                new MontageSection("Finish", 0.5f)
            }, new[]
            {
                new MontageNotify("Again", 0.25f),
                new MontageNotify("Done", 0.5f)
            });
            var first = new MontageCursor(montage, "Repeat");
            var second = new MontageCursor(montage, "Repeat");
            Assert.That(first.RemainingTime, Is.EqualTo(float.PositiveInfinity));
            first.Advance(0.5f, Record);
            Assert.That(received, Is.EqualTo(new[] { "Again", "Again", "Again" }));
            Assert.That(first.SetNextSection("Repeat", ""), Is.True);
            Assert.That(first.SetNextSection("Repeat", "Missing"), Is.False);
            Assert.That(first.RemainingTime, Is.EqualTo(0.75f));
            first.Advance(1f, Record);
            Assert.That(first.IsComplete, Is.True);
            Assert.That(received[3], Is.EqualTo("Done"));

            Assert.That(second.RemainingTime, Is.EqualTo(float.PositiveInfinity));
            Assert.That(second.SetNextSection("Repeat", "$end"), Is.True);
            second.Advance(1f, Record);
            Assert.That(second.IsComplete, Is.True);
            Assert.That(second.Time, Is.EqualTo(0.5f));
            Assert.That(received, Has.Count.EqualTo(5));
            Assert.That(received[4], Is.EqualTo("Again"));
        }

        [Test]
        public void JumpFromNotifyUsesRemainingDeltaOnNewRoute()
        {
            montage.Configure(tracks, new[] { new MontageSection("Exit", 0.75f) }, new[]
            {
                new MontageNotify("Jump", 0.125f),
                new MontageNotify("Skipped", 0.125f),
                new MontageNotify("Exit", 0.75f)
            });
            var cursor = new MontageCursor(montage);
            cursor.Advance(0.25f, marker =>
            {
                Record(marker);
                if (marker.Name == "Jump")
                    cursor.JumpToSection("Exit");
            });
            Assert.That(cursor.Time, Is.EqualTo(0.875f));
            Assert.That(received, Is.EqualTo(new[] { "Jump", "Exit" }));
        }

        [Test]
        public void SilentCycleHandlesLargeDeltaAndCanBeRerouted()
        {
            montage.Configure(tracks, new[]
            {
                new MontageSection("A", 0f),
                new MontageSection("B", 0.25f, "A"),
                new MontageSection("C", 0.5f)
            }, new[] { new MontageNotify("C", 0.5f) });
            var cursor = new MontageCursor(montage);
            cursor.Advance(1000000.375f, Record);
            Assert.That(cursor.CurrentSection, Is.EqualTo("B"));
            Assert.That(cursor.Time, Is.EqualTo(0.375f));
            Assert.That(received, Is.Empty);
            cursor.SetNextSection("B", "C");
            Assert.That(cursor.RemainingTime, Is.EqualTo(0.625f));
            cursor.Advance(0.625f, Record);
            Assert.That(cursor.IsComplete, Is.True);
            Assert.That(received, Is.EqualTo(new[] { "C" }));
        }

        [Test]
        public void SeekScrubsPastLoopAndRearmsOnlyMarkersAtOrAfterTheNewPosition()
        {
            montage.Configure(tracks, new[]
            {
                new MontageSection("Loop", 0.25f, "Loop"),
                new MontageSection("Exit", 0.75f)
            }, new[]
            {
                new MontageNotify("Skipped", 0.5f),
                new MontageNotify("Exit", 0.75f)
            });
            var cursor = new MontageCursor(montage);
            cursor.Seek(0.75f);
            Assert.That(cursor.CurrentSection, Is.EqualTo("Exit"));
            cursor.Advance(0f, Record);
            Assert.That(received, Is.EqualTo(new[] { "Exit" }));
            cursor.Seek(2f);
            Assert.That(cursor.IsComplete, Is.True);
            cursor.Seek(-1f);
            Assert.That(cursor.CurrentSection, Is.Empty);
            Assert.That(cursor.IsComplete, Is.False);
            Assert.That(cursor.Time, Is.Zero);
        }

        [Test]
        public void FrameStepsMatchOneLongStepForFractionalBoundaries()
        {
            montage.Configure(tracks, new[]
            {
                new MontageSection("A", 0f, "A"),
                new MontageSection("B", 0.1f)
            }, new[] { new MontageNotify("A", 0f) });
            var cursor = new MontageCursor(montage);
            cursor.Advance(1f, Record);
            Assert.That(received, Has.Count.EqualTo(11));
            received.Clear();
            cursor = new MontageCursor(montage);
            for (int i = 0; i < 60; i++)
                cursor.Advance(1f / 60f, Record);
            Assert.That(received, Has.Count.EqualTo(11));
            Assert.That(cursor.Time, Is.EqualTo(0f).Within(0.000001f));
        }
    }
}
