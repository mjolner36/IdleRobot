using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace AnimationMontages
{
    /// <summary>Samples a shared timeline on one Animator. Preview sampling never sends montage notifies.</summary>
    public sealed class MontageSampler : IDisposable
    {
        private PlayableGraph graph;
        private readonly AnimationPlayableOutput[] outputs;
        private readonly AnimationClipPlayable[] clips;
        private readonly float[] ends;

        internal bool IsValid => graph.IsValid();

        public MontageSampler(Animator animator, AnimationMontage montage) : this(animator, montage, true)
        {
        }

        internal MontageSampler(Animator animator, AnimationMontage montage, bool manual)
        {
            if (!animator)
                throw new ArgumentNullException(nameof(animator));
            if (!montage)
                throw new ArgumentNullException(nameof(montage));
            if (montage.ValidationError is string error)
                throw new ArgumentException(error, nameof(montage));

            int count = montage.Tracks.Count;
            outputs = new AnimationPlayableOutput[count];
            clips = new AnimationClipPlayable[count];
            ends = new float[count];
            graph = PlayableGraph.Create(montage.name);
            try
            {
                graph.SetTimeUpdateMode(manual ? DirectorUpdateMode.Manual : DirectorUpdateMode.GameTime);
                for (int i = 0; i < count; i++)
                {
                    var track = montage.Tracks[i];
                    var clip = track.Clip;
                    // Looping source clips would wrap to frame zero when held at their exact end.
                    ends[i] = clip.isLooping ? Mathf.Max(0f, clip.length - .00001f) : clip.length;
                    clips[i] = AnimationClipPlayable.Create(graph, clip);
                    clips[i].SetSpeed(0);
                    var layer = AnimationLayerMixerPlayable.Create(graph, 1, false);
                    layer.ConnectInput(0, clips[i], 0, 1f);
                    if (track.Mask)
                        layer.SetLayerMaskFromAvatarMask(0, track.Mask);

                    // Preserve the Animator controller and earlier slots, including their unmasked joints.
                    outputs[i] = AnimationPlayableOutput.Create(graph, track.Slot, animator);
                    outputs[i].SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
                    outputs[i].SetSourcePlayable(layer);
                    outputs[i].SetWeight(0f);
                }
                SetOrder(100);
                graph.Play();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal int SetOrder(int order)
        {
            foreach (var output in outputs)
                output.SetSortingOrder((ushort)order++);
            return order;
        }

        internal void SetPose(float time, float weight)
        {
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].SetTime(Mathf.Clamp(time, 0f, ends[i]));
                outputs[i].SetWeight(weight);
            }
        }

        public void Sample(float time)
        {
            SetPose(time, 1f);
            graph.Evaluate(0f);
        }

        internal void RestoreInputPose()
        {
            // Removing an output alone leaves joints unkeyed by the controller in their last pose.
            // Evaluate just this graph with zero influence so sibling slots keep their current pose.
            foreach (var output in outputs)
                output.SetWeight(0f);
            graph.Evaluate(0f);
        }

        public void Dispose()
        {
            if (graph.IsValid())
                graph.Destroy();
        }
    }
}
