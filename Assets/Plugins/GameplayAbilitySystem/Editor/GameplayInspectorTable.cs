using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using GameplayAbilitySystem.Attributes;
using GameplayAbilitySystem.Effects;

namespace GameplayAbilitySystem.Editor
{
    // Snapshot only the visible tab so a grant or timer can't disappear between IMGUI Layout and Repaint.
    internal sealed class GameplayInspectorTable
    {
        internal enum Tab
        {
            Attributes,
            Effects,
            OwnedTags,
            Abilities
        }

        internal struct Row
        {
            public string Name;
            public string Detail;
            public string Tooltip;
            public string Middle;
            public string Value;
            public bool Muted;
            public bool Active;
            public float TimeFraction;
        }

        public readonly List<Row> Rows = new();
        public (string Name, string Middle, string Value) Columns { get; private set; }
        public string Summary { get; private set; }
        public string EmptyMessage { get; private set; }

        public void Read(AbilitySystemComponent owner, Tab tab)
        {
            Rows.Clear();
            switch (tab)
            {
                case Tab.Attributes:
                    ReadAttributes(owner.AttributeSet);
                    break;
                case Tab.Effects:
                    ReadEffects(owner);
                    break;
                case Tab.OwnedTags:
                    ReadTags(owner.OwnedTags);
                    break;
                case Tab.Abilities:
                    ReadAbilities(owner);
                    break;
            }
        }

        private void ReadAttributes(AttributeSet attributes)
        {
            Columns = ("Attribute", null, "Current");
            EmptyMessage = "This object has no initialized attributes.";
            bool hasRoot = GameplayTagManager.RequestTag("Attribute", out var root);
            foreach (var tag in GameplayTagManager.GetAllTags())
            {
                string value;
                try
                {
                    bool present = attributes.TryGetValue(tag, out float current);
                    if (!present && (!hasRoot || tag == root || !tag.IsChildOf(root)))
                        continue;
                    value = present ? current.ToString("G7", CultureInfo.InvariantCulture) : null;
                }
                catch (InvalidOperationException exception)
                {
                    Rows.Add(new Row { Name = tag.Name, Value = "Error", Tooltip = exception.Message });
                    continue;
                }

                Rows.Add(new Row { Name = tag.Name, Value = value ?? "—", Muted = value == null, Tooltip = tag.Description });
            }
            Summary = $"{Rows.Count(row => !row.Muted)} / {Rows.Count} assigned     —  Not set";
        }

        private void ReadEffects(AbilitySystemComponent owner)
        {
            Columns = ("Gameplay Effect", "Duration", "Remaining");
            EmptyMessage = "No active effects. Instant effects do not stay on the owner.";
            int timed = 0;
            foreach (var effect in owner.ActiveGameplayEffects)
            {
                bool infinite = effect.Lifetime == GameplayEffectLifetime.Infinite;
                if (!infinite)
                    timed++;

                Rows.Add(new Row
                {
                    Name = effect.Definition != null ? effect.Definition.name : "Missing effect",
                    Detail = effect.GrantedTags.IsEmpty ? null :
                        string.Join(", ", effect.GrantedTags.GetExplicitTags().Select(tag => tag.Name)),
                    Tooltip = $"Instance  {effect.Handle}",
                    Middle = infinite ? "Infinite" : Seconds(effect.DurationSeconds),
                    Value = infinite ? "—" : Seconds(effect.RemainingSeconds),
                    TimeFraction = infinite ? 0 : (float)(effect.RemainingSeconds / effect.DurationSeconds)
                });
            }
            Summary = $"{Rows.Count} active     {timed} timed     {Rows.Count - timed} infinite";
        }

        private void ReadTags(IReadOnlyGameplayTagCountContainer tags)
        {
            Columns = ("Owned Gameplay Tag", "Direct", "Total");
            EmptyMessage = "This owner has no gameplay tags.";
            foreach (var tag in tags.GetTags())
            {
                int direct = tags.GetExplicitTagCount(tag);
                Rows.Add(new Row
                {
                    Name = tag.Name,
                    Middle = direct.ToString(),
                    Value = tags.GetTagCount(tag).ToString(),
                    Muted = direct == 0,
                    Tooltip = tag.Description + "\nDirect counts grants of this tag. Total includes child tags."
                });
            }
            Rows.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            Summary = $"{tags.ExplicitTagCount} direct     {Rows.Count} including parents";
        }

        private void ReadAbilities(AbilitySystemComponent owner)
        {
            Columns = ("Granted Ability", "State", "Cooldown");
            EmptyMessage = "No abilities granted to this owner.";
            int active = 0;
            foreach (var spec in owner.ActivatableAbilities)
            {
                var ability = spec.Ability;
                var activation = spec.Activation;
                string detail = $"Lv. {spec.Level}";
                if (ability != null && ability.AbilityTag.IsValid && !ability.AbilityTag.IsNone)
                    detail += "  ·  " + ability.AbilityTag.Name;

                // Activation checks require a target and can run user code. Inspect the grant without calling them.
                string cooldown = "—";
                if (ability != null && owner.IsAbilityOnCooldown(spec.Handle))
                {
                    double remaining = owner.GetCooldownTimeRemaining(spec.Handle);
                    cooldown = remaining > 0 ? Seconds(remaining) : "Tag only";
                }

                if (spec.IsActive)
                    active++;
                string tooltip = activation?.Target == null ? "" : activation.Target == owner ? "Target  Self" : "Target  Other";
                if (activation?.IsCommitted == true)
                    tooltip += "\nCommitted";
                Rows.Add(new Row
                {
                    Name = ability != null ? ability.name : "Missing ability",
                    Detail = detail,
                    Middle = spec.IsActive ? "Active" : "Inactive",
                    Active = spec.IsActive,
                    Value = cooldown,
                    Tooltip = tooltip
                });
            }
            Summary = $"{Rows.Count} granted     {active} active";
        }

        private static string Seconds(double seconds) => double.IsPositiveInfinity(seconds) ? "Infinite" :
            seconds < 0.1 ? "< 0.1 s" : seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s";
    }
}
