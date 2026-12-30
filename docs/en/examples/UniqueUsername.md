# Unique Username

[English](UniqueUsername.md) | [Русский](../../ru/examples/UniqueUsername.md)

Based on [dcb.events/examples/unique-username](https://dcb.events/examples/unique-username/). Sample: [`samples/UniqueUsername`](../../../samples/UniqueUsername/README.md).

## Challenge

- Usernames are globally unique.
- A closed account releases its username.
- A user can change their username.
- Released usernames stay reserved for a three-day retention period.
- Decisions depend on the current time, which is passed into commands.

The core problem is enforcing global uniqueness, renames, and retention under concurrency without stale unique indexes or losing claims on failure.

## Traditional approaches

- **Eventual consistency:** check usernames against an asynchronously updated index and revoke one account if two concurrent claims collide; users may see a registration confirmed and later revoked, causing identity confusion.
- **Dedicated storage:** keep claimed names in a relational unique table or key-value cache and check-and-insert before appending; this creates a dual-write problem with orphaned reservations when one side fails.
- **Reservation pattern:** reserve a username, verify uniqueness asynchronously, then confirm or fail; this adds multiple state transitions, latency, and cleanup for expired or abandoned reservations.

## DCB model

Events: `AccountRegistered(username)`, `AccountClosed(username, closedAt)`, `UsernameChanged(oldUsername, newUsername, changedAt)`.

Commands: `RegisterAccount(username, now)`, `CloseAccount(username, now)`, `ChangeUsername(username, newUsername, now)`.

Projections: `UsernameTaken`, `UsernameReleasedAt`, and derived `UsernameRetainedUntil = releasedAt + 3 days`.

`UsernameChanged` affects both usernames. The `UsernameTaken` projection sets the new username to taken and the old username to released; `ChangeUsername` reads both usernames in one boundary.

## Filin implementation

`UsernameChanged` declares `[EventTag("username")]` on both username parameters. `ChangeUsername` uses `[EventTag("username")]` and `[EventTag("new-username")]`; its projector maps the command's `new-username` tag to the event's `username` tag with `From = "new-username"`. State keeps maps of taken flags and release timestamps, and deciders compare `retainedUntil > now`.

## Scenarios

The tests cover registration, closing accounts, changing usernames, duplicate usernames, changes to claimed usernames, and the retention boundary for closed and changed names.

Run:

```bash
dotnet test samples/UniqueUsername/UniqueUsername.slnx -c Release
```
