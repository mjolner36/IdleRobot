# Damage calculation

A hit is an instant [GameplayEffect](Attributes.md). The attacker's Ability System Component (ASC) applies it to the target's ASC. The plugin passes the gameplay parameters, context and attribute sets to the [execution calculation](Attributes.md#adding-an-execution-calculation). [DamageExecutionCalculation.cs](../../Scripts/Gameplay/Executions/DamageExecutionCalculation.cs) implements the IdleRobots damage rules in the `Idle.Gameplay.Executions` namespace. For the example below, create an instant effect called `GE_ColdMeleeDamage` and set its execution calculation to [EC_Damage](../../Data/Gameplay/Executions/EC_Damage.asset).

## Attacking with an ability

In the [GA_ColdStrike example](Abilities.md#first-attack-with-ga_coldstrike), the attacker starts with 100 energy from `GE_InitialEnergy` and supplies 100 cold damage and 40 fire damage. Health and energy stay unchanged during the windup. When `EndAbility()` succeeds, the hit gains the `Ability.ColdStrike` tag and the attacker spends 10 energy and gains `Cooldown.ColdStrike` for 3 seconds. Canceling before payment preserves the attacker's energy.

Pass positive amounts under `DamageType.*` tags. An activation with an empty dictionary can succeed, consume energy and start the cooldown while dealing zero damage.

## Applying the effect directly

Applying the effect directly bypasses ability checks, cost and cooldown. Pass `Ability.ColdStrike` in `dynamicAssetTags` to trigger the same conditional bonuses. Choose one way to deliver the hit. Calling both deals damage twice.

Call `GetAbilitySystemComponent()` on the attacker and the target. Pass both components to the method below along with a reference to `GE_ColdMeleeDamage` assigned in the Inspector. Set the target's [initial health](Attributes.md#initial-health) first. `EC_Damage` reads the amounts from `SetByCaller` using `DamageType.*` tags. It ignores `Attribute.Damage` as a key for base damage.

```csharp
using System.Collections.Generic;
using BandoWare.GameplayTags;
using GameplayAbilitySystem.Abilities;
using GameplayAbilitySystem.Effects;

public static class HitExample
{
    public static float Apply(AbilitySystemComponent attacker, AbilitySystemComponent target, GameplayEffect hit)
    {
        var amounts = new Dictionary<GameplayTag, float>
        {
            [GameplayTagManager.RequestTag("DamageType.Elemental.Cold")] = 100f,
            [GameplayTagManager.RequestTag("DamageType.Elemental.Fire")] = 40f
        };
        var tags = new GameplayTagContainer { "Ability.ColdStrike" };
        attacker.ApplyGameplayEffectToTarget(hit, target, amounts, dynamicAssetTags: tags);
        target.AttributeSet.TryGetValue(GameplayTagManager.RequestTag("Attribute.CurrentLife"), out float life);
        return life;
    }
}
```

With 500 initial HP and no bonuses, defenses or shield, the target has **360** HP left. If the target has no initial health, the calculation throws an exception and discards all changes from this instant effect.

## Calculation order

1. **Damage components.** Only positive amounts keyed by leaf tags in [DamageTypes.json](../../../../ProjectSettings/GameplayTags/DamageTypes.json) count. Use a parent tag such as `DamageType.Elemental` for a condition. Pass the amount under a child tag such as `DamageType.Elemental.Fire`. Without positive components, the hit deals zero damage.
2. **Context.** The calculation keeps the shared source, attack and ability tags along with the target tags. For each component, it includes only that component's damage type. If the hit contains only fire damage, a cold tag on the effect template cannot grant a cold bonus to the fire damage.
3. **Attack.** Each component uses its own amount as the base value. The [attribute formula](Attributes.md#formula-and-precedence) applies `Attribute.Damage` modifiers. An unconditional `Flat +20` adds 20 to each damage type present. To increase cold damage alone, require the source tag `DamageType.Elemental.Cold`.
4. **Defense.** After applying modifiers, the calculation applies the attack coefficient and the target's resistance and damage reduction. It evaluates both defensive attributes in the context of the current component.
5. **Critical hit.** A single critical chance roll covers the sum of all components. It accounts for every damage type with a positive amount in the hit. The critical multiplier applies to the entire sum.
6. **Resources.** The target spends `Attribute.Shield` first and loses the remaining damage from `Attribute.CurrentLife`. The calculation reads shield and health without attack-specific conditions. To protect against a specific type of damage, set tag requirements on resistance.

```text
component = max(0, attacker damage) × coefficient × (1 − resistance / 100) × (1 − reduction / 100)
hit = sum of components × (1 + critical bonus / 100 on a critical hit, otherwise 1)
```

| Parameter | Units and limits |
| --- | --- |
| `Data.DamageCoefficient` | Multiplier in the hit dictionary. Defaults to 1. A value of zero or less prevents all damage. |
| `Attribute.DamageResistance`, `Attribute.DamageReduction` | Percentages from 0 to 100. Values of 25 and 20 let 60% of the damage through. |
| `Attribute.CriticalChance` | Percentage from 0 to 100. A value of 100 guarantees a critical hit. |
| `Attribute.CriticalDamage` | Extra damage as a percentage. A value of 100 doubles the damage. Negative bonuses count as zero. |
| `Increased`, `More` | Fractions. Enter 0.2 for a 20% bonus. |

## Example with four effects

Call `attacker.ApplyGameplayEffectToSelf(effect)` once for each of the four buffs in the table. Deliver one hit to a target with 500 HP and no shield, defenses or other modifiers.

| Effect | Cold | Fire |
| --- | ---: | ---: |
| `GE_ColdDamageIncreased15` | +15% | 0% |
| `GE_ElementalDamageIncreased10` | +10% | +10% |
| `GE_MeleeDamageIncreased20` | +20% | +20% |
| `GE_ColdStrikeDamageIncreased25` | +25% | +25% |
| Total `Increased` | +70% | +55% |

The hit deals `100 × 1.70 + 40 × 1.55 = 232` damage, leaving **268** HP. The `ColdStrike` bonus checks the ability tag, so it boosts both components.

## Checking the result

Start each check with a fresh target at 500 HP. Use the same hit in every row, with no critical hits or defenses.

| HP left | What happened |
| ---: | --- |
| 500 | The attacker canceled the hit or has yet to finish it. If the activation finished, check the coefficient and verify that the leaf damage tags have positive amounts. |
| 360 | All 140 points of damage went through without bonuses. |
| 303 | All four buffs were active, but the hit lacked the `Ability.ColdStrike` tag. Three bonuses applied, dealing `100 × 1.45 + 40 × 1.30 = 197` damage. |
| 268 | All four buffs applied, including the ability bonus. |

## Additional multipliers and resistance

Keep the four effects and add 5% `Increased` and 25% `More` to all damage types. Add another 20% `More` to cold damage alone. Give the target 50% fire resistance. Cold deals `100 × 1.75 × 1.25 × 1.20 = 262.5` damage and fire deals `40 × 1.60 × 1.25 × 0.50 = 40`. The target has **197.5** of its original 500 HP left.

## Example with a shield and a critical hit

For a separate hit, use 100 base damage, `Flat +20`, a coefficient of 1.5, 25% resistance, 20% damage reduction and a guaranteed critical hit with a 100% bonus. The hit deals `120 × 1.5 × 0.75 × 0.8 × 2 = 216` damage. The shield absorbs 50 and health drops from 500 to **334**.

Resource spending takes effect after resource modifiers. A hit for 10 damage still removes 10 HP when a health bonus is active. When a temporary bonus expires, the system discards any spending beyond the remaining resource value. The project registers the `Attribute.MaximumLife` tag but does not yet tie current health to it automatically.

For repeatable checks, set critical chance to 0 for a regular hit or 100 for a critical hit.
