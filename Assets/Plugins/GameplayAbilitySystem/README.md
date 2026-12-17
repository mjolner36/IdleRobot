# Gameplay Ability System

This Unity plugin supports local gameplay. Each `AbilitySystemComponent` (ASC) stores one owner's attributes, effects, tags, and granted abilities.

## Setup

1. Copy the `GameplayAbilitySystem` folder along with its `.meta` files. Add the `com.bandoware.gameplaytags` package, which provides the `BandoWare.GameplayTags` assembly.
2. In your game's `.asmdef`, add references to `GameplayAbilitySystem` and `BandoWare.GameplayTags`. The `GameplayAbilitySystem.Editor` assembly loads only in the Unity Editor.
3. Register your game's tags under **Tools → Gameplay Tags**. Use the `Attribute` branch for attributes and `Ability` for abilities.
4. Declare the field `[SerializeField] private AbilitySystemComponent asc = new(initiallyActive: false);` on the owner. In the Inspector, populate **Starting Effects** and **Starting Abilities** under the ASC. Call `asc.Initialize()` in `Awake`. Each ASC instance applies its starting effects and grants its starting abilities once.
5. Call `asc.Activate()` in `OnEnable`, `asc.Tick(Time.deltaTime)` in `Update`, and `asc.Deactivate()` in `OnDisable`. Deactivation cancels active abilities and pauses effect timers.
6. Implement [IAbilitySystemInterface](Runtime/Abilities/IAbilitySystemInterface.cs) on the owner component. A character can return the same ASC through this interface. Only the owner should tick the ASC. The monitoring window uses the interface to find components.

To run a simulation without a scene, use `new AbilitySystemComponent()`. This instance starts active. Call `Tick(seconds)` to advance time.

## Folder structure

| Folder | Contents |
| --- | --- |
| [Runtime/Abilities](Runtime/Abilities/) | The ASC, ability grants, activation, cancellation, costs, cooldowns, and blocking. |
| [Runtime/Attributes](Runtime/Attributes/) | Attribute values keyed by tag and the Flat, Increased, More, DivideAdditive, and Override operations. |
| [Runtime/Effects](Runtime/Effects/) | Effect definitions, application, timers, modifier conditions, and calculations. |
| [Editor](Editor/) | The **Tools → Gameplay Attributes** window and the modifier Inspector. |

## Game integration

Keep characters, tag definitions, game assets, and game-specific formulas in your game project. To set initial values, create a `GameplayEffect` with an `Instant` lifetime and `Flat` modifiers. The following example grants an ability manually and assumes the ASC's starting lists are empty.

```csharp
using GameplayAbilitySystem.Abilities;
using GameplayAbilitySystem.Effects;

public static class ActorSetup
{
    public static GameplayAbilitySpecHandle Initialize(AbilitySystemComponent owner,
        GameplayEffect initialValues, GameplayAbility ability)
    {
        owner.ApplyGameplayEffectToSelf(initialValues);
        return owner.GiveAbility(ability);
    }
}
```

For custom mechanics, derive from `GameplayAbility` or [GameplayEffectExecutionCalculation](Runtime/Effects/GameplayEffectExecutionCalculation.cs) in the game assembly. For a custom calculation, implement `protected override void Execute(in GameplayEffectExecution execution)`. Read parameters from `execution.SetByCaller` and spend resources through `execution.Spend`. The container applies changes to the target after all calculations finish. If a calculation throws an exception, the container discards the pending changes.

For bonuses calculated at runtime, pass a list of `GameplayEffectModifierDefinition` instances to `GameplayEffect.CreateRuntimeInfinite`. The factory copies the values and conditions. If you specify `requiredOwnerTag`, each attribute read checks the effect owner's current tags. Source and target conditions still use the query context. Create a separate definition for each independent bonus. To remove a bonus, pass its handle to `RemoveActiveGameplayEffect`, then destroy the generated definition with `Object.Destroy`.

`DivideAdditive` divides the result of `Flat`, `Increased`, and `More` by one plus the sum of the fractions. Two bonuses of 0.5 each reduce a delay from 4 seconds to 2 seconds. If the divisor is zero or negative, the value stays unchanged. `Override` still sets the final value directly.

In Play Mode, select an object in the Hierarchy or under **Scene Objects**. The **Attributes**, **Effects**, **Owned Tags**, and **Abilities** tabs show the state of one ASC. Enable **Lock** to keep that ASC in view as you select other objects.
