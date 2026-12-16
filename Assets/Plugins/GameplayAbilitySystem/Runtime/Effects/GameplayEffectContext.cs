using BandoWare.GameplayTags;

namespace GameplayAbilitySystem.Effects
{
    /// <summary>Snapshot of source and target tags for a modifier query.</summary>
#if UNITY_7000_0_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class GameplayEffectContext
    {
        internal static GameplayEffectContext Empty { get; } = new();

        public IReadOnlyGameplayTagContainer SourceTags { get; }
        public IReadOnlyGameplayTagContainer TargetTags { get; }

        public GameplayEffectContext(
            IReadOnlyGameplayTagContainer sourceTags = null,
            IReadOnlyGameplayTagContainer targetTags = null)
            : this(sourceTags, targetTags, snapshot: true)
        {
        }

        private GameplayEffectContext(IReadOnlyGameplayTagContainer sourceTags,
            IReadOnlyGameplayTagContainer targetTags, bool snapshot)
        {
            SourceTags = snapshot ? SnapshotTags(sourceTags) : sourceTags;
            TargetTags = snapshot ? SnapshotTags(targetTags) : targetTags;
        }

        // Internal attribute queries read the current state without allocating a snapshot per query.
        internal static GameplayEffectContext ForOwner(IReadOnlyGameplayTagContainer tags) =>
            new(tags, tags, snapshot: false);

        internal static GameplayEffectContext Capture(GameplayEffectContext context,
            IReadOnlyGameplayTagContainer source, IReadOnlyGameplayTagContainer target)
        {
            if ((source == null || source.IsEmpty) && target.IsEmpty)
                return context ?? Empty;

            var sourceTags = SnapshotTags(source);
            var targetTags = SnapshotTags(target);
            if (context != null)
            {
                sourceTags.AddTags(context.SourceTags);
                targetTags.AddTags(context.TargetTags);
            }
            return new GameplayEffectContext(sourceTags, targetTags, snapshot: false);
        }

        // Execution queries can borrow a working set of source tags without copying it.
        internal GameplayEffectContext(GameplayEffectContext original, GameplayTagContainer sourceTags)
        {
            SourceTags = sourceTags;
            TargetTags = original.TargetTags;
        }

        internal static GameplayTagContainer SnapshotTags(IReadOnlyGameplayTagContainer tags)
        {
            return tags == null ? new GameplayTagContainer() : new GameplayTagContainer(tags);
        }

        internal static GameplayTagRequirements SnapshotRequirements(GameplayTagRequirements requirements) =>
            requirements.IsEmpty ? default : new GameplayTagRequirements(
                SnapshotTags(requirements.ForbiddenTags), SnapshotTags(requirements.RequiredTags));
    }
}
