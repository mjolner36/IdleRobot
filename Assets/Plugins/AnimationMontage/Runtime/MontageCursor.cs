using System;
using System.Linq;

namespace AnimationMontages
{
    /// <summary>One playback of a montage. Section links can change without modifying the asset.</summary>
    public sealed class MontageCursor
    {
        private readonly MontageSection[] sections;
        private readonly MontageNotify[] notifies;
        private readonly int[] links;
        private readonly float duration;
        private readonly float playRate;
        private int section = -1;
        private int nextNotify;
        private double time;

        public float Time => (float)time;
        public bool IsComplete { get; private set; }
        public string CurrentSection => section < 0 ? string.Empty : sections[section].Name;

        /// <summary>Seconds at the configured speed. A looping route has no scheduled end.</summary>
        public float RemainingTime
        {
            get
            {
                if (IsComplete)
                    return 0f;

                double seconds = EndTime(section) - time + RouteLength(Next(section));
                return (float)(seconds / playRate);
            }
        }

        public MontageCursor(AnimationMontage montage, string startSection = null)
        {
            if (!montage)
                throw new ArgumentNullException(nameof(montage));
            if (montage.ValidationError is string error)
                throw new ArgumentException(error, nameof(montage));

            duration = montage.Duration;
            playRate = montage.PlayRate;
            sections = montage.Sections.OrderBy(s => s.Time).ToArray();
            // Stable sorting keeps authored order for simultaneous events.
            notifies = montage.Notifies.OrderBy(n => n.Time).ToArray();
            links = new int[sections.Length];
            for (int i = 0; i < sections.Length; i++)
                links[i] = ResolveLink(i, sections[i].Next);

            if (!string.IsNullOrEmpty(startSection))
            {
                if (!JumpToSection(startSection))
                    throw new ArgumentException($"Unknown section '{startSection}'.", nameof(startSection));
            }
            else if (sections.Length > 0 && sections[0].Time == 0f)
            {
                Enter(0);
            }
        }

        // Cancellation can occur inside a notify before Advance has consumed the frame.
        internal void Cancel() => IsComplete = true;

        public bool JumpToSection(string name)
        {
            int destination = FindSection(name);
            if (destination < 0)
                return false;

            Enter(destination);
            return true;
        }

        /// <summary>Scrub the source timeline without following section links or firing skipped notifies.</summary>
        public void Seek(float time)
        {
            if (float.IsNaN(time))
                throw new ArgumentOutOfRangeException(nameof(time));

            float target = Math.Clamp(time, 0f, duration);
            int index = -1;
            while (index + 1 < sections.Length && sections[index + 1].Time <= target)
                index++;
            SetPosition(index, target);
        }

        public bool SetNextSection(string from, string to)
        {
            int source = FindSection(from);
            if (source < 0)
                return false;

            int destination = ResolveLink(source, to);
            if (destination < 0)
                return false;

            links[source] = destination;
            return true;
        }

        /// <summary>Dispatch entry notifies even for a zero step. Only the entered section owns its start time.</summary>
        public void Advance(float deltaSeconds, Action<MontageNotify> notify = null)
        {
            if (deltaSeconds < 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

            double remaining = (double)deltaSeconds * playRate;
            double tolerance = Math.Min(duration, remaining) * 1e-6;
            int silentTransitions = 0;
            int stalledSteps = 0;
            while (!IsComplete)
            {
                float end = EndTime(section);
                var marker = nextNotify < notifies.Length ? notifies[nextNotify] : null;
                bool dispatch = marker != null && (marker.Time < end || end == duration);
                double boundary = dispatch ? marker.Time : end;
                double step = boundary - time;
                if (step > remaining && (remaining == 0d || step - remaining > tolerance))
                {
                    time += remaining;
                    return;
                }

                double previous = remaining;
                remaining = Math.Max(0d, remaining - step);
                if (remaining < previous)
                    stalledSteps = 0;
                else if (++stalledSteps > notifies.Length + sections.Length + 1)
                    throw new InvalidOperationException("Montage playback cannot advance. Check notify jumps and section links.");

                time = boundary;
                if (dispatch)
                {
                    // The callback may jump elsewhere. Re-read the cursor before consuming any more time.
                    nextNotify++;
                    if (notify != null)
                    {
                        silentTransitions = 0;
                        notify(marker);
                    }
                    continue;
                }

                int destination = Next(section);
                if (destination == sections.Length)
                {
                    IsComplete = true;
                    return;
                }

                Enter(destination);
                if (++silentTransitions > sections.Length)
                {
                    // At least one entire cycle passed without a callback. Skip any more full laps.
                    double period = RouteLength(section, section);
                    if (period <= 0d)
                        throw new InvalidOperationException("Montage sections form a zero-length cycle.");
                    remaining %= period;
                    silentTransitions = 0;
                }
            }
        }

        private void Enter(int index) => SetPosition(index, sections[index].Time);

        private void SetPosition(int index, float target)
        {
            section = index;
            time = target;
            IsComplete = target == duration;
            int low = 0;
            int high = notifies.Length;
            while (low < high)
            {
                int mid = low + (high - low) / 2;
                if (notifies[mid].Time < time)
                    low = mid + 1;
                else
                    high = mid;
            }
            nextNotify = low;
        }

        private int FindSection(string name)
        {
            for (int i = 0; i < sections.Length; i++)
                if (sections[i].Name == name)
                    return i;
            return -1;
        }

        private int ResolveLink(int index, string name)
        {
            if (string.IsNullOrEmpty(name))
                return index + 1;
            return name == "$end" ? sections.Length : FindSection(name);
        }

        private float EndTime(int index) => index + 1 < sections.Length ? sections[index + 1].Time : duration;
        private int Next(int index) => index < 0 ? 0 : links[index];

        private double RouteLength(int index, int stop = -1)
        {
            double seconds = 0d;
            for (int count = 0; index < sections.Length; count++)
            {
                if (count >= sections.Length)
                    return double.PositiveInfinity;
                seconds += (double)EndTime(index) - sections[index].Time;
                index = Next(index);
                if (index == stop)
                    break;
            }
            return seconds;
        }
    }
}
