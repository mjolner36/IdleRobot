# Способности IdleRobots

[AbilitySystemComponent](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/AbilitySystemComponent.cs) (ASC) выдаёт способности и управляет их запуском. Встроенная [GameplayEffectAbility](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayEffectAbility.cs) применяет один [GameplayEffect](Attributes.md) к владельцу или цели. Логика работает локально.

## Первый удар через GA_ColdStrike

[GA_ColdStrike](../../Data/Gameplay/Abilities/GA_ColdStrike.asset) тратит **10 энергии** и запускает **3 секунды перезарядки** при завершении удара. Включён **Wait For End**. Во время подготовки владелец получает `State.Casting`.

Для автоматической выдачи добавьте `GE_InitialEnergy` в **Asc → Starting Effects** и `GA_ColdStrike` в **Asc → Starting Abilities** на [префабе игрока](../../Prefabs/Player/PlayerState.prefab). У NPC те же поля доступны в `NPCCharacter`. Пример ниже показывает ручную выдачу и предполагает, что стартовые списки пусты.

### 1. Подготовьте участников

- При создании [PlayerCharacter](../../Scripts/Gameplay/Characters/PlayerCharacter.cs) игровой [GameMode](../../Scripts/Gameplay/GameMode.cs) передаёт ему [PlayerState](../../Scripts/Gameplay/Characters/PlayerState.cs). Персонаж возвращает ASC этого состояния. [NPCCharacter](../../Scripts/Gameplay/Characters/NPCCharacter.cs) создаёт собственный ASC.
- Назначьте [GE_InitialEnergy](../../Data/Gameplay/Effects/GE_InitialEnergy.asset) как `initialEnergy`, а `GA_ColdStrike` как `coldStrike`. Для цели создайте [эффект начального здоровья](Attributes.md#начальное-здоровье) на 500 HP и передайте его как `initialLife`.
- В примерах ниже `player` и `npc` — компоненты персонажей из `Idle.Gameplay.Characters`. Подключите `System.Collections.Generic` и `BandoWare.GameplayTags`. Типы способностей и ASC находятся в `GameplayAbilitySystem.Abilities`, эффекты — в `GameplayAbilitySystem.Effects`.

### 2. Выдайте способность один раз

```csharp
var owner = player.GetAbilitySystemComponent();
var target = npc.GetAbilitySystemComponent();
owner.ApplyGameplayEffectToSelf(initialEnergy);
target.ApplyGameplayEffectToSelf(initialLife);
var handle = owner.GiveAbility(coldStrike);
```

Сохраните `handle` у владельца. Каждый вызов `GiveAbility` создаёт отдельную выдачу даже для того же ассета. Применяйте начальные эффекты один раз. Повторное применение добавит ещё 100 энергии или 500 HP.

### 3. Запустите атаку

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

Для этой способности `attack` содержит текущий запуск, если он начался. Передайте его обработчику удара. Не заменяйте ссылку на ещё активную атаку результатом неудачной повторной попытки.

### 4. Завершите или прервите удар

| Событие | Вызов | Результат при 100 энергии и 500 HP |
| --- | --- | --- |
| Подготовку прервали | `attack?.CancelAbility()` | 100 энергии, 500 HP, перезарядки нет. |
| Анимация дошла до удара | `attack?.EndAbility()` | 90 энергии и 3 секунды перезарядки. У цели 360 HP без усилений, 268 HP с [четырьмя усилениями](Damage.md#пример-с-четырьмя-эффектами-из-проекта). |
| Персонаж потерял способность | `owner.ClearAbility(handle)` | Отменяет подготовку и удаляет выдачу. Уже запущенная перезарядка сохраняется. |

В отложенном обработчике вызывайте метод на сохранённом `attack`. После отмены или завершения он вернёт `false`, даже если уже началась следующая атака. Вызов `owner.EndAbility(handle)` действует на **текущий** запуск этой выдачи.

При старте сохраняется копия `SetByCaller`. Изменения исходного словаря не повлияют на удар. В момент завершения [GE_ColdMeleeDamage](../../Data/Gameplay/Effects/GE_ColdMeleeDamage.asset) получает тег `Ability.ColdStrike`, и расчёт использует действующие в этот момент усиления и защиту. Если цель уничтожена, запуск завершится без удара.

## Настройка своей способности

В [Data/Gameplay/Abilities](../../Data/Gameplay/Abilities/) выберите **Create → Gameplay → Gameplay Ability**. Используйте префикс `GA_`.

| Поле Inspector | Назначение |
| --- | --- |
| **Ability Tag** | Тег из ветки `Ability` для поиска и условий эффекта. Без тега остаётся доступен запуск по идентификатору. |
| **Effect** | Обязательная ссылка на [эффект](Attributes.md#создание-эффекта). |
| **Target Self** | Если включено, эффект получает владелец. Иначе при запуске нужен ASC цели. |
| **Wait For End** | Если включено, игровой код должен завершить или отменить запуск. Если выключено, эффект применяется сразу. |

**Wait For End** управляет моментом применения. [Время действия эффекта](Attributes.md#время-действия) определяет, сколько он продержится после применения. Отмена следующего запуска не снимет уже действующий бонус.

## Стоимость и перезарядка

Оба поля находятся в разделе **Commit** у способности. Оставьте соответствующее поле пустым для бесплатной способности или запуска без перезарядки.

| Поле | Настройка Gameplay Effect |
| --- | --- |
| **Cost Effect** | [GE_Cost_ColdStrike](../../Data/Gameplay/Effects/GE_Cost_ColdStrike.asset) — `Instant`, модификатор `Attribute.Energy`, `Flat`, `−10`. Используйте отрицательные `Flat` без `Execution Calculations`. |
| **Cooldown Effect** | [GE_Cooldown_ColdStrike](../../Data/Gameplay/Effects/GE_Cooldown_ColdStrike.asset) — `Duration`, 3 секунды, **Granted Tags** содержит `Cooldown.ColdStrike`. Модификаторы не требуются. |

ASC проверяет цену перед запуском и повторно перед оплатой. Ресурс расходуется из итогового запаса. При 100 энергии и бонусе +50% после оплаты 10 останется 140. Для нескольких ресурсов добавьте модификатор на каждый. Если хотя бы одного ресурса не хватает, списания не будет. Для цены **Set By Caller** передайте отрицательную величину по тегу ресурса и в проверку, и в запуск.

Обычный `EndAbility()` автоматически выполняет оплату. Если за время подготовки ресурс потратили, появилась блокировка владельца или цели либо началась общая перезарядка, он вернёт `false` и прервёт удар. Для ранней оплаты вызовите `activation.CommitAbility()` и проверьте результат. Повторная оплата исключена. После успешного раннего вызова отмена сохраняет расход и перезарядку.

Чтобы разделить одну перезарядку между несколькими способностями, укажите одинаковый тег в **Granted Tags** их эффектов. Пока владелец имеет любой из этих тегов, запуск закрыт. `owner.IsAbilityOnCooldown(handle)` проверяет наличие тега. `owner.GetCooldownTimeRemaining(handle)` возвращает максимальное оставшееся время подходящих эффектов. У тега, добавленного вручную, таймера нет.

## Теги и блокировка

Настройки **Activation** используют [теги ASC](Attributes.md#теги-владельца). Родительский тег учитывает дочерние. Например, условие `State` выполняется при наличии `State.Stunned`.

| Поле | Когда срабатывает |
| --- | --- |
| **Activation Required Tags / Blocked Tags** | У владельца есть все обязательные теги и нет ни одного запрещённого. У Cold Strike запрещён `State.Stunned`. |
| **Target Required Tags / Blocked Tags** | Те же условия для цели. При **Target Self** проверяется сам владелец. |
| **Activation Owned Tags** | Выдаются на время запуска. При завершении, отмене или отзыве ASC снимает вклад конкретного запуска. |
| **Block Abilities With Tag** | Запрещает новые запуски других выдач с подходящим **Ability Tag** на том же ASC. Cold Strike блокирует вторую выдачу `Ability.ColdStrike` на время подготовки. |
| **Cancel Abilities With Tag** | При старте прерывает уже идущие совпадающие способности на том же ASC. |

Оглушение во время подготовки проверяется повторно при оплате. Для немедленного прерывания вызовите `CancelAbility(handle)` или настройте **Cancel Abilities With Tag** у прерывающей способности.

## Что хранится на ASC

| Объект | Что он хранит |
| --- | --- |
| [GameplayAbility](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayAbility.cs) | Общие настройки и логику для всех владельцев ассета. |
| [GameplayAbilitySpec](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayAbilitySpec.cs) | Одну выдачу, её владельца, уровень, идентификатор и текущий запуск. |
| [GameplayAbilitySpecHandle](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayAbilitySpecHandle.cs) | Идентификатор выдачи. Используйте его на том ASC, который выдал способность. |
| [GameplayAbilityActivation](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayAbilityActivation.cs) | Один запуск с целью и параметрами. У одной выдачи одновременно может быть один активный запуск. |

`GiveAbility(ability, level)` принимает уровень от 1, по умолчанию 1. Он доступен через `spec.Level`. Автоматического множителя урона нет. Список выдач доступен через `owner.ActivatableAbilities`.

После отзыва `handle.IsValid` останется истинным. Проверяйте наличие выдачи через `owner.FindAbilitySpecFromHandle(handle) != null`, а активность — через `owner.IsAbilityActive(handle)`. У [активного эффекта](Attributes.md#повторное-применение) отдельный идентификатор на ASC цели.

## Управление запуском

| Метод ASC | Поведение |
| --- | --- |
| `CanActivateAbility(handle, target, amounts)` | Проверяет доступность без запуска и списания. Убедитесь, что ASC включён, выдача свободна и выполнены требования к тегам, ресурсам и цели. |
| `TryActivateAbility(handle, target, amounts)` | Сам проверяет доступность. Для мгновенной способности может вернуть `true`, когда `spec.Activation` уже равен `null`. |
| `TryActivateAbilitiesByTag(tag, target, amounts)` | Пробует **все** совпадения, включая повторные выдачи и дочерние теги. Возвращает `true`, если запустилась хотя бы одна способность. |
| `EndAbility(handle)` / `CancelAbility(handle)` | Завершает или отменяет текущий запуск. Выдача сохраняется. |
| `CancelAllAbilities()` | Прерывает все активные запуски. ASC также вызывает этот метод при отключении. |
| `ClearAbility(handle)` | Отзывает выдачу. Повторный вызов возвращает `false`. |

Например, `owner.TryActivateAbilitiesByTag(GameplayTagManager.RequestTag("Ability"), target, amounts)` затронет все доступные способности этой ветки. Для одной конкретной атаки используйте её `handle`.

## Собственная логика

Создайте наследника `GameplayAbility` в [игровой сборке](../../Scripts/Gameplay/) `Idle.Gameplay`. Пример встроенной способности — [GameplayEffectAbility](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/GameplayEffectAbility.cs). При переопределении методов плагина в сборке игры используйте `protected override`. Если цель выбирается по особому правилу, переопределите `ResolveTarget(owner, target)`. Этот метод вызывается при проверке и запуске, поэтому выбор цели должен быть без побочных эффектов.

1. В `CanActivateAbility` проверьте условия без изменения состояния.
2. В `ActivateAbility` выполните действие или передайте `activation` обработчику события. Вызовите `activation.EndAbility()` при успехе или `activation.CancelAbility()` при прерывании.
3. Для эффекта в момент завершения переопределите `CreateCompletionEffect(activation)`. Верните `CreateTaggedSpec(effect, activation.SetByCaller)`. ASC сам применит его к цели вместе с оплатой.
4. В `EndAbility(activation, wasCancelled)` освободите ресурсы в обоих случаях. К этому моменту ASC уже очистил `spec.Activation`, поэтому используйте аргумент `activation`.

Общий ассет может использоваться несколькими персонажами одновременно. Берите владельца, цель и параметры из запуска.

См. также [жизненный цикл способностей в Unreal GAS](https://dev.epicgames.com/documentation/en-us/unreal-engine/using-gameplay-abilities-in-unreal-engine).
