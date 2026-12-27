# Правила анализатора

[English](../en/analyzer-rules.md) | [Русский](analyzer-rules.md)

Filin поставляет анализаторы Roslyn для source generation, контрактов типов, типов событий, выборки запросов и тегов событий. У каждого правила есть стабильный ID, стандартная категория Roslyn и уровень `Warning`. Диагностики и их описания локализованы для английской и русской локалей IDE.

## Обзор правил

| ID | Название | Тема | Категория | Code fix |
| --- | --- | --- | --- | --- |
| [FILIN101](#filin101) | Типы с генерируемыми членами должны быть partial | Генерация | `Usage` | Добавить `partial` |
| [FILIN201](#filin201) | Реализации IDecider не хватает `[Decider]` | Контракты типов | `Usage` | Добавить `[Decider]` |
| [FILIN202](#filin202) | `[Decider]` требует реализации `IDecider` | Контракты типов | `Usage` | Реализовать `IDecider` или удалить атрибут |
| [FILIN203](#filin203) | У реализации IProjector нет атрибута обнаружения | Контракты типов | `Usage` | Добавить `[Projector]` или `[ChainedProjector]` |
| [FILIN204](#filin204) | `[Projector]` или `[ChainedProjector]` требует соответствующего интерфейса | Контракты типов | `Usage` | Реализовать соответствующий интерфейс или удалить атрибут |
| [FILIN205](#filin205) | Некорректное имя проектора | Контракты типов | `Naming` | Удалить или заменить имя |
| [FILIN206](#filin206) | Некорректное объявление составного проектора | Контракты типов | `Design` | Исправить дескриптор или стадии |
| [FILIN207](#filin207) | Некорректный источник тега стадии | Контракты типов | `Design` | Исправить источник тега |
| [FILIN208](#filin208) | Стадии цепочки используют один тип события | Контракты типов | `Design` | Назначить тип события одной стадии |
| [FILIN301](#filin301) | Неизвестный тип события в `[QueryEventTypes]` | Типы событий | `Design` | Удалить или заменить значение |
| [FILIN302](#filin302) | Некорректное имя типа события | Типы событий | `Naming` | Удалить или заменить имя |
| [FILIN303](#filin303) | Тип события не выбирается запросами | Типы событий | `Design` | Удалить `[EventType]` |
| [FILIN304](#filin304) | Дублирующийся тип события | Типы событий | `Design` | Увеличить версию |
| [FILIN401](#filin401) | `[QueryTagParameters]` не соответствует тегам событий | Запросы | `Design` | Удалить параметр |
| [FILIN402](#filin402) | `[QueryTags]` не соответствует тегам событий | Запросы | `Design` | Удалить тег |
| [FILIN403](#filin403) | `[QueryEventTypes]` не объявлен для идентификатора запроса | Запросы | `Usage` | Добавить, изменить id или удалить |
| [FILIN404](#filin404) | Проектор требует `[QueryEventTypes]` | Запросы | `Usage` | Добавить `[QueryEventTypes]` |
| [FILIN501](#filin501) | Тег `[EventTag]` игнорируется проектором | Теги | `Design` | Удалить или заменить тег |
| [FILIN502](#filin502) | Некорректное имя тега | Теги | `Naming` | Удалить или заменить тег |

## ID правил и категории

ID правил сгруппированы по темам; первая цифра после `FILIN` задаёт блок:

- `1xx` — source generation и partial-типы;
- `2xx` — контракты типов decider и projector;
- `3xx` — типы событий;
- `4xx` — выборка событий запросами и теги запросов;
- `5xx` — теги событий команд, запросов и проекторов;
- `6xx`–`9xx` — резерв для будущих тем.

Новое правило получает следующий свободный номер в своём блоке; `FILINx00` не используется, удалённые номера не переиспользуются. Блок — только ориентир для навигации и выделения номеров. Категория Roslyn выбирается независимо по смыслу правила: ошибки проектирования доменной логики получают `Design`, технические требования генерации — `Usage`, ограничения на имена-идентификаторы — `Naming`.

Настроить правило по ID:

```ini
[*.cs]
dotnet_diagnostic.FILIN301.severity = error
```

Или всю стандартную категорию целиком:

```ini
[*.cs]
dotnet_analyzer_diagnostic.category-Design.severity = warning
dotnet_analyzer_diagnostic.category-Naming.severity = suggestion
```

## FILIN101

**Название:** Типы с генерируемыми членами должны быть partial

**Категория:** `Usage`

**Уровень:** `Warning`

### Причина

Генератору кода нужно добавить члены в тип или в его объемлющие типы, но один из них не объявлен `partial`. Это происходит, когда тип:

- реализует `Filin.IWithQueryTags` или производный интерфейс, например `ICommand<TState>`, и не имеет реализации `GetTags()`;
- использует `[QueryEventTypes]`, `[QueryTags]` или `[QueryTagParameters]` со значениями, для которых создаются query-члены;
- реализует `IProjector` и использует `[Projector]` с непустым именем проектора.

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

## FILIN201

**Название:** Реализации IDecider не хватает [Decider]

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

## FILIN202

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

## FILIN203

**Название:** У реализации IProjector нет атрибута обнаружения

**Категория:** `Usage`

**Уровень:** `Warning`

### Причина

Класс или структура реализует интерфейс проектора, но не помечен соответствующим атрибутом обнаружения:

- обычная реализация `Filin.IProjector<TState>` требует `[Projector]`;
- дескриптор составного проектора, реализующий `Filin.IChainedProjector<TState>`, требует `[ChainedProjector]`.

Генератор кода обнаруживает проекторы только через эти атрибуты, поэтому без них реализация не получит сгенерированные `ProjectorId` и метаданные проекции. Дескриптор составного проектора только с `[Projector]` также диагностируется.

### Как исправить

Добавьте `[Projector("...")]` к обычному проектору или `[ChainedProjector("...")]` к дескриптору составного проектора, заменив placeholder на уникальное имя проектора. Code fix добавляет подходящий атрибут и выводит имя по умолчанию из имени типа, удаляя завершающий `Projector`, а затем завершающий `State`; например, `CreateCourseProjector` превращается в `[Projector("CreateCourse")]`. Существующие атрибуты и документация сохраняются.

Неправильно:

```csharp
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>
{
}
```

Правильно:

```csharp
[Projector("CreateCourse")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>
{
}
```

Для дескриптора составного проектора:

```csharp
[ChainedProjector("LoanStateProjector")]
public sealed partial class LoanStateProjector : IChainedProjector<LoanState>
{
}
```

## FILIN204

**Название:** [Projector] или [ChainedProjector] требует соответствующего интерфейса

**Категория:** `Usage`

**Уровень:** `Warning`

### Причина

Класс или структура помечены атрибутом обнаружения проектора без соответствующего интерфейса:

- `[Projector]` требует реализации `Filin.IProjector<TState>`;
- `[ChainedProjector]` требует реализации `Filin.IChainedProjector<TState>`.

Атрибут без реализации соответствующего интерфейса создаёт вводящее в заблуждение объявление проектора.

### Как исправить

Удалите атрибут, если тип не является проектором, или реализуйте соответствующий интерфейс с требуемыми статическими методами проекции. Code fix умеет удалить атрибут или, когда корректный статический метод `Project` однозначно задаёт тип состояния, добавить интерфейс: однопараметрический `Project(DcbEventSequenced)` выводит состояние из возвращаемого типа, а двухпараметрический `Project(DcbEventSequenced, TState)` требует совпадения параметра состояния и возвращаемого типа. Для `[ChainedProjector]` code fix добавляет `IChainedProjector<TState>`.

Неправильно:

```csharp
[Projector("CreateCourse")]
public sealed class CreateCourseProjector;
```

Правильно:

```csharp
[Projector("CreateCourse")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>
{
    public static CreateCourseState Project(DcbEventSequenced domainEvent) => ...;

    public static CreateCourseState Project(DcbEventSequenced domainEvent, CreateCourseState state) => ...;
}
```

## FILIN205

**Название:** Некорректное имя проектора

**Категория:** `Naming`

**Уровень:** `Warning`

### Причина

Имя проектора в `[Projector]` или `[ChainedProjector]` равно `null`, пустое или содержит только пробелы; начинается или заканчивается пробельным символом; содержит управляющий символ (`\t`, `\r`, `\n` и подобные); содержит невидимый форматирующий символ Unicode, например пробел нулевой ширины; или содержит разделитель строк или абзацев (`U+2028`, `U+2029`). Видимые пробельные символы Unicode категории `Zs` (например, обычный пробел или NBSP) допустимы только внутри имени, между непробельными символами. Символ `@` допустим внутри имени, кроме случая, когда имя оканчивается на `@` с последующими цифрами (например, `"CreateCourse@1"`) и аргумент версии атрибута не указан: такое имя дублирует каноническую форму `Name@Version`.

### Как исправить

Удалите недопустимые символы из имени и обрежьте пробелы по краям. Code fix может заменить некорректное имя очищенным, удалить атрибут `[Projector]` или `[ChainedProjector]`, если валидное имя получить нельзя, или, если имя оканчивается на `@<цифры>` и версия не указана, перенести версию в аргумент соответствующего атрибута.

Неправильно:

```csharp
[Projector("   ")]
public sealed partial class EmptyProjector : IProjector<EmptyState>;

[Projector(" CreateCourse ")]
public sealed partial class PaddedProjector : IProjector<CreateCourseState>;

[Projector("CreateCourse@1")]
public sealed partial class VersionedProjector : IProjector<CreateCourseState>;
```

Правильно:

```csharp
[Projector("Create Course")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;

[Projector("CreateCourse", 1)]
public sealed partial class CreateCourseV1Projector : IProjector<CreateCourseState>;

[Projector("Course@Created")]
public sealed partial class CourseAtCreatedProjector : IProjector<CreateCourseState>;
```

## FILIN206

**Название:** Некорректное объявление составного проектора

**Категория:** `Design`

**Уровень:** `Warning`

### Причина

Тип, помеченный `[ChainedProjector]`, не удовлетворяет контракту составного проектора. Дескриптор должен реализовывать `Filin.IChainedProjector<TState>`; атрибуты `[ChainStage]` должны иметь сквозную нумерацию от `1` в порядке объявления; каждый проектор стадии из `typeof(...)` должен реализовывать `Filin.IProjector<TStageState>`; а каждая стадия должна указывать публичное читаемое и init-свойство типа составного состояния, тип которого совпадает с типом состояния стадии (nullable-состояния стадий допустимы). Тип составного состояния должен быть доступным неабстрактным классом (включая record class; структуры и record struct отклоняются) и иметь публичный конструктор без параметров. Полный контракт объявления и поведение runtime — в [Цепочках чтений](chained-reads.md).

### Как исправить

Реализуйте `IChainedProjector<TState>` в дескрипторе, задайте `[ChainStage]` с номерами `1..N`, ссылайтесь на проекторы, реализующие `IProjector<TState>`, объявите составное состояние доступным неабстрактным классом или record class и добавьте соответствующие публичные `init`-свойства в составное состояние. Диагностика указывается на проблемном аргументе атрибута или объявлении дескриптора.

Неправильно:

```csharp
public sealed record LoanState
{
    public CopyState? Copy { get; init; }
}

[ChainedProjector("LoanStateProjector")]
[ChainStage(2, typeof(CopyStateProjector), nameof(LoanState.Copy))]
sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
```

Правильно:

```csharp
public sealed record LoanState
{
    public CopyState? Copy { get; init; }
}

[ChainedProjector("LoanStateProjector")]
[ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
```

## FILIN207

**Название:** Некорректный источник тега стадии

**Категория:** `Design`

**Уровень:** `Warning`

### Причина

Атрибут `[ChainStageTag]` составного проектора ссылается на неизвестную стадию, называет параметр тега, не объявленный проектором стадии в `[QueryTagParameters]`, не задаёт источник тега или использует недопустимое сочетание источника. Источником тега служит либо тег команды (без `FromStage`, при необходимости с переименованием через `From`), либо публичное свойство состояния более ранней стадии (`FromStage` вместе с `FromState`). `From` нельзя сочетать с `FromStage` или `FromState`; `FromStage` должен ссылаться на ранее объявленную стадию и требует `FromState`; `FromState` должен указывать на публичное читаемое свойство поддерживаемого скалярного или коллекционного типа; источник с разветвлением коллекции допустим только в элементах запроса с одним параметром тега. Поддерживаемые типы источников тегов, правила разветвления и закрытые проектные решения описаны в [Цепочках чтений](chained-reads.md).

### Как исправить

Добавьте ровно один `[ChainStageTag]` для каждого параметра тега, объявленного проектором стадии, укажите более раннюю стадию в `FromStage`, сошлитесь на публичное поддерживаемое свойство в `FromState` и удалите либо `From`, либо `FromState`, если заданы оба. Разделите элементы запроса с несколькими параметрами, чтобы параметр тега с разветвлением коллекции был единственным в своём элементе запроса.

Неправильно:

```csharp
[ChainedProjector("LoanStateProjector")]
[ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.BorrowerId), From = "member")]
sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
```

Правильно:

```csharp
[ChainedProjector("LoanStateProjector")]
[ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.BorrowerId))]
sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
```

## FILIN208

**Название:** Стадии цепочки используют один тип события

**Категория:** `Design`

**Уровень:** `Warning`

### Причина

Две стадии составного проектора объявляют один и тот же тип события в атрибутах `[QueryEventTypes]`, либо стадия с wildcard и пустым `[QueryEventTypes]` сосуществует с другими стадиями. Генератор направляет каждое событие ровно в одну стадию; пересекающаяся принадлежность событий делает проекцию неоднозначной. Поведение runtime до неподвижной точки и правила владения событиями стадиями — в [Цепочках чтений](chained-reads.md).

### Как исправить

Назначьте каждый тип события единственной стадии и удалите повторяющиеся типы событий из других стадий. Стадия с wildcard, принимающая любой тип события, должна быть единственной стадией цепочки.

Неправильно:

```csharp
[QueryEventTypes("CopyLent")]
public sealed partial class CopyStateProjector : IProjector<CopyState>;

[QueryEventTypes("CopyLent")]
public sealed partial class MemberStateProjector : IProjector<MemberState>;
```

Правильно:

```csharp
[QueryEventTypes("CopyLent")]
public sealed partial class CopyStateProjector : IProjector<CopyState>;

[QueryEventTypes("MemberSuspended")]
public sealed partial class MemberStateProjector : IProjector<MemberState>;
```

## FILIN301

**Название:** Неизвестный тип события в [QueryEventTypes]

**Категория:** `Design`

**Уровень:** `Warning`

### Причина

Значение `[QueryEventTypes]` не соответствует ни одному типу события, объявленному через `[EventType]` в текущей компиляции или её ссылках. Имена типов событий сравниваются точно, включая версию. Событие версии `0` использует имя без суффикса, а ненулевая версия — форму `Name@Version`.

### Как исправить

Укажите объявленное каноническое имя типа события или удалите неверное значение из `[QueryEventTypes]`. Code fix умеет удалить значение (а при отсутствии оставшихся типов событий — весь атрибут), заменить его на существующую версию того же имени события или заменить на похожее объявленное имя типа события.

Неправильно:

```csharp
[EventType("CourseRenamed", 1)]
public sealed class CourseRenamedV1;

[QueryEventTypes("CourseRenamed")]
public sealed partial class CourseProjector : IProjector<CourseState>;
```

Правильно:

```csharp
[EventType("CourseRenamed", 1)]
public sealed class CourseRenamedV1;

[QueryEventTypes("CourseRenamed@1")]
public sealed partial class CourseProjector : IProjector<CourseState>;
```

## FILIN302

**Название:** Некорректное имя типа события

**Категория:** `Naming`

**Уровень:** `Warning`

### Причина

Имя типа события в `[EventType]` или `[QueryEventTypes]` пустое, равно `null` или состоит только из пробельных символов; начинается или заканчивается пробельным символом; содержит управляющий символ (`\t`, `\r`, `\n` и аналогичные); содержит невидимый форматирующий символ Unicode, например zero-width space; или содержит разделитель строк или абзацев (`U+2028`, `U+2029`). Видимые пробельные символы категории `Zs` (например, обычный пробел или NBSP) допустимы только внутри имени, между непробельными символами. Символ `@` также допустим, кроме случая, когда имя в `[EventType]` оканчивается на `@` с последующими цифрами (например, `"CourseCreated@1"`), а аргумент версии атрибута не указан: такое имя неоднозначно с канонической формой `Name@Version`.

### Как исправить

Удалите недопустимые символы из имени и обрежьте пробелы в начале и конце, а для `[QueryEventTypes]` укажите объявленное имя типа события. Code fix умеет заменить неверное значение на существующее объявленное имя после удаления недопустимых символов и обрезки пробелов или удалить значение (а при отсутствии оставшихся значений — весь атрибут). Для `[EventType]` code fix умеет заменить имя после удаления недопустимых символов и обрезки пробелов или удалить атрибут `[EventType]`, если валидное имя не остаётся. Если имя в `[EventType]` оканчивается на `@<цифры>`, а аргумент версии не указан, code fix «Перенести версию в аргумент [EventType]» переписывает `[EventType("CourseCreated@1")]` в `[EventType("CourseCreated", 1)]`.

Неправильно:

```csharp
[EventType("   ")]
public sealed class EmptyName;

[EventType(" CourseCreated ")]
public sealed class PaddedName;

[EventType("Course Created@1")]
public sealed class CourseCreated;
```

Правильно:

```csharp
[EventType("Course Created")]
public sealed class CourseCreated;

[EventType("Course Created", 1)]
public sealed class CourseCreatedV1;

[EventType("Course@Created")]
public sealed class CourseAtCreated;

[QueryEventTypes("Course Created", "Course Created@1")]
public sealed partial class CourseProjector : IProjector<CourseState>;
```

## FILIN303

**Название:** Тип события не выбирается запросами

**Категория:** `Design`

**Уровень:** `Warning`

### Причина

Тип события, объявленный через `[EventType]`, не упоминается ни в одном атрибуте `[QueryEventTypes]` в текущей компиляции или в её ссылках. Имена типов событий сравниваются точно, включая версию: событие версии `0` указывается как `Name`, а ненулевая версия — как `Name@Version`. Ссылка на `Name` не использует `Name@1`, и наоборот.

### Как исправить

Укажите каноническое имя типа события в атрибуте `[QueryEventTypes]` запроса или удалите неиспользуемый атрибут `[EventType]`. Code fix удаляет атрибут `[EventType]`, сохраняя объявление типа, остальные атрибуты, комментарии и документацию.

Неправильно:

```csharp
[EventType("CourseCreated")]
public sealed class CourseCreated;

[EventType("CourseRenamed", 1)]
public sealed class CourseRenamedV1;

[QueryEventTypes("CourseCreated")]
public sealed class Projector;
```

Правильно:

```csharp
[EventType("CourseCreated")]
public sealed class CourseCreated;

[EventType("CourseRenamed", 1)]
public sealed class CourseRenamedV1;

[QueryEventTypes("CourseCreated", "CourseRenamed@1")]
public sealed class Projector;
```

## FILIN304

**Название:** Дублирующийся тип события

**Категория:** `Design`

**Уровень:** `Warning`

### Причина

Объявление `[EventType]` использует каноническое имя типа события, которое уже объявлено другим типом в текущей компиляции или в подключённой сборке. Имена сравниваются точно, включая версию: `Name` и `Name@0` — один тип события, а `Name` и `Name@1` — разные версии. Некорректные имена, обрабатываемые FILIN302, игнорируются.

### Как исправить

Увеличьте версию одного объявления, чтобы у каждого типа события были уникальные имя и версия. Code fix устанавливает следующую свободную версию для того же базового имени, добавляет отсутствующий аргумент версии и сохраняет стиль аргументов, комментарии и форматирование. Fix All назначает разные версии всем исправляемым дублирующимся объявлениям. Ссылки в запросах может потребоваться обновить на новое каноническое имя.

Неправильно:

```csharp
[EventType("CourseCreated")]
public sealed class FirstCourseCreated;

[EventType("CourseCreated")]
public sealed class SecondCourseCreated;
```

Правильно:

```csharp
[EventType("CourseCreated")]
public sealed class FirstCourseCreated;

[EventType("CourseCreated", 1)]
public sealed class SecondCourseCreated;
```

## FILIN401

**Название:** [QueryTagParameters] не соответствует тегам событий

**Категория:** `Design`

**Уровень:** `Warning`

### Причина

Значение `[QueryTagParameters]` не соответствует ни одному тегу, который может создать тип события, выбранный через `[QueryEventTypes]` с тем же идентификатором запроса. В составных проекторах эти объявления запроса принадлежат каждому проектору стадии; источники тегов цепочки проверяются отдельно правилом `FILIN207`. Параметры тега запроса сравниваются как префиксы тегов: `course` соответствует тегам, начинающимся с `course:`. Фиксированный `[EventTag]` на типе события совпадает, если его значение начинается с этого префикса, а `[EventTag]` на свойстве или параметре записи создаёт теги вида `tag:value`. Свойство `From` задаёт исходный префикс входящего тега и не проверяется по тегам событий. Запросы, у выбранных типов событий которых есть ручная реализация `GetTags()` или неразрешённые имена типов событий, не проверяются. Запросы без соответствующего атрибута `[QueryEventTypes]` или с пустым списком событий в `[QueryEventTypes]`, разрешающим любой тип события, также не проверяются.

### Как исправить

Удалите несоответствующее значение из `[QueryTagParameters]` или добавьте подходящий `[EventTag]` одному из выбранных типов событий. Code fix удаляет только несоответствующее значение и удаляет весь атрибут, если значения не осталось. Fix All поддерживает области документа, проекта и решения.

Неправильно:

```csharp
[EventType("CourseRenamed")]
public sealed class CourseRenamed([EventTag("course")] Guid CourseId);

[QueryEventTypes("CourseRenamed")]
[QueryTagParameters("student")]
public sealed class Projector;
```

Правильно:

```csharp
[EventType("CourseRenamed")]
public sealed class CourseRenamed([EventTag("course")] Guid CourseId);

[QueryEventTypes("CourseRenamed")]
[QueryTagParameters("course")]
public sealed class Projector;
```

## FILIN402

**Название:** [QueryTags] не соответствует тегам событий

**Категория:** `Design`

**Уровень:** `Warning`

### Причина

Значение `[QueryTags]` не может быть создано ни одним типом события, выбранным через `[QueryEventTypes]` с тем же идентификатором запроса. Теги запроса — это полные литералы: фиксированный `[EventTag]` на типе события должен точно совпадать с литералом, а `[EventTag]` на свойстве или параметре записи создаёт теги вида `tag:value`, поэтому совместимым считается любой литерал, начинающийся с `tag:`. Запросы, у выбранных типов событий которых есть ручная реализация `GetTags()` или неразрешённые имена типов событий, не проверяются. Запросы без соответствующего атрибута `[QueryEventTypes]` или с пустым списком событий в `[QueryEventTypes]`, разрешающим любой тип события, также не проверяются.

### Как исправить

Удалите несоответствующий литерал из `[QueryTags]` или добавьте подходящий `[EventTag]` одному из выбранных типов событий. Code fix удаляет только несоответствующее значение и удаляет весь атрибут, если значения не осталось. Fix All поддерживает области документа, проекта и решения.

Неправильно:

```csharp
[EventType("CourseCreated")]
public sealed class CourseCreated([EventTag("course")] Guid CourseId);

[QueryEventTypes("CourseCreated")]
[QueryTags("course")]
public sealed class Projector;
```

Правильно:

```csharp
[EventType("CourseCreated")]
public sealed class CourseCreated([EventTag("course")] Guid CourseId);

[QueryEventTypes("CourseCreated")]
[QueryTags("course:42")]
public sealed class Projector;
```

## FILIN403

**Название:** [QueryEventTypes] не объявлен для идентификатора запроса

**Категория:** `Usage`

**Уровень:** `Warning`

### Причина

Атрибут `[QueryTags]` или `[QueryTagParameters]` использует идентификатор запроса, который не указан ни в одном атрибуте `[QueryEventTypes]` того же типа. В составных проекторах эти объявления запроса принадлежат проекторам стадий; сам дескриптор цепочки разрешает параметры тегов через `[ChainStageTag]`, который проверяется правилом `FILIN207`. Если идентификатор не указан, он считается равным `0`. Пустой список событий в `[QueryEventTypes]` — допустимое объявление, разрешающее любой тип события.

### Как исправить

Добавьте `[QueryEventTypes(queryId)]` с пустым списком событий, чтобы разрешить любой тип события, измените идентификатор запроса на идентификатор из существующего атрибута `[QueryEventTypes]` того же типа или удалите атрибут `[QueryTags]` либо `[QueryTagParameters]`. Code fix предлагает все три варианта, с отдельным действием изменения для каждого существующего идентификатора. Fix All поддерживает области документа, проекта и решения.

Неправильно:

```csharp
[QueryTags(1, "course")]
public sealed class Projector;
```

Правильно:

```csharp
[QueryEventTypes(1)]
[QueryTags(1, "course")]
public sealed class Projector;
```

## FILIN404

**Название:** Проектор требует [QueryEventTypes]

**Категория:** `Usage`

**Уровень:** `Warning`

### Причина

Обычный проектор — класс или структура, реализующие `Filin.IProjector<TState>`, — не имеет ни одного атрибута `[QueryEventTypes]`. У запроса проектора нет объявленного набора типов событий; пустой атрибут `[QueryEventTypes]` разрешает любой тип события. Дескриптор составного проектора, реализующий `Filin.IChainedProjector<TState>`, исключён из этого правила, поскольку выбор типов событий объявляют проекторы его стадий. Типы, которые уже используют `[QueryTags]` или `[QueryTagParameters]` с ненулевым идентификатором запроса, остаются на `FILIN403`, который сообщает об отсутствии объявления запроса на этих атрибутах.

### Как исправить

Добавьте `[QueryEventTypes]` без аргументов, чтобы разрешить любой тип события. Code fix добавляет атрибут, сохраняя существующие атрибуты и документацию. Fix All поддерживает области документа, проекта и решения.

Неправильно:

```csharp
[Projector("CreateCourse")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;
```

Правильно:

```csharp
[Projector("CreateCourse")]
[QueryEventTypes]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;
```

## FILIN501

**Название:** Тег [EventTag] игнорируется проектором

**Категория:** `Design`

**Уровень:** `Warning`

### Причина

Тип, реализующий `ICommand<TState>` или `IQuery<TProjection>`, объявляет `[EventTag]`, который ни один соответствующий `IProjector<T>` не использует через `[QueryTagParameters]`. Тег свойства или параметра первичного конструктора record задаёт динамический префикс `tag:value`; тег на типе задаёт фиксированный тег. Тег считается используемым, если исходный тег проектора (имя параметра или `From`, если он задан) соответствует этому префиксу. Литералы `[QueryTags]` не учитываются, так как они не читают теги из `GetTags()`.

Для дескриптора составного проектора теги команд используются только командными источниками `[ChainStageTag]` его стадий (имя параметра тега или `From`, если он задан). Источники `[ChainStageTag]` с `FromStage` и `FromState` не используют теги команд `[EventTag]`, поэтому команда только с тегом корневой стадии проходит проверку, даже если последующие стадии выводят дополнительные теги, например идентификаторы читателя или книги. Каждый проектор стадии по-прежнему владеет своими объявлениями `[QueryEventTypes]` и `[QueryTagParameters]` и подчиняется обычным правилам проекторов.

Если команда или запрос объявлены в другом проекте, диагностика ставится на исходный проектор в проекте, который ссылается на контракт. Анализатор читает метаданные команды или запроса из ссылки и пропускает типы с написанным вручную `GetTags()`; сгенерированные методы распознаются по атрибуту `[GeneratedCode]`.

### Как исправить

Удалите атрибут `[EventTag]` или для свойства либо параметра первичного конструктора record замените его значение на один из исходных тегов, используемых `[QueryTagParameters]` подходящего проектора. Для фиксированного тега на типе предлагается только удаление, поскольку одно имя параметра не создаст нужную форму `tag:value`. Для межпроектной диагностики fixer находит документ контракта в решении и изменяет его. Если контракт пришёл из пакета без исходников в решении, у диагностики нет code fix. Fixer сохраняет остальные атрибуты и документацию, а Fix All поддерживает удаление неиспользуемых тегов в документе, проекте или решении.

Неправильно:

```csharp
public sealed partial record CreateCourse(
    [EventTag("course")] Guid CourseId,
    [EventTag("name")] string Name) : ICommand<CreateCourseState>;

[QueryTagParameters("course")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;
```

Правильно:

```csharp
public sealed partial record CreateCourse(
    [EventTag("course")] Guid CourseId,
    [EventTag("course")] string Name) : ICommand<CreateCourseState>;

[QueryTagParameters("course")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;
```

## FILIN502

**Название:** Некорректное имя тега

**Категория:** `Naming`

**Уровень:** `Warning`

### Причина

Значение тега в `[EventTag]`, `[QueryTags]`, `[QueryTagParameters]` или свойстве `From` атрибута `[QueryTagParameters]` равно `null`, пустое или состоит только из пробелов; начинается или заканчивается пробельным символом; содержит управляющий символ (`\t`, `\r`, `\n` и подобные); содержит невидимый форматирующий символ Unicode, например нулевой пробел; или содержит разделитель строк или абзацев (`U+2028`, `U+2029`). Видимые пробельные символы Unicode категории `Zs` (обычный пробел, NBSP и подобные) допустимы только внутри тега, между непробельными символами. Тег не должен заканчиваться на `:`: Filin сам добавляет `:` как разделитель между префиксом тега и его значением, поэтому завершающее `:` создаёт пустой суффикс или двойной разделитель.

### Как исправить

Удалите запрещённые символы и завершающее `:`, а также обрежьте пробелы в начале и конце. Code fix может заменить некорректное значение очищенным тегом или удалить его. При удалении единственного значения `[QueryTags]` или `[QueryTagParameters]` удаляется весь атрибут; удаление некорректного `[EventTag]` удаляет атрибут, а удаление некорректного `From` удаляет только именованный аргумент `From`. Fix All поддерживает области документа, проекта и решения.

Неправильно:

```csharp
[EventTag(" course: ")]
public sealed class CourseCreated;

[QueryTagParameters("course:")]
public sealed partial class CourseProjector : IProjector<CourseState>;

[QueryTagParameters("student", From = "new-student:")]
public sealed partial class StudentProjector : IProjector<StudentState>;
```

Правильно:

```csharp
[EventTag("course")]
public sealed class CourseCreated;

[QueryTagParameters("course")]
public sealed partial class CourseProjector : IProjector<CourseState>;

[QueryTagParameters("student", From = "new-student")]
public sealed partial class StudentProjector : IProjector<StudentState>;
```
