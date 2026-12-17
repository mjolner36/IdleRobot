# IdleRobots abilities

The [AbilitySystemComponent](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/AbilitySystemComponent.cs) (ASC) grants abilities and manages their activation. The built-in [GameplayEffectAbility](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayEffectAbility.cs) applies one [GameplayEffect](Attributes.md) to the owner or target. All ability logic runs locally.

## Basic attack

The [player state prefab](../../Prefabs/Core/PlayerState.prefab) grants [GA_BasicAttack](../../Data/Gameplay/Abilities/GA_BasicAttack.asset) once through **Asc → Starting Abilities**. Call `player.TryBasicAttack()` on the active [PlayerCharacter](../../Scripts/Gameplay/Characters/PlayerCharacter.cs) to activate `Ability.BasicAttack` without a target.

In **GameplayScene**, focus the Game view and press **Space** to test the attack. Each press requests one activation. Holding the key does not repeat the attack.

The [ability](../../Scripts/Gameplay/Abilities/BasicAttackAbility.cs) uses [MontageAbility](../../../Plugins/AnimationMontageGAS/Runtime/MontageAbility.cs). Its **Montage** is [AM_BasicAttack](../../Animations/Klepa/AM_BasicAttack.asset). Double-click the montage or click **Open Montage Editor** on the ability. Leave **Start Section** on **Beginning** to play both strikes.

The `FullBody` slot plays [Attack_Basic](../../Animations/Klepa/Attack_Basic.anim) for 0.8 seconds with any arm combination. The `Left`, `Right` and `Recovery` sections start at frames 0, 17 and 30 at 60 fps. The track has no mask so the weight shift and footwork remain visible. [Klepa_Arms](../../Animations/Klepa/Klepa_Arms.mask) is an optional mask for both arm branches. See the [montage editor guide](../../../Plugins/AnimationMontage/README.md).

The activation ends when playback finishes. Another basic attack cannot start while it is playing. Cancelling the ability, taking over the slot, disabling the character or replacing it stops playback. The replacement character uses the same grant. The existing Animator controller continues underneath. This ability has no hit event, damage effect, cost or cooldown.

## Example with GA_ColdStrike

This example uses an ability called `GA_ColdStrike`. Create it and its effects using the [configuration below](#configuring-an-ability). The ability spends **10 energy** and starts a **3-second cooldown** when the attack completes. **Wait For End** is enabled. The owner gains `State.Casting` during the windup.

To grant the ability automatically, add `GE_InitialEnergy` to **Asc → Starting Effects** and `GA_ColdStrike` to **Asc → Starting Abilities** on the [player state prefab](../../Prefabs/Core/PlayerState.prefab). For NPCs, use the same fields on `NPCCharacter`. The example below grants the ability manually and assumes both lists are empty.

### 1. Set up the characters

- When [GameMode](../../Scripts/Gameplay/Core/GameMode.cs) spawns a [PlayerCharacter](../../Scripts/Gameplay/Characters/PlayerCharacter.cs), it passes in a [PlayerState](../../Scripts/Gameplay/Core/PlayerState.cs). The character returns that state's ASC. [NPCCharacter](../../Scripts/Gameplay/Characters/NPCCharacter.cs) creates its own ASC.
- Assign `GE_InitialEnergy` to `initialEnergy` and `GA_ColdStrike` to `coldStrike`. For the target, create an [initial health effect](Attributes.md#initial-health) that grants 500 HP and pass it in as `initialLife`.
- In these examples, `player` and `npc` are character components from `Idle.Gameplay.Characters`. Import `System.Collections.Generic` and `BandoWare.GameplayTags`. The ASC and ability types are in `GameplayAbilitySystem.Abilities`. Effect types are in `GameplayAbilitySystem.Effects`.

### 2. Grant the ability once

```csharp
var owner = player.GetAbilitySystemComponent();
var target = npc.GetAbilitySystemComponent();
owner.ApplyGameplayEffectToSelf(initialEnergy);
target.ApplyGameplayEffectToSelf(initialLife);
var handle = owner.GiveAbility(coldStrike);
```

Store `handle` on the owner. Each call to `GiveAbility` creates a separate grant, even for the same asset. Apply each initial effect only once. Applying it again adds another 100 energy or 500 HP.

### 3. Start the attack

```csharp
var amounts = new Dictionary<GameplayTag, float>
{
    [GameplayTagManager.RequestTag("DamageType.Elemental.Cold")] = 100f,
    [GameplayTagManager.RequestTag("DamageType.Elemental.Fire")] = 40f
};

var attack = owner.TryActivateAbility(handle, target, amounts)
    ? owner.FindAbilitySpecFromHandle(handle)?.Activation
    : null;
```

For this ability, `attack` holds the current activation if the attack started. Pass it to the hit handler. If a second attempt fails, keep the reference to the attack that's still in progress.

### 4. Complete or interrupt the attack

| Event | Call | Result with 100 energy and 500 HP at the start |
| --- | --- | --- |
| The windup is interrupted | `attack?.CancelAbility()` | 100 energy, 500 HP, no cooldown. |
| The animation reaches the hit frame | `attack?.EndAbility()` | 90 energy and a 3-second cooldown. The target has 360 HP without buffs or 268 HP with [all four buffs](Damage.md#example-with-four-effects). |
| The character loses the ability | `owner.ClearAbility(handle)` | Cancels the windup and removes the grant. Any cooldown already in progress continues. |

In a delayed callback, call the method on the saved `attack`. Once that activation ends or is cancelled, the method returns `false` even if a new attack has started. Calling `owner.EndAbility(handle)` ends the **current** activation of that grant.

The ASC copies `SetByCaller` at activation time. Changes to the original dictionary have no effect on the hit. When the attack completes, `GE_ColdMeleeDamage` receives the `Ability.ColdStrike` tag. The damage calculation uses the buffs and defenses in effect at that moment. If the target has been destroyed, the attack ends without a hit.

## Configuring an ability

In [Data/Gameplay/Abilities](../../Data/Gameplay/Abilities/), choose **Create → Gameplay → Gameplay Ability**. Use the `GA_` prefix.

| Inspector field | Purpose |
| --- | --- |
| **Ability Tag** | A tag under `Ability` for lookups and effect conditions. You can still activate an untagged ability by handle. |
| **Effect** | A required reference to an [effect](Attributes.md#creating-an-effect). |
| **Target Self** | When enabled, the owner receives the effect. Otherwise, activation requires the target's ASC. |
| **Wait For End** | When enabled, game code must complete or cancel the activation. When disabled, the effect applies immediately. |

**Wait For End** controls when the effect applies. The [effect lifetime](Attributes.md#effect-lifetime) determines how long it lasts after application. Cancelling a later activation leaves an existing bonus in place.

## Costs and cooldowns

Both fields are in the ability's **Commit** section. Leave the corresponding field empty to waive the cost or skip the cooldown.

| Field | Gameplay Effect configuration |
| --- | --- |
| **Cost Effect** | Set `GE_Cost_ColdStrike` to `Instant` and add a `Flat` modifier of `−10` to `Attribute.Energy`. Use negative `Flat` modifiers without `Execution Calculations`. |
| **Cooldown Effect** | Set `GE_Cooldown_ColdStrike` to `Duration` for 3 seconds. Add `Cooldown.ColdStrike` to **Granted Tags**. No modifiers are required. |

The ASC checks the cost before activation and again before spending resources. It deducts the cost from the total after bonuses. With 100 energy and a +50% bonus, spending 10 leaves 140. For a cost that uses multiple resources, add one modifier per resource. If any resource is insufficient, the ASC spends nothing. For a **Set By Caller** cost, pass a negative amount under the resource tag to both the availability check and the activation call.

By default, `EndAbility()` commits the cost automatically. It returns `false` and interrupts the attack if the owner runs short of resources, the owner or target becomes blocked, or a shared cooldown starts during the windup. To commit early, call `activation.CommitAbility()` and check the result. The ASC charges the cost only once. After a successful early commit, cancelling the attack leaves the cost and cooldown in effect.

To share a cooldown across abilities, add the same tag to **Granted Tags** on their cooldown effects. As long as the owner has any of the ability's cooldown tags, the ability is unavailable. `owner.IsAbilityOnCooldown(handle)` checks for those tags. `owner.GetCooldownTimeRemaining(handle)` returns the longest remaining duration among matching effects. A tag added manually has no timer.

## Tags and blocking

The **Activation** settings use [tags owned by the ASC](Attributes.md#owned-tags). A parent tag matches its descendants. For example, `State.Stunned` satisfies a requirement for `State`.

| Field | Behavior |
| --- | --- |
| **Activation Required Tags / Blocked Tags** | The owner must have every required tag and no blocked tags. Cold Strike blocks activation if the owner has `State.Stunned`. |
| **Target Required Tags / Blocked Tags** | The same conditions apply to the target. With **Target Self** enabled, the ASC checks the owner. |
| **Activation Owned Tags** | The ASC grants these tags for the duration of the activation. When the activation ends, is cancelled, or loses its grant, the ASC removes only that activation's contribution. |
| **Block Abilities With Tag** | Prevents other grants on the same ASC from activating if their **Ability Tag** matches. During the windup, Cold Strike blocks a second grant of `Ability.ColdStrike`. |
| **Cancel Abilities With Tag** | When the ability starts, it cancels matching abilities already active on the same ASC. |

The ASC checks for a stun again at commit time. To interrupt the windup immediately, call `CancelAbility(handle)` or set **Cancel Abilities With Tag** on the interrupting ability.

## What the ASC stores

| Object | Contents |
| --- | --- |
| [GameplayAbility](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayAbility.cs) | Settings and logic shared by all owners of the asset. |
| [GameplayAbilitySpec](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayAbilitySpec.cs) | One grant, its owner, level, handle, and current activation. |
| [GameplayAbilitySpecHandle](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayAbilitySpecHandle.cs) | The grant's identifier. Use it on the ASC that granted the ability. |
| [GameplayAbilityActivation](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayAbilityActivation.cs) | A single activation with its target and parameters. Each grant allows only one activation at a time. |

`GiveAbility(ability, level)` accepts a level of 1 or higher and defaults to 1. Read it through `spec.Level`. The level does not automatically scale damage. Access the list of grants through `owner.ActivatableAbilities`.

After the ASC revokes a grant, `handle.IsValid` remains true. Check whether the grant still exists with `owner.FindAbilitySpecFromHandle(handle) != null` and whether it is active with `owner.IsAbilityActive(handle)`. An [active effect](Attributes.md#reapplying-effects) has its own handle on the target's ASC.

## Managing activations

| ASC method | Behavior |
| --- | --- |
| `CanActivateAbility(handle, target, amounts)` | Checks availability without starting the ability or spending resources. The ASC must be active, the grant must be idle, and all tag, resource, and target requirements must be met. |
| `TryActivateAbility(handle, target, amounts)` | Checks availability before attempting activation. For an instant ability, it can return `true` even when `spec.Activation` is already `null`. |
| `TryActivateAbilitiesByTag(tag, target, amounts)` | Tries **all** matches, including repeated grants and child tags. Returns `true` if at least one ability starts. |
| `EndAbility(handle)` / `CancelAbility(handle)` | Completes or cancels the current activation and keeps the grant. |
| `CancelAllAbilities()` | Interrupts all active abilities. The ASC also calls this method when deactivated. |
| `ClearAbility(handle)` | Revokes the grant. Calling it again returns `false`. |

For example, `owner.TryActivateAbilitiesByTag(GameplayTagManager.RequestTag("Ability"), target, amounts)` tries all available abilities under that tag. Use the attack's `handle` to start one specific attack.

## Custom ability logic

Derive from `GameplayAbility` in the `Idle.Gameplay` [game assembly](../../Scripts/Gameplay/). See the built-in [GameplayEffectAbility](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayEffectAbility.cs) for an example. Use `protected override` when overriding plugin methods in the game assembly. For custom targeting, override `ResolveTarget(owner, target)`. Both the availability check and activation call this method, so keep target selection free of side effects.

1. In `CanActivateAbility`, check the conditions without changing state.
2. In `ActivateAbility`, perform the action or pass `activation` to an event handler. Call `activation.EndAbility()` on success or `activation.CancelAbility()` on interruption.
3. To apply an effect on completion, override `CreateCompletionEffect(activation)`. Return `CreateTaggedSpec(effect, activation.SetByCaller)`. The ASC applies it to the target as part of the commit.
4. In `EndAbility(activation, wasCancelled)`, release resources in both cases. Use the `activation` argument because the ASC has already cleared `spec.Activation`.

Several characters can use the same asset at once. Read the owner, target, and parameters from the activation.

See also [the ability lifecycle in Unreal GAS](https://dev.epicgames.com/documentation/en-us/unreal-engine/using-gameplay-abilities-in-unreal-engine).
