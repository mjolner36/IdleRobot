# Player and equipment

Unity creates one [GameInstance](../../Scripts/Gameplay/Core/GameInstance.cs) before the first scene's `Awake` calls, regardless of which scene starts the game. Access it through `GameInstance.Instance`. This plain C# object survives scene changes and currently holds no gameplay data.

In [GameplayScene](../../Scenes/GameplayScene.unity), the [GameMode prefab](../../Prefabs/Core/GameMode.prefab) references [PlayerState](../../Prefabs/Core/PlayerState.prefab) and [PlayerCharacter](../../Prefabs/Player/PlayerCharacter.prefab). Assign the scene's `PlayerStart` transform to **Player Start** on the GameMode instance in each scene.

[GameMode](../../Scripts/Gameplay/Core/GameMode.cs) creates the player state, then spawns the character at `PlayerStart`. Calling `GameMode.Instance.SpawnPlayerCharacter()` replaces the character and camera while preserving the inventory, equipment and ability system component (ASC). Reloading the scene gives the player the starting equipment again.

## Starting data

The player state prefab contains only `Transform` and `PlayerState`. The [PlayerState component](../../Scripts/Gameplay/Core/PlayerState.cs) creates three plain C# objects and exposes them as `state.ASC`, `state.Inventory` and `state.Equipment`. Disabling `PlayerState` cancels active abilities and pauses effect timers. Destroying it removes equipment bonuses and releases the effects they created.

On the **PlayerState** prefab, expand **Asc**. Set **Starting Effects** and **Starting Abilities**. In `Awake`, `asc.Initialize()` applies effects and grants abilities before equipment bonuses are calculated. Re-enabling the player or replacing the character preserves granted abilities and current resource values.

[PlayerEquipment](../../Scripts/Gameplay/Inventory/PlayerEquipment.cs) and [PlayerInventory](../../Scripts/Gameplay/Inventory/PlayerInventory.cs) each have a `slots` dictionary for starting items.

| Field | Key | Value |
| --- | --- | --- |
| Equipment → Slots | `Equipment.Slot.*` tag | Set `Item` to the item asset. All seven slots require an item. |
| Inventory → Slots | Index from 0 to 39 | A stack with `Item` and `Count`. The count ranges from 1 to `Max Stack Size`. |

The inventory starts empty and stores only occupied slots. The order of rows in the Inspector has no effect on inventory indices or equipment slots.

The camera follows the character through `CameraPivot`. Adjust the local position and rotation of its `Main Camera` child to change the view. The character starts in `Idle` with no assigned path. After resizing the ground, bake the NavMesh on `Ground` again with **Build Height Mesh** enabled.

## Inspecting equipment

In Play Mode, select **PlayerState** in the Hierarchy and expand **Slots** under **Equipment** or **Inventory**. Use `TryEquip` to change parts at runtime. Editing the dictionary directly bypasses bonuses and model updates. Equipped items store their active bonuses only during play. Inspect them in [Tools → Gameplay Attributes](Attributes.md).

## Swapping a part in code

After player initialization, use this example to add an [item](../../Data/Items/) to an empty inventory and equip it. The `item` parameter is an `Idle.Gameplay.Inventory.ItemDefinition`.

```csharp
var state = Idle.Gameplay.GameMode.Instance.PlayerState;
int index = state.Inventory.FindFreeSlotIndex();
if (index >= 0 && state.Inventory.AddItem(item) == 0)
    state.Equipment.TryEquip(index, item.EquipSlot);
```

`AddItem` returns the number of items that did not fit. `TryEquip` exchanges the item in the specified inventory slot with the equipped part, so it works even with a full inventory. Every slot requires a replacement before its current part can be removed. If the swap fails, both items stay in place. Subscribe to `OnInventoryChanged` and `OnEquipmentChanged` to track changes.

## Configuring an item

Create an asset through **Create → Gameplay → Inventory → Item Definition**. For a body part, set **Max Stack Size** to 1, choose an **Equip Slot** under `Equipment.Slot` and assign a compatible [Body Part](../../Data/BodyParts/). Left and right limbs use separate slots. The pair of lenses occupies one slot. Items with the same appearance can share a part.

Set base properties in **Implicits** and additional properties in **Affixes**. Their [modifiers](Attributes.md) are grouped by **Condition Tag**, which checks the owner's current tags. **Damage Type Tag**, **Skill Tag** and **Ailment Tag** check the source tags in the calculation context. A flat damage bonus requires a specific type such as `DamageType.Elemental.Cold`. The `Ailment.*` filter is reserved for future status effects.

Each equipped item applies independent effects to the player's ASC. A swap removes only the previous item's effects. [RobotModel](../../Scripts/Gameplay/Robots/RobotModel.cs) displays the equipped parts on the animated skeleton. Manual presets belong to the [Klepa demo](../../../KlepaDemo/Scenes/KlepaDemo.unity).
