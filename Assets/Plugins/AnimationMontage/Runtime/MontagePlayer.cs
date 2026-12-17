using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimationMontages
{
    /// <summary>Own one player per Animator. Tick in Update and dispose when its owner is disabled.</summary>
    public sealed class MontagePlayer : IDisposable
    {
        private readonly Animator animator;
        private readonly List<MontageInstance> active = new();
        private readonly List<MontageInstance> frame = new();
        private bool stopping;
        private bool disposed;

        public int Count => active.Count;

        public MontagePlayer(Animator animator)
        {
            if (!animator)
                throw new ArgumentNullException(nameof(animator));
            this.animator = animator;
        }

        public bool CanPlay(AnimationMontage montage, string startSection = null)
        {
            return !disposed && !stopping && animator && animator.isActiveAndEnabled &&
                montage && montage.ValidationError == null &&
                (string.IsNullOrEmpty(startSection) || montage.HasSection(startSection));
        }

        public bool IsSlotActive(string slot)
        {
            foreach (var item in active)
                if (item.UsesSlot(slot))
                    return true;
            return false;
        }

        public MontageInstance FindByOwner(object owner)
        {
            foreach (var item in active)
                if (ReferenceEquals(item.Owner, owner))
                    return item;
            return null;
        }

        public MontageInstance Play(AnimationMontage montage, string startSection = null, object owner = null)
        {
            if (!CanPlay(montage, startSection))
                return null;

            var instance = new MontageInstance(this, animator, montage, startSection, owner);
            // Publish before callbacks. If a handler starts another montage, the newest request wins.
            var previous = active.ToArray();
            active.Add(instance);
            int order = 100;
            foreach (var item in active)
                order = item.Sampler.SetOrder(order);
            foreach (var item in previous)
                if (item.Overlaps(instance))
                    Finish(item, MontageEndReason.Interrupted);
            return instance.IsPlaying ? instance : null;
        }

        public void Tick(float deltaSeconds)
        {
            if (active.Count == 0 || frame.Count != 0)
                return;
            if (!animator || !animator.isActiveAndEnabled)
            {
                StopAll();
                return;
            }
            if (deltaSeconds < 0f || !float.IsFinite(deltaSeconds))
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

            // Notifies may start or stop other montages. New instances advance on the next frame.
            frame.AddRange(active);
            try
            {
                foreach (var item in frame)
                    item.Advance(deltaSeconds);
            }
            finally
            {
                frame.Clear();
            }
        }

        internal void Finish(MontageInstance instance, MontageEndReason reason)
        {
            if (!active.Remove(instance))
                return;

            if (animator && animator.isInitialized && instance.Sampler.IsValid)
                instance.Sampler.RestoreInputPose();
            instance.Release(reason);
        }

        public void StopAll()
        {
            if (stopping)
                return;

            stopping = true;
            List<Exception> errors = null;
            try
            {
                while (active.Count > 0)
                {
                    try
                    {
                        active[active.Count - 1].Stop();
                    }
                    catch (Exception error)
                    {
                        (errors ??= new()).Add(error);
                    }
                }
            }
            finally
            {
                stopping = false;
            }
            if (errors != null)
                throw new AggregateException("One or more montage stop handlers failed.", errors);
        }

        public void Dispose()
        {
            disposed = true;
            StopAll();
        }
    }
}
