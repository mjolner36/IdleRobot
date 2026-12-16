# Игрок и экипировка

В [GameplayScene](../../Scenes/GameplayScene.unity) объект `GameMode` создаёт [PlayerState](../../Prefabs/Player/PlayerState.prefab), затем [PlayerCharacter](../../Prefabs/Player/PlayerCharacter.prefab) в точке `PlayerStart`. Ссылки на оба префаба и точку появления задаются в Inspector. Вызов `GameMode.Instance.SpawnPlayerCharacter()` заменяет тело и камеру, сохраняя инвентарь, экипировку и ASC. При загрузке сцены заново игрок получает исходный комплект.

## Стартовые данные

На префабе находятся только `Transform` и `PlayerState`. Состояние игрока создаёт три обычных объекта C# и предоставляет их через `state.ASC`, `state.Inventory` и `state.Equipment`. При отключении `PlayerState` активные способности отменяются, а таймеры эффектов приостанавливаются. При уничтожении состояния игрока снимаются бонусы экипировки и освобождаются созданные эффекты.

На префабе **PlayerState** раскройте **Asc**. В **Starting Effects** задайте начальные эффекты, в **Starting Abilities** — способности. В `Awake` метод `asc.Initialize()` применяет эффекты и выдаёт способности до расчёта бонусов экипировки. Повторное включение игрока и замена персонажа сохраняют уже выданные способности и текущее значение ресурсов.

У [PlayerEquipment](../../Scripts/Gameplay/Inventory/PlayerEquipment.cs) и [PlayerInventory](../../Scripts/Gameplay/Inventory/PlayerInventory.cs) есть по одному собственному словарю `slots`. В них задаются начальные предметы.

| Поле | Ключ | Значение |
| --- | --- | --- |
| Equipment → Slots | Тег слота `Equipment.Slot.*` | Поле `Item` содержит ассет детали. Обязательны все семь деталей. |
| Inventory → Slots | Номер ячейки от 0 до 39 | Стопка с полями `Item` и `Count`. Количество от 1 до `Max Stack Size`. |

Инвентарь изначально пуст. В нём хранятся только занятые ячейки. Порядок строк в Inspector не влияет на номера ячеек и слоты экипировки.

Камера наследует положение персонажа через `CameraPivot`. Для изменения ракурса настройте локальную позицию и поворот дочернего объекта `Main Camera`. Персонаж запускается в `Idle` без назначенного маршрута. После изменения размеров земли заново запеките NavMesh на `Ground` с включённым **Build Height Mesh**.

## Просмотр в Inspector

В Play Mode выберите **PlayerState** в Hierarchy и раскройте **Slots** внутри **Equipment** или **Inventory**. Во время игры меняйте детали через `TryEquip`. Правка словаря вручную обходит применение бонусов и обновление модели. Активные бонусы хранятся в записи надетой детали только во время игры. Их можно проверить в [Tools → Gameplay Attributes](Attributes.md).

## Замена детали из кода

Пример для случая, когда в пустую сумку добавляется одна деталь из [каталога](../../Data/Items/Klepa/). Параметр `item` имеет тип `Idle.Gameplay.Inventory.ItemDefinition`. Вызывайте после инициализации игрока.

```csharp
var state = Idle.Gameplay.GameMode.Instance.PlayerState;
int index = state.Inventory.FindFreeSlotIndex();
if (index >= 0 && state.Inventory.AddItem(item) == 0)
    state.Equipment.TryEquip(index, item.EquipSlot);
```

`AddItem` возвращает количество, которое не поместилось. `TryEquip` обменивает предмет из указанной ячейки с надетой деталью, поэтому замена доступна и с полной сумкой. Снять деталь без замены нельзя. При отказе оба предмета остаются на своих местах. Для наблюдения за изменениями доступны события `OnInventoryChanged` и `OnEquipmentChanged`.

## Настройка предмета

Создайте ассет через **Create → Gameplay → Inventory → Item Definition**. Для детали укажите **Max Stack Size** равным 1, **Equip Slot** из `Equipment.Slot` и совместимую [Body Part](../../Data/BodyParts/Klepa/). Правая и левая стороны различаются. Пара линз занимает собственный слот. Предметы с общим внешним видом могут ссылаться на одну деталь.

Базовые свойства задаются в **Implicits**, дополнительные в **Affixes**. Их [модификаторы](Attributes.md) группируются по **Condition Tag**. Условие проверяется по текущим тегам владельца. **Damage Type Tag**, **Skill Tag** и **Ailment Tag** проверяются по тегам источника в контексте расчёта. Для плоской прибавки к урону нужен конкретный тип, например `DamageType.Elemental.Cold`. Фильтр `Ailment.*` зарезервирован для будущих состояний.

Надетые детали создают независимые эффекты на ASC игрока. При замене снимаются только эффекты прежней детали. Ручные пресеты доступны в [KlepaDemo](../../Scenes/TechDemo/KlepaDemo.unity).
