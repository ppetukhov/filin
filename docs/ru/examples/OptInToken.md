# Opt-In токен — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/OptInToken.md) | [Русский](OptInToken.md)

Реализация примера **Opt-In Token** по спецификации [dcb.events/examples/opt-in-token/](https://dcb.events/examples/opt-in-token/) на **Filin** и **DCB**. Исходный код — в `playground/OptInToken`.

---

## 🎯 Задача

Двойное подтверждение регистрации и passwordless-аутентификация используют одноразовые коды (OTP):

1. **Проверка кода**: полученный код должен совпадать с ожидающим запросом регистрации.
2. **Срок действия**: код действует ограниченное время (например, 60 минут); просроченный код отклоняется.
3. **Одноразовость**: код можно подтвердить ровно один раз; повторная попытка возвращает бизнес-ошибку.
4. **Защита от дублей**: повторная инициализация регистрации с активным кодом должна предотвращать дубликаты.

### Основная проблема:

Как проверять короткоживущие коды и обеспечивать одноразовость и срок действия, не раздувая монолитный `User` aggregate, не создавая внешние таблицы токенов с фоновой очисткой и не используя JWT, которые нельзя отозвать?

---

## 🏛 Традиционные подходы

### 1. Stateless JWT / подписанные ссылки

Токены получаются длинными и неудобными для ручного ввода; их нельзя отозвать после использования без серверного blacklist.

### 2. Таблицы токенов / Redis с TTL

Состояние хранится вне Event Sourcing, нужны фоновые задачи очистки и возникают гонки при одновременном подтверждении.

### 3. Монолитный `UserAggregate`

Все попытки регистрации и коды попадают в один поток пользователя, создавая конкуренцию и засоряя историю.

---

## ⚡ Подход Filin

### 1. Динамические границы по тегам

```csharp
public sealed partial record InitiateSignUp(
    [EventTag("emailAddress")] EmailAddress EmailAddress,
    [EventTag("otp")] Otp Otp,
    string Name,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset InitiatedAt) : ICommand<OptInState>;
```

При `InitiateSignUp` или `ConfirmSignUp` граница включает события `emailAddress:{email}` **и** `otp:{otp}`. Каждый код изолирован в собственном узком потоке.

### 2. Состояние решения и decider

```csharp
public sealed record OptInState
{
    public bool IsPending { get; init; }
    public bool IsUsed { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTimeOffset? ExpiresAt { get; init; }
}
```

```csharp
public static DecideResult Decide(ConfirmSignUp command, OptInState state)
{
    if (!state.IsPending)
        return DomainErrors.OptIn.NotFound(command.EmailAddress, command.Otp);

    if (state.IsUsed)
        return DomainErrors.OptIn.AlreadyUsed(command.EmailAddress, command.Otp);

    if (state.ExpiresAt.HasValue && state.ExpiresAt.Value <= command.ConfirmedAt)
        return DomainErrors.OptIn.Expired(command.EmailAddress, command.Otp);

    return new V1.SignUpConfirmed(command.EmailAddress, command.Otp, state.Name, command.ConfirmedAt).ToDcbEvent(command);
}
```

### 3. Одноразовость и срок действия

После события `SignUpConfirmed` состояние `IsUsed` становится `true`; повторный `ConfirmSignUp` в той же границе сразу возвращает `AlreadyUsed`.

### 4. FailFast-проекторы

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

### 5. Фабрика DomainErrors

Ошибки возвращаются через `DecideResult`/`DomainErrors` и отображаются в HTTP `422` Problem Details.

### 6. In-memory проекторы

`OptInStateProjector` и `OptInViewProjector` помечены `InMemoryOnly = true`: состояние OTP эфемерно и состоит из одного-двух небольших событий `SignUpInitiated`/`SignUpConfirmed`, поэтому переиграть его дешевле, чем сохранять. Агрегированный список opt-in остаётся персистентным, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API

- `GET /opt-in-token/sign-ups` — все регистрации (`200 OK`)
- `POST /opt-in-token/sign-ups` — начать двойное подтверждение (`201 CreatedAtRoute`)
- `POST /opt-in-token/sign-ups/confirm` — подтвердить регистрацию кодом (`200 OK`)
- `GET /opt-in-token/sign-ups/{emailAddress}/{otp}` — статус по email и коду (`200 OK` или `404 Not Found`)

---

## 💡 Вывод

1. **Без внешнего хранилища**: не нужны таблицы токенов, Redis и фоновые TTL-задачи.
2. **Строгая одноразовость**: гонки двойного подтверждения исключены согласованностью границы `emailAddress` + `otp`.
3. **Чистая логика**: deciders и projectors — чистые функции.
4. **Декларативные границы**: `[EventTag]` изолирует каждую попытку параллельно.
