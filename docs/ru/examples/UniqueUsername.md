# Unique Username

[English](../../en/examples/UniqueUsername.md) | [Русский](UniqueUsername.md)

По мотивам [dcb.events/examples/unique-username](https://dcb.events/examples/unique-username/). Пример: [`samples/UniqueUsername`](../../../samples/UniqueUsername/README.md).

## Задача

- Username уникален глобально.
- Закрытие аккаунта освобождает username.
- Пользователь может сменить username.
- Освобождённые username остаются зарезервированными на три дня.
- Решение зависит от текущего времени, которое передаётся в команду.

Основная проблема — обеспечивать глобальную уникальность, смену имени и период удержания при конкурентных запросах без устаревших уникальных индексов и потери занятых имён при сбое.

## Традиционные подходы

- **Eventual consistency:** проверять username по асинхронно обновляемому индексу и отзывать один аккаунт при столкновении двух одновременных заявок; пользователь может получить подтверждение регистрации, которое позже отменят, что вызывает путаницу с идентичностью.
- **Выделенное хранилище:** хранить занятые имена в реляционной таблице с уникальным индексом или key-value кэше и проверять/вставлять их до добавления события; это создаёт проблему двойной записи и осиротевшие резервы при сбое одной из сторон.
- **Паттерн резервирования:** зарезервировать username, асинхронно проверить уникальность и затем подтвердить или отклонить; это добавляет несколько переходов состояния, задержку и очистку истёкших или брошенных резервов.

## Модель DCB

События: `AccountRegistered(username)`, `AccountClosed(username, closedAt)`, `UsernameChanged(oldUsername, newUsername, changedAt)`.

Команды: `RegisterAccount(username, now)`, `CloseAccount(username, now)`, `ChangeUsername(username, newUsername, now)`.

Проекции: `UsernameTaken`, `UsernameReleasedAt` и производная `UsernameRetainedUntil = releasedAt + 3 days`.

`UsernameChanged` затрагивает оба username. Проекция `UsernameTaken` помечает новый username занятым, а старый освобождённым; `ChangeUsername` читает оба username в одной границе.

## Реализация на Filin

`UsernameChanged` объявляет `[EventTag("username")]` на обоих параметрах username. `ChangeUsername` использует `[EventTag("username")]` и `[EventTag("new-username")]`; его проектор сопоставляет тег команды `new-username` с тегом события `username` через `From = "new-username"`. Состояние хранит словари занятости и времени освобождения, а decider сравнивает `retainedUntil > now`.

## Сценарии

Тесты покрывают регистрацию, закрытие аккаунта, смену username, занятые username, смену на занятый username и границу периода удержания для закрытых и изменённых имён.

Запуск:

```bash
dotnet test samples/UniqueUsername/UniqueUsername.slnx -c Release
```
