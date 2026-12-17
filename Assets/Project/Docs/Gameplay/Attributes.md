# Attributes and effects in IdleRobots

The system runs locally. As in [Unreal GAS](https://dev.epicgames.com/documentation/unreal-engine/gameplay-effects-for-the-gameplay-ability-system-in-unreal-engine), the Ability System Component (ASC) applies effects. In IdleRobots, tags identify attributes. The system calculates the final value for each query, so the same `Attribute.Damage` attribute can grant different bonuses to cold and fire damage.

## Game and plugin responsibilities

The [Gameplay Ability System plugin](../../../Plugins/GameplayAbilitySystem/README.md) provides shared logic in the `GameplayAbilitySystem` assembly and Unity tools in `GameplayAbilitySystem.Editor`. Both assemblies use `BandoWare.GameplayTags`. In game code, import the `GameplayAbilitySystem.Abilities`, `GameplayAbilitySystem.Attributes` and `GameplayAbilitySystem.Effects` namespaces as needed.

Characters and damage rules belong to the `Idle.Gameplay` assembly. Their code lives in [Scripts/Gameplay](../../Scripts/Gameplay/) and their settings in [Data/Gameplay](../../Data/Gameplay/). Add game rules by deriving classes and assigning assets. Keep the plugin independent of the game assembly.

## State ownership

| Type | Responsibility |
| --- | --- |
| [AbilitySystemComponent](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/AbilitySystemComponent.cs) | Manages [abilities](Abilities.md), applies effects to itself or a target, exposes the `AttributeSet` and updates the effects container when you call `Tick`. |
| [AttributeSet](../../../Plugins/GameplayAbilitySystem/Runtime/Attributes/AttributeSet.cs) | Tracks permanent contributions and resource spending by tag. Applies active modifiers when reading a value. |
| [ActiveGameplayEffectsContainer](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/ActiveGameplayEffectsContainer.cs) | Executes instant effects, stores active instances and timers, and handles reapplication and removal. |
| [AttributeAggregator](../../../Plugins/GameplayAbilitySystem/Runtime/Attributes/AttributeAggregator.cs) | Collects active modifiers for one tag in application order. Checks source and target conditions for each query. |
| [GameplayEffect](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/GameplayEffect.cs) | A shared ScriptableObject that holds effect settings. Store these assets in [Data/Gameplay/Effects](../../Data/Gameplay/Effects/). |
| [GameplayEffectSpec](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/GameplayEffectSpec.cs) | Represents one application. Captures magnitudes, conditions, tags and hit parameters. The calculation reads attribute values at execution time. |
| [GameplayEffectContext](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/GameplayEffectContext.cs) | Captures source and target tags for condition checks. |

## Inspecting the ASC in Unity

1. Open [Tools → Gameplay Attributes](../../../Plugins/GameplayAbilitySystem/Editor/GameplayAttributesWindow.cs) and enter Play Mode. Values remain visible while the game is paused.
2. Select a character or one of its children in the Scene view or Hierarchy. You can also drag the object into the top field or find it in the **Scene Objects** list, which includes inactive objects.
3. Enable **Lock** to keep tracking the same character when the selection changes. **Ping Provider** highlights the nearest object in the Hierarchy with a component that returns the ASC. For a model under the player, that component is `PlayerCharacter`.

All tabs share the selected object and the **Lock** setting. Each tab keeps its own search query.

| Tab | Contents |
| --- | --- |
| **Attributes** | **Current** shows the result of `AttributeSet.TryGetValue` with the owner's tags, active effects and resource spending. **Assigned only** hides unassigned attributes (`—`) and keeps zero values visible. The query for `Attribute.Damage` has no base value or tags for a particular [hit](Damage.md). |
| **Effects** | Each active effect instance, its `Granted Tags`, duration and time remaining. Effects without an expiry show `Infinite`. The list excludes instant effects. Hover over a row to see its instance ID. |
| **Owned Tags** | **Direct** counts grants of the exact tag. **Total** also counts grants of child tags. **Direct only** hides parents whose direct count is zero. |
| **Abilities** | Each [ability grant](Abilities.md) with its level, tag, state and cooldown. `Inactive` means no activation is in progress. `Tag only` means a cooldown tag blocks the ability without a corresponding effect timer. |

The window is read-only. It reads from `AttributeSet`, `ActiveGameplayEffects`, `OwnedTags` and `ActivatableAbilities`. If the object list is empty, check the loaded scenes for components that implement `IAbilitySystemInterface`.

## Using the ASC

`NPCCharacter` creates its own ASC. `PlayerCharacter` returns the ASC from `PlayerState`. Use `IAbilitySystemInterface.GetAbilitySystemComponent()` for both. When an ASC applies an effect to itself, it serves as both source and target.

Use `GiveAbility` to grant an ability to its owner. The target stores the active effect. For example, an attacker can [prepare and cancel a hit](Abilities.md#first-attack-with-ga_coldstrike). You can apply initial stats and permanent bonuses directly through the ASC.

In the example below, `character` is a newly created character, `initialLife` is an [instant health effect](#initial-health) and `buff` is a temporary bonus. Keep `effectHandle` until you remove the buff.

```csharp
var asc = character.GetAbilitySystemComponent();
asc.ApplyGameplayEffectToSelf(initialLife);  // Instant
var effectHandle = asc.ApplyGameplayEffectToSelf(buff);
var life = GameplayTagManager.RequestTag("Attribute.CurrentLife");
asc.AttributeSet.TryGetValue(life, out float currentLife);
asc.RemoveActiveGameplayEffect(effectHandle);
```

To apply an effect to another target, call `source.ApplyGameplayEffectToTarget(effect, target)`. Both participants are ASCs. The [hit example](Damage.md) shows how to pass magnitudes and tags. If you already have a `GameplayEffectSpec`, pass it to `ApplyGameplayEffectSpecToSelf` or `ApplyGameplayEffectSpecToTarget`.

To simulate the interaction without a scene, create one `new AbilitySystemComponent()` per participant. Call `asc.Tick(seconds)` for each participant. In a scene, `PlayerState` and `NPCCharacter` call this method from `Update` with `Time.deltaTime`.

## Owned tags

The [ASC](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/AbilitySystemComponent.Tags.cs) combines tags from three sources. The `OwnedTags` property provides read access. Each source contributes to the counts of the tag and its parents.

| Source | Grant and removal |
| --- | --- |
| Game code | Pair each `AddLooseGameplayTag(tag)` call with `RemoveLooseGameplayTag(tag)`. This method can only remove loose tags. Tags from effects and abilities keep their counts. |
| Active effect | Set **Granted Tags** on a `Duration` or `Infinite` effect. The tag lasts until the effect expires or you remove it. An effect can grant tags alone. |
| Active ability | Set **Activation Owned Tags** in the [ability settings](Abilities.md#tags-and-blocking). The contribution ends when the activation finishes or you cancel it. |

```csharp
var stun = GameplayTagManager.RequestTag("State.Stunned");
asc.AddLooseGameplayTag(stun);
bool stunned = asc.HasMatchingGameplayTag(stun);
int sources = asc.GetGameplayTagCount(stun);
asc.RemoveLooseGameplayTag(stun);
```

If two effects grant a stun, removing the first reduces the count from 2 to 1. `HasMatchingGameplayTag(stun)` still returns true. A query for the parent `State` also counts `State.Casting`. For the direct count of one tag, use `asc.OwnedTags.GetExplicitTagCount(stun)`.

## Adding a tag

Exit Play Mode and open **Tools → Gameplay Tags → + Add Tag**. Enter the full name in `Name`, for example `Attribute.Armor`, and optionally fill in `Comment`. In `Source File`, select an existing file or `New File`. Click **Add**. The tool creates parent branches automatically. The new tag is immediately available in the Inspector.

To add a child tag, click **+** to the right of **Edit** on the parent's row. The form appends a period to the parent's name. For example, to create `DamageType.Elemental.Arcane`, click **+** next to `DamageType.Elemental`, type `Arcane` and click **Add**. The default `Source File` is the parent's file or the first file the tool finds for its children. You can choose a different file.

In [ProjectSettings/GameplayTags](../../../../ProjectSettings/GameplayTags/), `Attributes.json` holds attributes, `DamageTypes.json` holds damage types and `Combat.json` holds attack, ability and parameter tags. Search matches the full tag name and the file name. Before using **− → Delete**, check for references in effects and code.

If **Reload Scripts** appears at the bottom of the window, click it once after all edits and before entering Play Mode. This refreshes tag references in loaded assets when Domain Reload is disabled.

## Renaming tags and editing comments

In **Tools → Gameplay Tags**, click **Edit** on a row or double-click a tag. The form opens below the search field. You can still filter and scroll the tree below it. Change the full name in `Name` or the description in `Comment`. Click **Save** to apply the changes or **Cancel** to discard them.

When you rename a branch, the form shows how many child tags will also change. If multiple JSON files declare the same tag, the tool updates every declaration. Edit tags declared in C# directly in code.

For example, after renaming `Attribute.Armor` to `Attribute.Plating`, calling `GameplayTagManager.RequestTag` with either name returns the same tag named `Attribute.Plating`. The old name stays in `FormerNames` alongside the new name. Keep this list while code, assets or saved games still reference old names. To restore the previous name, use **Edit** again.

Redirects apply when the editor or game loads individual tags and tag containers. A string comparison such as `tag.Name == "Attribute.Armor"` still checks the old text. Compare the tags themselves. If you move a tag to a different parent, review effect conditions that depend on the hierarchy.

## Creating an effect

1. Check the required tag in [GameplayTags](../../../../ProjectSettings/GameplayTags/). Use the `Attribute.*` branch for a new attribute.
2. In the effects folder, choose **Create → Gameplay → Gameplay Effect**. Give the asset a name starting with `GE_`.
3. Choose a lifetime. In **Modifiers**, set the attribute and operation. For **Magnitude Source → Constant**, enter the amount in **Magnitude**. For **Set By Caller**, pass the amount in a dictionary keyed by the attribute's own tag.
4. For a conditional bonus, set source or target requirements. All required tags must be present and all blocked tags must be absent. The cold damage tag `DamageType.Elemental.Cold` satisfies a requirement for `DamageType.Elemental`.

## Initial health

For examples that start at 500 HP, create a separate effect such as `GE_InitialLife`. The project does not yet include an initial health asset.

| Inspector field | Value |
| --- | --- |
| **Lifetime** | `Instant` |
| **Modifiers** | One entry |
| **Attribute** | `Attribute.CurrentLife` |
| **Operation** | `Flat` |
| **Magnitude Source** | `Constant` |
| **Magnitude** | `500` |

Leave the tag requirements and the **Execution Calculations** list empty. Apply the effect once when creating the target with `target.ApplyGameplayEffectToSelf(initialLife)`. Each further application adds another 500 HP. `Attribute.MaximumLife` currently neither sets initial health nor caps it.

## Effect lifetime

| Mode | Behavior |
| --- | --- |
| `Instant` | Checks conditions once, adds permanent contributions and runs calculations. Returns an empty handle. |
| `Infinite` | Checks conditions each time a value is read. Stays active until removed. |
| `Duration` | Works like `Infinite` and expires on a timer. The duration must be finite and greater than zero. |

When you pass an asset, the ASC creates a new `GameplayEffectSpec`. The result of `effect.CreateSpec(...)` is valid for one application attempt. Create a fresh instance for each attack. The [GameplayAbilitySpec](Abilities.md#what-the-asc-stores) persists until you revoke the ability.

An instant effect commits changes to the target only after all calculations succeed. If the second operation fails, the first rolls back too.

**Asset Tags** and `dynamicAssetTags` describe an effect application. For example, an attack with `Attack.Melee` leaves the owner's permanent tags unchanged. Use **Granted Tags** for an ongoing status. An `Instant` effect cannot grant these tags.

When applying an instant effect, the ASC combines the tags owned by the source and target with the supplied `GameplayEffectContext`. Effect and ability tags contribute to the source side. Reading an attribute without a context uses the owner's tags for both sides. Passing a context directly to `TryGetValue` or `EvaluateWithBaseValue` uses the tags for that query.

## Formula and precedence

The [modifier calculation](../../../Plugins/GameplayAbilitySystem/Runtime/Attributes/AttributeModifierTotals.cs) groups modifiers much like [Path of Exile](https://www.poewiki.net/wiki/Damage#Damage_calculation). The plugin sets the multiplier limits and the precedence of `Override`.

```text
normal value = (base + Σ Flat) × max(0, 1 + Σ Increased) × Π max(0, 1 + Moreᵢ) / divisor
divisor = 1 + Σ DivideAdditive. If the result is zero or negative, use 1.
```

| Operation | Inspector value | Result |
| --- | --- | --- |
| `Flat` | 20 | Adds 20 units to the base value. |
| `Increased` | 0.30 and −0.10 | Sums the fractions and multiplies by 1.20. |
| `More` | 0.50 and −0.20 | Multiplies by 1.50 and then by 0.80. |
| `DivideAdditive` | 0.25 and 0.75 | Divides by 2. Use this to shorten a wait time. |
| `Override` | 42, layer 5 | Replaces the formula result with 42. Available only for active effects. |

With a base value of 100, the result is `(100 + 20) × 1.20 × 1.50 × 0.80 = 172.8`. A matching `Override` replaces both the base value and the bonuses. The highest `Layer` wins. Ties go to the most recent application, then to the last modifier within the effect. Removing the winning override reveals the next available result. The system accounts for damage already taken separately.

## Reapplying effects

The target's container groups effects by asset reference. With `Stack Limit > 0`, each instance has its own timer. The container ignores further applications at the limit. A limit of zero uses the reapplication policy.

- `Ignore` keeps the existing instance.
- `Replace` replaces it with a new instance. Replacing a temporary health bonus preserves damage already taken.
- `RefreshDuration` restarts the timer with the new duration and keeps the original magnitudes.

With `Ignore`, `RefreshDuration` or a full stack, the container returns the handle of an existing effect. Keep this in mind when canceling an ability. Removing an effect through that handle will remove the earlier buff.

The `IsValid` property of [ActiveGameplayEffectHandle](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/ActiveGameplayEffectHandle.cs) checks only whether the handle has an ID. On the target ASC, call `IsEffectActive(handle)` to check whether the effect is active and `RemoveActiveGameplayEffect(handle)` to remove it. `spec.DurationSeconds` stores the original duration. `GetGameplayEffectTimeRemaining(handle)` returns the remaining seconds, positive infinity for `Infinite` or zero for an inactive effect.

## Reading and checking values

For a missing attribute, `asc.AttributeSet.TryGetValue(tag, out value, context)` returns `false` and sets the output to zero. `asc.AttributeSet.EvaluateWithBaseValue(tag, 100f, context)` supplies a base value for one query and leaves the stored value unchanged.

## Adding an execution calculation

In [Scripts/Gameplay/Executions](../../Scripts/Gameplay/Executions/), create a subclass of [GameplayEffectExecutionCalculation](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/GameplayEffectExecutionCalculation.cs) in the `Idle.Gameplay.Executions` namespace. Import `GameplayAbilitySystem.Effects` and implement `protected override void Execute(in GameplayEffectExecution execution)`. See [DamageExecutionCalculation](../../Scripts/Gameplay/Executions/DamageExecutionCalculation.cs) for an example.

- Read attributes from `execution.Source` and `execution.Target`. If the calculation requires a source, check that one is present.
- Use `execution.Context` to check conditions and `execution.SetByCaller` to read application parameters. Call `execution.Spend(resource, amount)` to spend a target resource.
- For individual damage components, `execution.WithSourceTags(tags)` uses the supplied tag buffer without copying it. Changes to the buffer immediately affect the context. Limit its use to the current calculation and keep temporary data in local variables.

Create an `EC_*` asset in [Data/Gameplay/Executions](../../Data/Gameplay/Executions/) and add it to the instant effect's `Execution Calculations` list. Calculations run in list order after modifiers and receive both the source and target attribute sets. The system does not support nested applications on the same target.

To verify the calculation, repeat the [hit with multiple damage types](Damage.md). A target starting at 500 HP should have 360 HP left without bonuses and 268 HP left with the four effects from the example.
