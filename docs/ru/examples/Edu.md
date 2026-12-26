# Подписки на курсы — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/Edu.md) | [Русский](Edu.md)

Здесь приведена полная реализация примера **Course Subscriptions** по спецификации [dcb.events/examples/course-subscriptions/](https://dcb.events/examples/course-subscriptions/) (вдохновлено статьёй Сары Пелегрини «Killing the Aggregate»), построенная на библиотеке **Filin** и **Dynamic Consistency Boundaries (DCB)**. Исходный код находится в `playground/Education`.

---

## 🎯 Задача

В системе записи на курсы бизнес-правила одновременно затрагивают несколько сущностей:

1. **Создание курса и вместимость**: у курса есть максимальная вместимость ($N$); число записанных студентов не может её превышать (`CourseSubscriptionCount < CourseCapacity`).
2. **Изменение вместимости**: вместимость можно изменить в любой момент на положительное число или вернуть значение по умолчанию (например, 25).
3. **Лимит подписок студента**: студент может быть записан не более чем на определённое число активных курсов (например, **10**).
4. **Запрет повторной подписки**: нельзя записаться на один и тот же курс дважды.
5. **Глобальная уникальность названий**: названия активных курсов не должны повторяться.

### Основная проблема в Event Sourcing и DDD:

Как обеспечить строгую согласованность между несколькими сущностями (вместимость `Course` и число активных курсов `Student` при `SubscribeStudentToCourse`), не:
- создавая один огромный aggregate root с высокой конкуренцией блокировок;
- допуская гонки, когда студент превышает лимит или курс переполняется;
- полагаясь на eventual consistency и сложные компенсации для критичных инвариантов?

---

## 🏛 Традиционные подходы

### 1. Монолитный aggregate root (`UniversityAggregate`)

Все курсы и подписки студентов помещаются в один aggregate root. Каждая команда (`CreateCourse`, `SubscribeStudentToCourse`, `ChangeCourseCapacity`) блокирует всю систему регистрации; при параллельных запросах резко растёт число конфликтов оптимистической блокировки.

### 2. Саги и process managers с eventual consistency

Команды выполняются независимо над `Course` и `Student`, а нарушение инварианта обнаруживается позже по read model и компенсируется (например, асинхронной отменой записи). Это высокая операционная сложность и плохой пользовательский опыт.

### 3. Блокировки на уровне БД и внешние запросы

Пессимистические блокировки (`SELECT FOR UPDATE`) перед записью событий нарушают принципы Event Sourcing и привязывают доменную логику к хранилищу.

---

## ⚡ Подход Filin (Dynamic Consistency Boundaries)

**Filin** решает задачу через **DCB**: граница согласованности строится динамически по тегам, объявленным на командах и событиях.

### Ключевые концепции Filin:

#### 1. Динамические границы по тегам

Команды объявляют затрагиваемые теги через атрибуты:

```csharp
public sealed partial record SubscribeStudentToCourse(
    [EventTag("course")] CourseId CourseId,
    [EventTag("student")] StudentId StudentId) : ICommand<StudentCourseSubscriptionState>;
```

При выполнении `SubscribeStudentToCourse` Filin строит границу из событий с тегами `course:{courseId}` **и** `student:{studentId}`. Несвязанные курсы и студенты не блокируются.

#### 2. Специализированные состояния и deciders

`SubscribeStudentToCourseProjector` проецирует только релевантные события в лёгкое состояние `StudentCourseSubscriptionState`:

```csharp
public sealed record StudentCourseSubscriptionState
{
    public StudentId StudentId { get; init; }
    public CourseId CourseId { get; init; }
    public ImmutableHashSet<CourseId> SubscribedCourseIds { get; init; } = [];
    public uint CourseCapacity { get; init; }
    public uint CourseSubscriptionCount { get; init; }
}
```

Decider детерминированно проверяет инварианты:

```csharp
public static DecideResult Decide(SubscribeStudentToCourse command, StudentCourseSubscriptionState state)
{
    if (!state.StudentExists)
        return DomainErrors.Student.NotFound(command.StudentId);

    if (!state.CourseExists)
        return DomainErrors.Course.NotFound(command.CourseId);

    if (state.SubscribedCourseIds.Count >= MaxStudentSubscriptions)
        return DomainErrors.Student.SubscriptionLimitReached(command.StudentId, MaxStudentSubscriptions);

    if (state.IsCourseFull)
        return DomainErrors.Course.SubscriptionLimitReached(command.CourseId, state.CourseCapacity);

    if (state.IsAlreadySubscribed)
        return DomainErrors.Student.AlreadySubscribed(command.StudentId, command.CourseId);

    return new V1.StudentSubscribed(CourseId: command.CourseId, StudentId: command.StudentId)
                    .ToDcbEvent(command.GetTags());
}
```

#### 3. Граница уникальности названия курса (`CreateCourse` и `RenameCourse`)

Для уникальности названий используется тег `course_name`:

```csharp
public sealed partial record CreateCourse(
    [EventTag("course")] CourseId CourseId,
    [EventTag("course_name")] string Name) : ICommand<CreateCourseState>;
```

`CreateCourseStateProjector` запрашивает события по тегу `course_name:{name}`, а `CreateCourseDecider` отклоняет дубликаты.

#### 4. FailFast-проекторы

Все проекторы придерживаются принципа **FailFast** и выбрасывают `UnexpectedEventTypeException` при неожиданном типе события:

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. Фабрика DomainErrors

Нарушения бизнес-правил возвращают `DecideResult` через `DomainErrors` и отображаются в HTTP `422 Unprocessable Entity` (RFC 7807 `ProblemDetails`).

#### 6. In-memory проекторы

`CreateCourseStateProjector` (несколько событий `CourseCreated`/`CourseRenamed` на название курса) и `RegisterStudentProjector` (одно событие `StudentRegistered`) помечены `InMemoryOnly = true`. Переиграть эти небольшие наборы событий дешевле, чем загружать и сохранять их проекции в `IProjectionStore`; более крупные проекции остаются персистентными, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API

- `GET /edu/courses` — все активные курсы (`200 OK`)
- `POST /edu/courses` — создать курс (`201 Created`)
- `GET /edu/courses/{courseId}/students` — активные подписки курса (`200 OK`)
- `POST /edu/courses/{courseId}/students` — записать студента (`200 OK`)
- `GET /edu/students` — все активные студенты (`200 OK`)
- `POST /edu/students` — зарегистрировать студента (`201 Created`)
- `GET /edu/students/{studentId}` — данные студента (`200 OK`)

---

## 💡 Вывод

DCB решает классический компромисс между согласованностью и параллелизмом:

1. **Высокий параллелизм**: независимые курсы и студенты обрабатываются параллельно.
2. **Строгие инварианты**: лимиты студента, вместимость курса и запрет дублей согласованы в динамической границе.
3. **Чистая доменная логика**: deciders и projectors — чистые тестируемые функции.
4. **Декларативные границы**: теги и `[QueryTagParameters]` заменяют шаблонный код блокировок.
