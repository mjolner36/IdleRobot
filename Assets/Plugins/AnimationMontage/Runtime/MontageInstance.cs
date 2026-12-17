using System;
using UnityEngine;

namespace AnimationMontages
{
    public enum MontageEndReason
    {
        Completed,
        Cancelled,
        Interrupted
    }

    /// <summary>One play request. Its links, elapsed time and callbacks belong to this instance only.</summary>
    public sealed class MontageInstance
    {
        private readonly MontagePlayer player;
        private readonly MontageCursor cursor;
        private readonly Action<MontageNotify> dispatch;
        private readonly string[] slots;
        private readonly float blendIn;
        private readonly float blendOut;
        private float elapsed;

        public event Action<MontageNotify> Notified;
        public event Action<MontageEndReason> Ended;

        internal MontageSampler Sampler { get; }
        public AnimationMontage Montage { get; }
        public object Owner { get; }
        public bool IsPlaying { get; private set; } = true;
        public string CurrentSection => cursor.CurrentSection;
        public float Time => cursor.Time;
        public float RemainingTime => cursor.RemainingTime;

        internal MontageInstance(MontagePlayer player, Animator animator, AnimationMontage montage,
            string startSection, object owner)
        {
            this.player = player;
            Montage = montage;
            Owner = owner;
            cursor = new MontageCursor(montage, startSection);
            dispatch = SendNotify;
            blendIn = montage.BlendIn;
            blendOut = montage.BlendOut;
            slots = new string[montage.Tracks.Count];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = montage.Tracks[i].Slot;
            Sampler = new MontageSampler(animator, montage, false);
            ApplyPose();
        }

        public bool UsesSlot(string slot) => Array.IndexOf(slots, slot) >= 0;

        internal bool Overlaps(MontageInstance other)
        {
            foreach (var slot in slots)
                if (other.UsesSlot(slot))
                    return true;
            return false;
        }

        public void Stop() => player.Finish(this, MontageEndReason.Cancelled);

        public bool JumpToSection(string name)
        {
            if (!IsPlaying || !cursor.JumpToSection(name))
                return false;

            ApplyPose();
            return true;
        }

        public bool SetNextSection(string from, string to) => IsPlaying && cursor.SetNextSection(from, to);

        internal void Advance(float deltaSeconds)
        {
            if (!IsPlaying)
                return;

            if (!Sampler.IsValid || !Montage)
            {
                Stop();
                return;
            }

            elapsed += deltaSeconds;
            cursor.Advance(deltaSeconds, Notified == null ? null : dispatch);
            if (!IsPlaying)
                return;

            if (cursor.IsComplete)
                player.Finish(this, MontageEndReason.Completed);
            else
                ApplyPose();
        }

        private void ApplyPose()
        {
            float weight = blendIn > 0f ? Mathf.Clamp01(elapsed / blendIn) : 1f;
            if (blendOut > 0f)
                weight = Mathf.Min(weight, cursor.RemainingTime / blendOut);
            Sampler.SetPose(cursor.Time, weight);
        }

        private void SendNotify(MontageNotify marker)
        {
            if (IsPlaying)
                Notified?.Invoke(marker);
        }

        internal void Release(MontageEndReason reason)
        {
            IsPlaying = false;
            cursor.Cancel();
            Sampler.Dispose();
            var callback = Ended;
            Ended = null;
            Notified = null;
            callback?.Invoke(reason);
        }
    }
}
