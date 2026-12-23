# Правила анализатора

[English](../en/analyzer-rules.md) | [Русский](analyzer-rules.md)

Filin поставляет анализаторы Roslyn для source generation и контрактов decider-типов. У каждого правила есть стабильный ID, стандартная категория `Usage` и уровень `Warning`. Диагностики и их описания локализованы для английской и русской локалей IDE.

## FILIN001

**Название:** Реализация IWithQueryTags должна быть partial

**Категория:** `Usage`

**Уровень:** `Warning`

### Причина

Тип реализует `Filin.IWithQueryTags` или производный интерфейс, например `ICommand<TState>`, но не объявлен как `partial`, а генератору нужно добавить в него метод `GetTags()`.

### Как исправить

Отметьте тип как `partial` или реализуйте `GetTags()` вручную.

Неправильно:

```csharp
public sealed class CreateCourse : ICommand<ActiveCourses>;
```

Правильно:

```csharp
public sealed partial class CreateCourse : ICommand<ActiveCourses>;
```

## FILIN002

**Название:** Реализация IDecider требует [Decider]

**Категория:** `Usage`

**Уровень:** `Warning`

### Причина

Класс или структура реализует `Filin.IDecider<TCommand, TState>`, но не помечен `Filin.DeciderAttribute`. Генератор кода обнаруживает decider-типы только через этот атрибут, поэтому без него реализация будет проигнорирована.

### Как исправить

Добавьте `[Decider]` к типу decider-класса. Code fix добавляет атрибут, сохраняя существующие атрибуты и документацию.

Неправильно:

```csharp
public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
{
}
```

Правильно:

```csharp
[Decider]
public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
{
}
```

## FILIN003

**Название:** [Decider] требует реализации IDecider

**Категория:** `Usage`

**Уровень:** `Warning`

### Причина

Класс или структура помечены `[Decider]`, но не реализуют `Filin.IDecider<TCommand, TState>`. Атрибут без реализации интерфейса создаёт вводящее в заблуждение объявление decider-типа.

### Как исправить

Удалите `[Decider]`, если тип не является decider-классом, или реализуйте `IDecider<TCommand, TState>` с требуемыми статическими методами `Decide`. Code fix умеет удалить атрибут или, когда корректная статическая сигнатура `Decide` однозначно задаёт типы, добавить интерфейс: двухпараметрический `Decide(command, state)` фиксирует пару типов, а однопараметрический `Decide(command)` выводит состояние из реализации `ICommand<TState>` у команды.

Неправильно:

```csharp
[Decider]
public sealed class CreateCourseDecider;
```

Правильно:

```csharp
[Decider]
public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
{
    public static DecideResult Decide(CreateCourse command) => ...;

    public static DecideResult Decide(CreateCourse command, ActiveCourses state) => ...;
}
```
