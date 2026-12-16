# Gameplay Ability System

Плагин для локальной игры в Unity. Один `AbilitySystemComponent` (ASC) хранит атрибуты, эффекты, теги и выданные способности одного владельца.

## Подключение

1. Скопируйте папку `GameplayAbilitySystem` вместе с файлами `.meta`. Подключите пакет `com.bandoware.gameplaytags` со сборкой `BandoWare.GameplayTags`.
2. В игровом `.asmdef` добавьте ссылки на `GameplayAbilitySystem` и `BandoWare.GameplayTags`. Сборка `GameplayAbilitySystem.Editor` загружается только в редакторе.
3. В **Tools → Gameplay Tags** зарегистрируйте теги игры. Для атрибутов используйте ветку `Attribute`, для способностей — `Ability`.
4. Добавьте ASC на объект владельца. Если персонаж получает ASC с другого объекта, реализуйте [IAbilitySystemInterface](Runtime/Abilities/IAbilitySystemInterface.cs). Этот же интерфейс использует окно наблюдения.

## Структура

| Папка | Назначение |
| --- | --- |
| [Runtime/Abilities](Runtime/Abilities/) | ASC, выдача, активация и отмена способностей, стоимость, кулдауны и блокировки. |
| [Runtime/Attributes](Runtime/Attributes/) | Значения по тегам и операции Flat, Increased, More, Override. |
| [Runtime/Effects](Runtime/Effects/) | Определения, применения и таймеры эффектов, условия модификаторов и расчёты. |
| [Editor](Editor/) | Окно **Tools → Gameplay Attributes** и инспектор модификаторов. |

## Интеграция с игрой

Храните персонажей, определения тегов, игровые ассеты и конкретные формулы в игре. Для начальных значений создайте `GameplayEffect` с временем жизни `Instant` и модификаторами `Flat`. Передайте эффект и способность из Inspector.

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

В Play Mode выберите объект через Hierarchy или **Scene Objects**. Вкладки **Attributes**, **Effects**, **Owned Tags** и **Abilities** показывают состояние одного ASC. **Lock** закрепляет выбор при переключении между объектами.
