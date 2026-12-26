# Уникальное имя пользователя — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/UniqueUsername.md) | [Русский](UniqueUsername.md)

Реализация примера **Unique Username** по спецификации [dcb.events/examples/unique-username/](https://dcb.events/examples/unique-username/) на **Filin** и **DCB**. Исходный код — в `playground/UniqueUsername`.

---

## 🎯 Задача

Глобальная уникальность значений (никнеймы, email, серийные номера) в event-sourced системе — классическая сложность, поскольку read- и write-модели разделены.

Требования:

1. **Глобально уникальный username**: каждый активный аккаунт имеет уникальный никнейм.
2. **Жизненный цикл аккаунта**: регистрация, смена ника, закрытие аккаунта.
3. **Освобождение ника**: при смене или закрытии старый ник освобождается.
4. **Период удержания**: освобождённый ник остаётся заблокированным на **3 дня**, чтобы предотвратить мгновенный перехват.

### Основная проблема:

Как обеспечить глобальную уникальность и временное удержание для независимых сущностей (`Account`, `Username`), не создавая единый aggregate-индекс, не допуская гонок и не используя внешние блокировки или dual-write в SQL?

---

## 🏛 Традиционные подходы

### 1. Eventual consistency и пост-коррекция

Проверка идёт по асинхронной read model; при коллизии аккаунт отзывается позже. Плохой UX и риски безопасности.

### 2. Внешнее хранилище уникальности

Отдельная SQL-таблица или Redis создают проблему dual-write: при сбое одной из записей остаются осиротевшие блокировки; для атомарности нужны распределённые транзакции.

### 3. Паттерн резервирования и саги

Двухфазная сага (`UsernameReserved` → `UsernameConfirmed`) усложняет архитектуру и добавляет задержки.

---

## ⚡ Подход Filin

### 1. Динамические границы по тегам

Аккаунт идентифицируется нормализованным `Username`; отдельного ID нет:

```csharp
public sealed partial record RegisterAccount(
    [EventTag("username")] Username Username,
    DateTimeOffset Now) : ICommand<UsernameState>;

public sealed partial record ChangeUsername(
    [EventTag("username")] Username CurrentUsername,
    [EventTag("new-username")] Username NewUsername,
    DateTimeOffset Now) : ICommand<UsernameChangeState>;

public sealed partial record CloseAccount(
    [EventTag("username")] Username Username) : ICommand<AccountState>;
```

`RegisterAccount` и `CloseAccount` работают с потоком `username:{username}`. В `ChangeUsername` входной тег `new-username:{newUsername}` отображается на `username:{newUsername}` через `[QueryTagParameters(2, "username", From = "new-username")]`, поэтому состояние включает историю текущего и нового ника. Разные ники обрабатываются параллельно.

### 2. Состояния решения и deciders

- **`RegisterAccountDecider`** проверяет, занят ли ник и не действует ли период удержания:

```csharp
[Decider]
sealed class RegisterAccountDecider : IDecider<RegisterAccount, UsernameState>
{
    public static DecideResult Decide(RegisterAccount command) =>
        new V1.AccountRegistered(command.Username).ToDcbEvent(command);

    public static DecideResult Decide(RegisterAccount command, UsernameState state)
    {
        if (state.IsTaken)
        {
            return DomainErrors.Username.AlreadyTaken(command.Username);
        }

        if (state.ReleasedAt is { } releasedAt)
        {
            var until = releasedAt.Add(Constants.RetentionDuration);

            if (until >= command.Now)
            {
                return DomainErrors.Username.AlreadyTakenWithRetention(command.Username, until);
            }
        }

        return new V1.AccountRegistered(command.Username).ToDcbEvent(command);
    }
}
```

- **`ChangeUsernameDecider`** проверяет текущий ник и доступность нового с учётом удержания.
- **`UsernameChangeStateProjector`** объединяет события текущего и нового ника:

```csharp
[Projector("UsernameChangeStateProjector")]
[QueryEventTypes(1, "AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters(1, "username")]
[QueryEventTypes(2, "AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters(2, "username", From = "new-username")]
sealed partial class UsernameChangeStateProjector : IProjector<UsernameChangeState>
```

- **`CloseAccountDecider`** создаёт одно событие `AccountClosed`.

### 3. Детерминированное удержание

`TimeSpan.FromDays(3)` — период удержания освобождённых ников. Решение сравнивает `command.Now` с `ReleasedAt` из `UsernameState` детерминированно. События `AccountClosed` и `UsernameReleased` помечают ник освобождённым и сохраняют время.

### 4. Атомарная запись нескольких событий

При смене ника `ChangeUsernameDecider` атомарно создаёт два события с `.ToDcbEvent([])`, чтобы входные теги команды не загрязняли теги событий:

```csharp
return (
    new V1.UsernameReleased(command.CurrentUsername).ToDcbEvent([]),
    new V1.UsernameClaimed(command.NewUsername).ToDcbEvent([])
);

// CloseAccountDecider создаёт одно событие:
return new V1.AccountClosed(command.Username).ToDcbEvent(command);
```

### 5. FailFast-проекторы

```csharp
var evt => throw UnexpectedEventTypeException(evt)
```

### 6. Фабрика DomainErrors

Ошибки бизнес-правил возвращают `DecideResult` и отображаются в HTTP `422` Problem Details (`USERNAME_TAKEN`, `ACCOUNT_NOT_FOUND`, `ACCOUNT_CLOSED`).

### 7. In-memory проекторы

`AccountStateProjector`, `AccountViewProjector`, `UsernameChangeStateProjector` и `UsernameStateProjector` помечены `InMemoryOnly = true`: на username приходится лишь несколько небольших событий регистрации/захвата/закрытия/освобождения, поэтому replay дешевле load/save projection store. Агрегированный список аккаунтов остаётся персистентным, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API

- `GET /unique-username/accounts` — список аккаунтов (`200 OK`)
- `POST /unique-username/accounts` — зарегистрировать аккаунт (`201 Created` с `Location`)
- `GET /unique-username/accounts/{username}` — данные аккаунта (`200 OK`)
- `PATCH /unique-username/accounts/{username}` — сменить ник (`204 No Content`)
- `DELETE /unique-username/accounts/{username}` — закрыть аккаунт (`204 No Content`)

---

## 💡 Вывод

1. **Точечные границы**: граница ограничена `username:{username}`; регистрация разных ников идёт параллельно.
2. **Строгая уникальность**: uniqueness и удержание проверяются синхронно, без гонок eventual consistency.
3. **Чистая доменная логика**: deciders и projectors детерминированно тестируются.
4. **Без внешних зависимостей**: не нужны Redis-блокировки, SQL unique-ограничения и саги.
