# Начало работы

[English](../en/getting-started.md) | [Русский](getting-started.md)

Это руководство описывает минимальное рабочее приложение на Filin. Полный исходный код доступен в [`samples/QuickStart`](../../samples/QuickStart).

## Требования

- .NET 11 SDK (NuGet-пакеты поддерживают `net10.0` и `net11.0`; пример приложения нацелен на `net11.0`).
- PostgreSQL с расширением `pg_cron`. Расширение должно быть предварительно загружено (`shared_preload_libraries = 'pg_cron'` в `postgresql.conf` и перезапуск PostgreSQL). Скрипт схемы event store также создаёт задачу обслуживания партиций.
- Права на выполнение SQL-скриптов (скрипт event store создаёт расширение `pg_cron` и cron-задачу; в production запускайте его от владельца базы).

## 1. Установка пакетов

```bash
dotnet add package Filin
dotnet add package Filin.EventStore.Postgres
dotnet add package Filin.ProjectionStore.AdoNet
```

`Filin` подключает `Filin.Abstractions` (включая source generator), а `Filin.EventStore.Postgres` уже ссылается на `Npgsql`, поэтому явно добавлять `Npgsql` не нужно, если только ваш код не использует его типы напрямую.

## 2. Применение SQL-скриптов

Выполните скрипты из пакетов для целевой базы:

```bash
psql -d filin -f src/Filin.EventStore.Postgres/src/Scripts/PostgreSQL-EventStore.sql
psql -d filin -f src/Filin.ProjectionStore.AdoNet/src/Scripts/PostgreSQL-ProjectionStore.sql
```

Оба скрипта также упакованы в NuGet-пакеты в каталог `/scripts/` (`PostgreSQL-EventStore.sql`, `PostgreSQL-ProjectionStore.sql`).

Скрипты создают объекты без схемы в текущем `search_path` (обычно `public`). Если вы используете отдельные схемы и роли, настройте `search_path` в строке подключения или для роли.

## 3. Настройка Filin

Зарегистрируйте Filin и оба хранилища PostgreSQL в `Program.cs`:

```csharp
using Filin.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddFilin()
    .AddEventStorePostgres()
    .AddProjectionStoreAdoNet()
    // Регистрируйте каждую сборку с сгенерированными провайдерами.
    .AddTypeManifestAssembly(typeof(DomainEvents.V1.CourseCreated).Assembly);

var app = builder.Build();
```

Настройте имена строк подключения в `appsettings.json` (или используйте переменные окружения/user secrets для учётных данных):

```json
{
  "ConnectionStrings": {
    "QuickStart": "Host=localhost;Port=5432;Database=filin;Username=postgres;Password=postgres"
  },
  "Filin": {
    "EventStore": {
      "ConnectionName": "QuickStart"
    },
    "ProjectionStore": {
      "ConnectionName": "QuickStart",
      "Invariant": "Npgsql"
    }
  }
}
```

`Invariant` по умолчанию равен `Npgsql`, его можно не указывать. Вместо `ConnectionName` каждое хранилище также принимает `ConnectionString` напрямую. Не коммитьте реальные пароли — используйте `dotnet user-secrets` или переменные окружения, например `ConnectionStrings__QuickStart`.

## 4. События, команды, состояния, проекторы и deciders

События и команды используют атрибуты и должны быть `partial`, чтобы source generator сгенерировал `GetTags()` и `ToDcbEvent()`:

<!-- snippet:events -->
```csharp
using Filin;

namespace QuickStart;

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("CourseCreated")]
        public sealed record CourseCreated(
            [EventTag("course")] Guid CourseId,
            [EventTag("course_name")] string Name);

        [EventType("StudentRegistered")]
        public sealed record StudentRegistered(
            [EventTag("student")] Guid StudentId,
            string Name);

        [EventType("StudentSubscribed")]
        public sealed record StudentSubscribed(
            [EventTag("course")] Guid CourseId,
            [EventTag("student")] Guid StudentId);
    }
}
```
<!-- endsnippet -->

<!-- snippet:subscribe-command -->
```csharp
public sealed partial record SubscribeStudentToCourse(
    [EventTag("course")] Guid CourseId,
    [EventTag("student")] Guid StudentId) : ICommand<StudentCourseSubscriptionState>;
```
<!-- endsnippet -->

<!-- snippet:subscription-state -->
```csharp
public sealed record StudentCourseSubscriptionState
{
    [JsonPropertyName("student_id")]
    public Guid StudentId { get; init; }

    [JsonPropertyName("course_id")]
    public Guid CourseId { get; init; }

    [JsonPropertyName("subscribed_course_ids")]
    public ImmutableHashSet<Guid> SubscribedCourseIds { get; init; } = [];
}
```
<!-- endsnippet -->

Проектор объявляет типы событий и параметры тегов для каждой части запроса. Его перегрузки `Project` принимают сначала событие:

<!-- snippet:subscribe-projector -->
```csharp
[Projector("SubscribeStudentToCourseProjector")]
[QueryEventTypes(1, "CourseCreated", "StudentSubscribed")]
[QueryEventTypes(2, "StudentRegistered", "StudentSubscribed")]
[QueryTagParameters(1, "course")]
[QueryTagParameters(2, "student")]
sealed partial class SubscribeStudentToCourseProjector : IProjector<StudentCourseSubscriptionState>
{
    public static StudentCourseSubscriptionState Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => Create(evt),
            V1.StudentRegistered evt => Create(evt),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static StudentCourseSubscriptionState Project(
        DcbEventSequenced domainEvent,
        StudentCourseSubscriptionState state) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => state with { CourseId = evt.CourseId },
            V1.StudentRegistered evt => state with { StudentId = evt.StudentId },
            V1.StudentSubscribed evt => Update(state, evt),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static StudentCourseSubscriptionState Create(V1.CourseCreated evt) => new()
    {
        StudentId = default,
        CourseId = evt.CourseId
    };

    static StudentCourseSubscriptionState Create(V1.StudentRegistered evt) => new()
    {
        StudentId = evt.StudentId,
        CourseId = default
    };

    static StudentCourseSubscriptionState Update(
        StudentCourseSubscriptionState state,
        V1.StudentSubscribed evt) => state with
        {
            SubscribedCourseIds = state.SubscribedCourseIds.Add(evt.CourseId)
        };
}
```
<!-- endsnippet -->

`UnexpectedEventTypeException` не входит в пакеты Filin; определите своё исключение-наследник `ProjectorException` (как в sample) или используйте собственный производный тип.

Укажите `InMemoryOnly = true` в `[Projector]`, чтобы проекция не сохранялась в `IProjectionStore`: медиатор не загружает и не сохраняет её в projection store, пересобирает состояние из событий при промахе кэша и по-прежнему кэширует его в памяти. Существующие строки в БД игнорируются; если все проекторы in-memory или являются дескрипторами цепочек (состояние цепочки никогда не сохраняется), `AddProjectionStoreAdoNet()` можно не подключать. В QuickStart проекторы `CreateCourseProjector` и `RegisterStudentProjector` помечены как in-memory, потому что в них попадает лишь несколько небольших событий; более крупные проекции сохраняют поведение по умолчанию. О цепочках чтений с выводимыми тегами стадий см. [Цепочки чтений](chained-reads.md).

<!-- snippet:decider -->
```csharp
[Decider]
sealed class SubscribeStudentToCourseDecider : IDecider<SubscribeStudentToCourse, StudentCourseSubscriptionState>
{
    public static DecideResult Decide(SubscribeStudentToCourse command) =>
        DomainErrors.Course.NotFound(command.CourseId);

    public static DecideResult Decide(
        SubscribeStudentToCourse command,
        StudentCourseSubscriptionState state)
    {
        if (state.StudentId == default)
        {
            return DomainErrors.Student.NotFound(command.StudentId);
        }

        if (state.CourseId == default)
        {
            return DomainErrors.Course.NotFound(command.CourseId);
        }

        if (state.SubscribedCourseIds.Contains(command.CourseId))
        {
            return DomainErrors.Student.AlreadySubscribed(command.StudentId, command.CourseId);
        }

        return new V1.StudentSubscribed(
                CourseId: command.CourseId,
                StudentId: command.StudentId)
            .ToDcbEvent(command.GetTags());
    }
}
```
<!-- endsnippet -->

<!-- snippet:domain-errors -->
```csharp
static class DomainErrors
{
    internal static class Student
    {
        internal static DecideResult NotFound(Guid studentId) =>
            ("STUDENT_NOT_FOUND", $"Student with ID '{studentId}' was not found.");

        internal static DecideResult AlreadyRegistered(Guid studentId) =>
            ("STUDENT_ALREADY_REGISTERED", $"Student with ID '{studentId}' is already registered.");

        internal static DecideResult AlreadySubscribed(Guid studentId, Guid courseId) =>
            ("STUDENT_ALREADY_SUBSCRIBED", $"Student with ID '{studentId}' is already subscribed to course with ID '{courseId}'.");
    }

    internal static class Course
    {
        internal static DecideResult NotFound(Guid courseId) =>
            ("COURSE_NOT_FOUND", $"Course with ID '{courseId}' was not found.");

        internal static DecideResult AlreadyExists(Guid courseId) =>
            ("COURSE_ALREADY_EXISTS", $"Course with ID '{courseId}' already exists.");

        internal static DecideResult DuplicateName(string name) =>
            ("COURSE_DUPLICATE_NAME", $"Course with name '{name}' already exists.");
    }
}
```
<!-- endsnippet -->

## 5. Выполнение команд и запросов

Нарушения доменных инвариантов возвращаются как неуспешный `ExecuteResult` (`IsSuccess == false`), а не как исключения. Отобразите их в HTTP 422 с RFC 7807 Problem Details:

<!-- snippet:subscribe-endpoint -->
```csharp
app.MapPost("/api/courses/{courseId:guid}/subscriptions", async (
    Guid courseId,
    SubscribeRequest request,
    IMediator mediator,
    CancellationToken cancellationToken) =>
{
    var command = new SubscribeStudentToCourse(courseId, request.StudentId);

    var result = await mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(
        command,
        cancellationToken);

    if (result.IsSuccess)
    {
        return Results.Ok(result.State);
    }

    return Results.Problem(
        detail: result.Error.Message,
        statusCode: StatusCodes.Status422UnprocessableEntity,
        title: "Business Rule Violation",
        extensions: new Dictionary<string, object?>
        {
            ["code"] = result.Error.Code
        });
});
```
<!-- endsnippet -->

Запросы используют тот же конвейер через `IMediator.QueryAsync<TQuery, TProjection>`:

<!-- snippet:query -->
```csharp
public sealed partial record GetActiveCourses : IQuery<ActiveCourses>;
```
<!-- endsnippet -->

<!-- snippet:active-courses-projector -->
```csharp
[Projector("ActiveCoursesProjector")]
[QueryEventTypes("CourseCreated")]
sealed partial class ActiveCoursesProjector : IProjector<ActiveCourses>
{
    public static ActiveCourses Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => Add(evt.CourseId, evt.Name),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static ActiveCourses Project(DcbEventSequenced domainEvent, ActiveCourses state) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => Upsert(state, evt.CourseId, evt.Name),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ActiveCourses Add(Guid courseId, string name) => new()
    {
        Courses = System.Collections.Immutable.ImmutableDictionary<Guid, string>.Empty.Add(courseId, name)
    };

    static ActiveCourses Upsert(ActiveCourses state, Guid courseId, string courseName) =>
        state with { Courses = state.Courses.SetItem(courseId, courseName) };
}
```
<!-- endsnippet -->

## Запуск sample локально

Из корня репозитория запустите базу из Compose-файла в `eng/docker` и sample:

```bash
cp .env.example .env
docker compose --env-file .env -f eng/docker/docker-compose.yml -p filin-quickstart up -d --build db
dotnet run --project samples/QuickStart/src/QuickStart.Web
```

`appsettings.json` sample по умолчанию использует роли и базу `filin` из Compose. Если вы используете отдельный PostgreSQL с ручным применением скриптов из шага 2, переопределите обе строки подключения:

```bash
export ConnectionStrings__EventStore="Host=localhost;Port=5432;Database=filin;Username=postgres;Password=postgres"
export ConnectionStrings__ProjectionStore="$ConnectionStrings__EventStore"
dotnet run --project samples/QuickStart/src/QuickStart.Web
```

Создайте курс, зарегистрируйте студента, оформите подписку и запросите активные курсы:

```bash
curl -X POST http://localhost:5000/api/courses -H "Content-Type: application/json" -d '{"courseId":"11111111-1111-1111-1111-111111111111","name":"C#"}'
curl -X POST http://localhost:5000/api/students -H "Content-Type: application/json" -d '{"studentId":"22222222-2222-2222-2222-222222222222","name":"Alice"}'
curl -X POST http://localhost:5000/api/courses/11111111-1111-1111-1111-111111111111/subscriptions -H "Content-Type: application/json" -d '{"studentId":"22222222-2222-2222-2222-222222222222"}'
curl http://localhost:5000/api/courses
```

Далее: [Архитектура](architecture.md) · [Примеры](examples/README.md) · [Бенчмарки](benchmarks.md)
