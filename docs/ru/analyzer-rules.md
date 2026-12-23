# Правила анализатора

[English](../en/analyzer-rules.md) | [Русский](analyzer-rules.md)

Filin поставляет анализаторы Roslyn для source generation и контрактов decider-типов. У каждого правила есть стабильный ID, стандартная категория `Usage` и уровень `Warning`. Диагностики и их описания локализованы для английской и русской локалей IDE.

## FILIN001

**Название:** Типы с генерируемыми членами должны быть partial

**Категория:** `Usage`

**Уровень:** `Warning`

### Причина

Генератору кода нужно добавить члены в тип или в его объемлющие типы, но один из них не объявлен `partial`. Это происходит, когда тип:

- реализует `Filin.IWithQueryTags` или производный интерфейс, например `ICommand<TState>`, и не имеет реализации `GetTags()`;
- использует `[QueryEventTypes]`, `[QueryTags]` или `[QueryTagParameters]` со значениями, для которых создаются query-члены;
- реализует `IProjector` и использует `[ProjectorId]` с непустым именем проектора.

### Как исправить

Отметьте тип и его объемлющие типы как `partial` или реализуйте генерируемые члены вручную, где это применимо. Code fix добавляет `partial` целевому типу и всем не-`partial` объемлющим типам.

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
