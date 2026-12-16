# Gameplay Ability System

Плагин для локальной игры в Unity. Один `AbilitySystemComponent` (ASC) хранит атрибуты, эффекты, теги и выданные способности одного владельца.

## Подключение

1. Скопируйте папку `GameplayAbilitySystem` вместе с файлами `.meta`. Подключите пакет `com.bandoware.gameplaytags` со сборкой `BandoWare.GameplayTags`.
2. В игровом `.asmdef` добавьте ссылки на `GameplayAbilitySystem` и `BandoWare.GameplayTags`. Сборка `GameplayAbilitySystem.Editor` загружается только в редакторе.
3. В **Tools → Gameplay Tags** зарегистрируйте теги игры. Для атрибутов используйте ветку `Attribute`, для способностей — `Ability`.
4. Объявите у владельца поле `[SerializeField] private AbilitySystemComponent asc = new(initiallyActive: false);`. В Inspector заполните **Starting Effects** и **Starting Abilities** внутри ASC. В `Awake` вызовите `asc.Initialize()`. Каждый экземпляр ASC применяет стартовые эффекты и выдаёт способности один раз.
5. Вызывайте `asc.Activate()` в `OnEnable`, `asc.Tick(Time.deltaTime)` в `Update` и `asc.Deactivate()` в `OnDisable`. Отключение отменяет активные способности и приостанавливает таймеры эффектов.
6. Реализуйте [IAbilitySystemInterface](Runtime/Abilities/IAbilitySystemInterface.cs) на компоненте владельца. Персонаж может возвращать тот же ASC через этот интерфейс. Обновляйте каждый ASC только у владельца. Окно наблюдения находит компоненты по интерфейсу.

Для симуляции без сцены создайте `new AbilitySystemComponent()`. Такой экземпляр сразу активен. Для продвижения времени вызывайте `Tick(seconds)`.

## Структура

| Папка | Назначение |
| --- | --- |
| [Runtime/Abilities](Runtime/Abilities/) | ASC, выдача, активация и отмена способностей, стоимость, кулдауны и блокировки. |
| [Runtime/Attributes](Runtime/Attributes/) | Значения по тегам и операции Flat, Increased, More, DivideAdditive, Override. |
| [Runtime/Effects](Runtime/Effects/) | Определения, применения и таймеры эффектов, условия модификаторов и расчёты. |
| [Editor](Editor/) | Окно **Tools → Gameplay Attributes** и инспектор модификаторов. |

## Интеграция с игрой

Храните персонажей, определения тегов, игровые ассеты и конкретные формулы в игре. Для начальных значений создайте `GameplayEffect` с временем жизни `Instant` и модификаторами `Flat`. Пример ручной выдачи предполагает пустые стартовые списки ASC.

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

Для собственной механики наследуйте `GameplayAbility` или [GameplayEffectExecutionCalculation](Runtime/Effects/GameplayEffectExecutionCalculation.cs) в игровой сборке. У расчёта переопределите `protected override void Execute(in GameplayEffectExecution execution)`. Читайте параметры из `execution.SetByCaller`, а списания проводите через `execution.Spend`. Контейнер применяет изменения цели после всех расчётов. При исключении он отбрасывает ожидающие изменения.

Для бонусов, рассчитанных во время игры, передайте список `GameplayEffectModifierDefinition` в `GameplayEffect.CreateRuntimeInfinite`. Фабрика копирует значения и условия. Если указан `requiredOwnerTag`, при каждом чтении атрибута проверяются текущие теги владельца эффекта. Условия источника и цели по-прежнему используют контекст запроса. Для независимых бонусов создавайте отдельные определения. При снятии каждого бонуса вызовите `RemoveActiveGameplayEffect` с его дескриптором, затем уничтожьте созданное определение через `Object.Destroy`.

Операция `DivideAdditive` делит результат после `Flat`, `Increased` и `More` на единицу плюс сумму долей. Два бонуса по 0,5 сокращают задержку с 4 до 2 секунд. При нулевом или отрицательном делителе значение сохраняется. `Override` по-прежнему задаёт итог напрямую.

В Play Mode выберите объект через Hierarchy или **Scene Objects**. Вкладки **Attributes**, **Effects**, **Owned Tags** и **Abilities** показывают состояние одного ASC. **Lock** закрепляет выбор при переключении между объектами.
