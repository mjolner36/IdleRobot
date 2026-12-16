# Атрибуты и эффекты IdleRobots

Система работает локально. Как в [Unreal GAS](https://dev.epicgames.com/documentation/unreal-engine/gameplay-effects-for-the-gameplay-ability-system-in-unreal-engine), эффекты применяются через Ability System Component (ASC). В IdleRobots атрибуты определяются тегами. Итоговое значение вычисляется для конкретного запроса, поэтому один и тот же `Attribute.Damage` может давать разные бонусы для холода и огня.

## Граница между игрой и плагином

[Плагин Gameplay Ability System](../../../Plugins/GameplayAbilitySystem/README.md) содержит общую логику в сборке `GameplayAbilitySystem` и инструменты Unity в `GameplayAbilitySystem.Editor`. Обе сборки используют `BandoWare.GameplayTags`. В игровом коде подключайте пространства имён `GameplayAbilitySystem.Abilities`, `GameplayAbilitySystem.Attributes` и `GameplayAbilitySystem.Effects` по мере необходимости.

Персонажи и правила урона относятся к сборке `Idle.Gameplay`. Их код находится в [Scripts/Gameplay](../../Scripts/Gameplay/), настройки — в [Data/Gameplay](../../Data/Gameplay/). Добавляйте игровые правила через наследование и назначение ассетов. Плагин не должен ссылаться на сборку игры.

## Кто хранит состояние

| Тип | Назначение |
| --- | --- |
| [AbilitySystemComponent](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/AbilitySystemComponent.cs) | Управляет [способностями](Abilities.md), применяет эффекты к себе или цели, предоставляет `AttributeSet` и обновляет контейнер эффектов при вызове `Tick`. |
| [AttributeSet](../../../Plugins/GameplayAbilitySystem/Runtime/Attributes/AttributeSet.cs) | Хранит постоянные вклады и расход ресурсов по тегам. При чтении учитывает активные модификаторы. |
| [ActiveGameplayEffectsContainer](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/ActiveGameplayEffectsContainer.cs) | Выполняет мгновенные эффекты, хранит активные экземпляры и таймеры, управляет повторным применением и снятием. |
| [AttributeAggregator](../../../Plugins/GameplayAbilitySystem/Runtime/Attributes/AttributeAggregator.cs) | Собирает активные модификаторы одного тега в порядке применения. При запросе учитывает условия источника и цели. |
| [GameplayEffect](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/GameplayEffect.cs) | Общий ScriptableObject с настройками. Хранится в [Data/Gameplay/Effects](../../Data/Gameplay/Effects/). |
| [GameplayEffectSpec](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/GameplayEffectSpec.cs) | Одно применение. Фиксирует величины, условия, теги и параметры удара. Сами атрибуты читаются при расчёте. |
| [GameplayEffectContext](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/GameplayEffectContext.cs) | Снимок тегов источника и цели для проверки условий. |

## Просмотр ASC в Unity

1. Откройте [Tools → Gameplay Attributes](../../../Plugins/GameplayAbilitySystem/Editor/GameplayAttributesWindow.cs) и запустите Play Mode. Значения доступны и на паузе.
2. Выберите персонажа или его дочерний объект в Scene или Hierarchy. Можно также перетащить объект в верхнее поле либо найти его в списке **Scene Objects**. В список входят и неактивные объекты.
3. Включите **Lock**, чтобы следить за персонажем при смене выделения. **Ping Provider** подсветит в Hierarchy ближайший объект с компонентом, который возвращает ASC. Для дочерней модели игрока это `PlayerCharacter`.

Выбранный объект и **Lock** общие для всех вкладок. Каждая вкладка сохраняет свой поисковый запрос.

| Вкладка | Что показывает |
| --- | --- |
| **Attributes** | **Current** выводит `AttributeSet.TryGetValue` с тегами владельца, активными эффектами и расходом ресурсов. **Assigned only** скрывает незаданные атрибуты (`—`), сохраняя нули. У `Attribute.Damage` нет базы и тегов конкретного [удара](Damage.md). |
| **Effects** | Каждый активный экземпляр эффекта, его теги `Granted Tags`, длительность и остаток времени. У бессрочных эффектов стоит `Infinite`. Мгновенные эффекты в список не попадают. Наведите курсор на строку, чтобы увидеть идентификатор экземпляра. |
| **Owned Tags** | **Direct** считает прямые выдачи тега, **Total** учитывает также выдачи дочерних тегов. **Direct only** скрывает родителей с нулевым прямым счётчиком. |
| **Abilities** | Каждая [выдача способности](Abilities.md) с уровнем, тегом, состоянием и кулдауном. `Inactive` означает отсутствие текущей активации. `Tag only` означает блокировку тегом кулдауна без таймера эффекта. |

Окно только читает данные через `AttributeSet`, `ActiveGameplayEffects`, `OwnedTags` и `ActivatableAbilities`. Если список объектов пуст, проверьте наличие компонентов с интерфейсом `IAbilitySystemInterface` в загруженных сценах.

## Использование ASC

`NPCCharacter` создаёт собственный ASC, а `PlayerCharacter` возвращает ASC из `PlayerState`. Для обоих используйте `IAbilitySystemInterface.GetAbilitySystemComponent()`. При применении к себе один ASC выступает и источником, и целью.

Способность выдаётся владельцу через `GiveAbility`. Активный эффект хранится на цели. Например, атакующий может [подготовить и отменить удар](Abilities.md#первый-удар-через-ga_coldstrike). Начальные характеристики и постоянные бонусы можно применять напрямую через ASC.

В примере ниже `character` — персонаж при создании, `initialLife` — [мгновенный эффект здоровья](#начальное-здоровье), `buff` — временное усиление. Сохраните `effectHandle` до момента снятия усиления.

```csharp
var asc = character.GetAbilitySystemComponent();
asc.ApplyGameplayEffectToSelf(initialLife);  // Instant
var effectHandle = asc.ApplyGameplayEffectToSelf(buff);
var life = GameplayTagManager.RequestTag("Attribute.CurrentLife");
asc.AttributeSet.TryGetValue(life, out float currentLife);
asc.RemoveActiveGameplayEffect(effectHandle);
```

Для эффекта на другой цели вызывайте `source.ApplyGameplayEffectToTarget(effect, target)`. Оба участника здесь — ASC. [Пример удара](Damage.md) показывает передачу величин и тегов. Готовый `GameplayEffectSpec` передавайте в `ApplyGameplayEffectSpecToSelf` или `ApplyGameplayEffectSpecToTarget`.

Для симуляции без сцены создайте по одному `new AbilitySystemComponent()` на участника. Вызывайте `asc.Tick(seconds)` для каждого участника. В сцене это делают `PlayerState` и `NPCCharacter` в `Update` с `Time.deltaTime`.

## Теги владельца

[ASC](../../../Plugins/GameplayAbilitySystem/Runtime/Abilities/AbilitySystemComponent.Tags.cs) объединяет теги из трёх источников. Свойство `OwnedTags` открывает их для чтения. Каждый источник добавляет свой вклад, включая родительские теги.

| Источник | Как выдать и снять |
| --- | --- |
| Игровой код | Соедините каждый `AddLooseGameplayTag(tag)` с вызовом `RemoveLooseGameplayTag(tag)`. Снять таким способом тег эффекта или способности нельзя. |
| Действующий эффект | Заполните **Granted Tags** у `Duration` или `Infinite`. Тег действует до истечения или снятия эффекта. Допустим эффект только с тегами. |
| Активная способность | Укажите **Activation Owned Tags** в [настройках способности](Abilities.md#теги-и-блокировка). Вклад снимается при завершении или отмене запуска. |

```csharp
var stun = GameplayTagManager.RequestTag("State.Stunned");
asc.AddLooseGameplayTag(stun);
bool stunned = asc.HasMatchingGameplayTag(stun);
int sources = asc.GetGameplayTagCount(stun);
asc.RemoveLooseGameplayTag(stun);
```

Если оглушение дают два эффекта, после снятия первого счётчик снизится с 2 до 1. `HasMatchingGameplayTag(stun)` останется истинным. Запрос родителя `State` также учтёт `State.Casting`. Для точного числа добавлений одного тега используйте `asc.OwnedTags.GetExplicitTagCount(stun)`.

## Добавление тега

Выйдите из Play Mode и откройте **Tools → Gameplay Tags → + Add Tag**. Введите полное имя в `Name`, например `Attribute.Armor`, и при необходимости заполните `Comment`. В `Source File` выберите файл или `New File`. Нажмите **Add**. Родительские ветки создаются автоматически. Новый тег сразу доступен в Inspector.

Для дочернего тега нажмите **+** справа от **Edit** в строке родителя. К имени родителя уже добавлена точка. Например, для `DamageType.Elemental.Arcane` выберите **+** у `DamageType.Elemental`, допишите `Arcane` и нажмите **Add**. В `Source File` подставляется файл родителя или первый найденный файл его дочерних тегов. Выбор можно изменить.

В [ProjectSettings/GameplayTags](../../../../ProjectSettings/GameplayTags/) атрибуты хранятся в `Attributes.json`, типы урона в `DamageTypes.json`, теги атак, способностей и параметров в `Combat.json`. Поиск работает по полному имени тега и названию файла. Перед удалением через **− → Delete** проверьте ссылки в эффектах и коде.

Если внизу окна появилась кнопка **Reload Scripts**, нажмите её один раз после всех правок перед входом в Play Mode. Это обновит ссылки на теги в уже загруженных ассетах при отключённом Domain Reload.

## Переименование и комментарии

В **Tools → Gameplay Tags** нажмите **Edit** в нужной строке или дважды щёлкните по тегу. Форма откроется под поиском. Пока она открыта, дерево внизу можно фильтровать и прокручивать. Измените полное имя в `Name` или описание в `Comment`. Нажмите **Save** для сохранения или **Cancel** для отмены.

При переименовании ветки форма покажет число дочерних тегов, которые тоже будут переименованы. Если один тег объявлен в нескольких JSON-файлах, изменения применяются ко всем его объявлениям. Теги, объявленные в C#, редактируются в коде.

Например, после переименования `Attribute.Armor` в `Attribute.Plating` оба вызова `GameplayTagManager.RequestTag` вернут один тег с именем `Attribute.Plating`. Старое имя хранится в `FormerNames` рядом с новым. Не удаляйте этот список, пока остаются ссылки в коде, ассетах или сохранениях. Для возврата прежнего имени снова используйте **Edit**.

Перенаправления работают при загрузке одиночных тегов и контейнеров в редакторе и игре. Сравнение произвольных строк, например `tag.Name == "Attribute.Armor"`, останется сравнением со старым текстом. Сравнивайте сами теги. Если переносите тег к другому родителю, проверьте условия эффектов, зависящие от иерархии.

## Создание эффекта

1. Проверьте нужный тег в [GameplayTags](../../../../ProjectSettings/GameplayTags/). Для нового атрибута используйте ветку `Attribute.*`.
2. В папке эффектов выберите **Create → Gameplay → Gameplay Effect**. Назовите ассет с префиксом `GE_`.
3. Выберите время действия. В **Modifiers** задайте атрибут и операцию. Для **Magnitude Source → Constant** укажите величину в **Magnitude**. Для **Set By Caller** передайте значение в словаре по тегу самого атрибута.
4. Если бонус условный, заполните требования к источнику или цели. Должны присутствовать все обязательные теги и отсутствовать все запрещённые. Холод `DamageType.Elemental.Cold` удовлетворяет требованию `DamageType.Elemental`.

## Начальное здоровье

Для примеров с 500 HP создайте отдельный эффект, например `GE_InitialLife`. Готового ассета начального здоровья в проекте пока нет.

| Поле в Inspector | Значение |
| --- | --- |
| **Lifetime** | `Instant` |
| **Modifiers** | Один элемент |
| **Attribute** | `Attribute.CurrentLife` |
| **Operation** | `Flat` |
| **Magnitude Source** | `Constant` |
| **Magnitude** | `500` |

Оставьте требования по тегам и список **Execution Calculations** пустыми. Примените эффект один раз при создании цели через `target.ApplyGameplayEffectToSelf(initialLife)`. Каждое повторное применение добавляет ещё 500 HP. `Attribute.MaximumLife` пока не задаёт начальное здоровье и не ограничивает его.

## Время действия

| Режим | Поведение |
| --- | --- |
| `Instant` | Проверяет условия один раз, добавляет постоянные вклады и выполняет расчёты. Возвращает пустой дескриптор. |
| `Infinite` | Проверяет условия при чтении. Действует до снятия. |
| `Duration` | Работает как `Infinite` и снимается по таймеру. Длительность должна быть конечной и больше нуля. |

При передаче ассета ASC создаёт новый `GameplayEffectSpec`. Результат `effect.CreateSpec(...)` рассчитан на одну попытку применения. При повторной атаке создайте новый экземпляр. [GameplayAbilitySpec](Abilities.md#что-хранится-на-asc) при этом сохраняется до отзыва способности.

У мгновенного эффекта изменения цели фиксируются после успешного завершения всех расчётов. Ошибка во второй операции отменяет и первую.

**Asset Tags** и `dynamicAssetTags` описывают применение эффекта. Например, атака с `Attack.Melee` не выдаёт владельцу постоянный тег ближнего боя. Для действующего статуса используйте **Granted Tags**. Эффект `Instant` не может выдавать такие теги.

При мгновенном применении ASC объединяет теги владельцев источника и цели с переданным `GameplayEffectContext`. Теги эффекта и способности дополняют сторону источника. При чтении атрибута без контекста обе стороны относятся к владельцу. Если передать контекст прямо в `TryGetValue` или `EvaluateWithBaseValue`, используются теги этого запроса.

## Формула и приоритет

[Расчёт модификаторов](../../../Plugins/GameplayAbilitySystem/Runtime/Attributes/AttributeModifierTotals.cs) использует группировку, знакомую по [Path of Exile](https://www.poewiki.net/wiki/Damage#Damage_calculation). Ограничения множителей и приоритет `Override` реализованы в плагине.

```text
обычное значение = (база + Σ Flat) × max(0, 1 + Σ Increased) × Π max(0, 1 + Moreᵢ) / делитель
делитель = 1 + Σ DivideAdditive. Если результат неположительный, используется 1.
```

| Операция | Что указать в Inspector | Результат |
| --- | --- | --- |
| `Flat` | 20 | Прибавить 20 единиц к базе. |
| `Increased` | 0,30 и −0,10 | Сложить доли и умножить на 1,20. |
| `More` | 0,50 и −0,20 | Последовательно умножить на 1,50 и 0,80. |
| `DivideAdditive` | 0,25 и 0,75 | Разделить на 2. Так можно уменьшать время ожидания. |
| `Override` | 42, слой 5 | Заменить результат формулы на 42. Только для активных эффектов. |

При базе 100 получается `(100 + 20) × 1,20 × 1,50 × 0,80 = 172,8`. Подходящий `Override` заменяет и базу, и бонусы. Выигрывает больший `Layer`, затем более позднее применение, затем последний модификатор внутри эффекта. Снятие победителя открывает следующий доступный результат. Списание уже полученного урона учитывается отдельно.

## Повторное применение

Контейнер цели группирует эффекты по ссылке на ассет. При `Stack Limit > 0` каждый экземпляр имеет собственный таймер. На пределе новое применение игнорируется. При нуле работает политика повтора.

- `Ignore` оставляет прежний экземпляр.
- `Replace` заменяет его новым. При замене временного бонуса к здоровью полученный урон сохраняется.
- `RefreshDuration` перезапускает таймер с новой длительностью и сохраняет прежние величины.

При `Ignore`, `RefreshDuration` и достижении лимита стеков контейнер возвращает идентификатор уже действующего эффекта. Учитывайте это при отмене способности. Снятие по такому идентификатору затронет прежнее усиление.

У [ActiveGameplayEffectHandle](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/ActiveGameplayEffectHandle.cs) свойство `IsValid` проверяет только наличие идентификатора. На ASC цели вызывайте `IsEffectActive(handle)` для проверки активности и `RemoveActiveGameplayEffect(handle)` для снятия. `spec.DurationSeconds` хранит исходную длительность. `GetGameplayEffectTimeRemaining(handle)` возвращает оставшиеся секунды, положительную бесконечность для `Infinite` и ноль для неактивного эффекта.

## Чтение и проверка

`asc.AttributeSet.TryGetValue(tag, out value, context)` возвращает `false` и ноль для отсутствующего атрибута. `asc.AttributeSet.EvaluateWithBaseValue(tag, 100f, context)` подставляет базу для одного запроса. Сохранённое значение от этого не меняется.

## Добавление нового расчёта

В [Scripts/Gameplay/Executions](../../Scripts/Gameplay/Executions/) создайте наследника [GameplayEffectExecutionCalculation](../../../Plugins/GameplayAbilitySystem/Runtime/Effects/GameplayEffectExecutionCalculation.cs) в пространстве имён `Idle.Gameplay.Executions`. Подключите `GameplayAbilitySystem.Effects` и переопределите `protected override void Execute(in GameplayEffectExecution execution)`. Пример реализации — [DamageExecutionCalculation](../../Scripts/Gameplay/Executions/DamageExecutionCalculation.cs).

- Читайте атрибуты через `execution.Source` и `execution.Target`. Если расчёту нужен источник, проверьте его наличие.
- Используйте `execution.Context` для проверки условий и `execution.SetByCaller` для параметров применения. Для списания ресурса цели вызовите `execution.Spend(resource, amount)`.
- Для отдельных компонентов удара `execution.WithSourceTags(tags)` использует переданный буфер тегов без копирования. Изменения буфера сразу видны в контексте. Ограничьте его использование текущим расчётом и храните временные данные в локальных переменных.

Создайте ассет `EC_*` в [Data/Gameplay/Executions](../../Data/Gameplay/Executions/) и добавьте его в `Execution Calculations` мгновенного эффекта. Расчёты выполняются в порядке списка после модификаторов. Они получают наборы атрибутов источника и цели. Вложенные применения на той же цели не поддерживаются.

Для проверки повторите [удар с несколькими типами урона](Damage.md). При начальном здоровье 500 без бонусов должно остаться 360, а с четырьмя эффектами из примера — 268.
