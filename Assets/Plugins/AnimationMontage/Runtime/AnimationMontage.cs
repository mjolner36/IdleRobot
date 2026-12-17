using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimationMontages
{
    [Serializable]
    public sealed class MontageTrack
    {
        [SerializeField] private string slot = "FullBody";
        [SerializeField] private AnimationClip clip;
        [SerializeField] private AvatarMask mask;

        public string Slot => slot;
        public AnimationClip Clip => clip;
        public AvatarMask Mask => mask;

        public MontageTrack(string slot, AnimationClip clip, AvatarMask mask = null)
        {
            this.slot = slot;
            this.clip = clip;
            this.mask = mask;
        }
    }

    [Serializable]
    public sealed class MontageSection
    {
        [SerializeField] private string name;
        [SerializeField, Min(0f)] private float time;
        [SerializeField, Tooltip("Empty follows the timeline. Use a section name to jump or $end to finish.")]
        private string next;

        public string Name => name;
        public float Time => time;
        public string Next => next;

        public MontageSection(string name, float time, string next = "")
        {
            this.name = name;
            this.time = time;
            this.next = next;
        }
    }

    [Serializable]
    public sealed class MontageNotify
    {
        [SerializeField] private string name;
        [SerializeField, Min(0f)] private float time;

        public string Name => name;
        public float Time => time;

        public MontageNotify(string name, float time)
        {
            this.name = name;
            this.time = time;
        }
    }

    [CreateAssetMenu(menuName = "Animation/Animation Montage", fileName = "AM_NewMontage")]
    public sealed class AnimationMontage : ScriptableObject
    {
        [SerializeField, Min(.001f)] private float playRate = 1f;
        [SerializeField, Min(0f)] private float blendIn = .05f;
        [SerializeField, Min(0f)] private float blendOut = .05f;
        [SerializeField] private List<MontageTrack> tracks = new();
        [SerializeField] private List<MontageSection> sections = new();
        [SerializeField] private List<MontageNotify> notifies = new();

#if UNITY_EDITOR
        [SerializeField] private GameObject previewPrefab;
        public GameObject PreviewPrefab => previewPrefab;
#endif

        public float PlayRate => playRate;
        public float BlendIn => blendIn;
        public float BlendOut => blendOut;
        public IReadOnlyList<MontageTrack> Tracks => tracks;
        public IReadOnlyList<MontageSection> Sections => sections;
        public IReadOnlyList<MontageNotify> Notifies => notifies;

        public float Duration
        {
            get
            {
                float duration = 0f;
                foreach (var track in tracks)
                    if (track?.Clip)
                        duration = Mathf.Max(duration, track.Clip.length);
                return duration;
            }
        }

        public string ValidationError
        {
            get
            {
                if (!float.IsFinite(playRate) || playRate <= 0f)
                    return "Play rate must be positive.";
                if (!float.IsFinite(blendIn) || !float.IsFinite(blendOut) || blendIn < 0f || blendOut < 0f)
                    return "Blend times must be finite and non-negative.";
                if (tracks.Count == 0)
                    return "Add a slot and assign an animation clip.";

                for (int i = 0; i < tracks.Count; i++)
                {
                    var track = tracks[i];
                    if (string.IsNullOrWhiteSpace(track?.Slot))
                        return $"Name slot {i + 1}.";
                    if (!track.Clip || track.Clip.legacy || track.Clip.length <= 0f)
                        return $"Assign a non-legacy clip with a positive duration to '{track.Slot}'.";
                    for (int j = 0; j < i; j++)
                        if (track.Slot == tracks[j].Slot)
                            return $"Duplicate slot '{track.Slot}'.";
                }

                float duration = Duration;
                for (int i = 0; i < sections.Count; i++)
                {
                    var section = sections[i];
                    if (string.IsNullOrWhiteSpace(section?.Name) || section.Name == "$end")
                        return $"Name section {i + 1}. '$end' is reserved.";
                    if (!float.IsFinite(section.Time) || section.Time < 0f || section.Time >= duration)
                        return $"Section '{section.Name}' must start before the end of the montage.";
                    for (int j = 0; j < i; j++)
                    {
                        if (section.Name == sections[j].Name)
                            return $"Duplicate section '{section.Name}'.";
                        if (section.Time == sections[j].Time)
                            return $"Sections '{section.Name}' and '{sections[j].Name}' have the same start.";
                    }
                    if (!string.IsNullOrEmpty(section.Next) && section.Next != "$end" && !HasSection(section.Next))
                        return $"Section '{section.Name}' points to missing section '{section.Next}'.";
                }

                foreach (var marker in notifies)
                {
                    if (string.IsNullOrWhiteSpace(marker?.Name))
                        return "Name every notify.";
                    if (!float.IsFinite(marker.Time) || marker.Time < 0f || marker.Time > duration)
                        return $"Notify '{marker.Name}' falls outside the montage.";
                }
                return null;
            }
        }

        public bool HasSection(string name)
        {
            foreach (var section in sections)
                if (section?.Name == name)
                    return true;
            return false;
        }

        public void Configure(MontageTrack[] tracks, MontageSection[] sections = null,
            MontageNotify[] notifies = null, float playRate = 1f, float blendIn = .05f, float blendOut = .05f)
        {
            this.tracks = tracks == null ? new() : new(tracks);
            this.sections = sections == null ? new() : new(sections);
            this.notifies = notifies == null ? new() : new(notifies);
            this.playRate = playRate;
            this.blendIn = blendIn;
            this.blendOut = blendOut;
        }
    }
}
