# Unique Username — Dynamic Consistency Boundaries (DCB) with Filin

[English](UniqueUsername.md) | [Русский](../../ru/examples/UniqueUsername.md)

This repository contains a complete, production-ready implementation of the **Unique Username** example based on the specification from [dcb.events/examples/unique-username/](https://dcb.events/examples/unique-username/), implemented using the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Challenge

In event-driven and event-sourced systems, enforcing globally unique values—such as user handles, email addresses, or serial numbers—is one of the classic architectural hurdles. Unlike relational databases with built-in `UNIQUE` index constraints, event-sourced architectures separate read and write models, making immediate global uniqueness checks non-trivial.

The system requires handling the following domain constraints:

1. **Globally Unique Username**: Every registered account must claim a username that is strictly unique across all active accounts in the system.
2. **Account Lifecycle & Modifications**: Users can register new accounts with a handle, update their username over time, or close their account entirely.
3. **Username Release**: Closing an account or changing a username releases the previously held handle, making it potentially available for future assignment.
4. **Username Retention Window**: To prevent identity impersonation or instant handle sniping, released usernames must remain locked in a retention window (e.g., a 3-day retention period) before becoming available to other users.

### The Core Problem in Event Sourcing & DDD:

How do you enforce global uniqueness and time-based retention rules across independent entities (`Account` and `Username`) during command evaluation without:
- Creating a single, monolithic "Username Index" aggregate root that serializes all account registrations in the entire system?
- Introducing race conditions under eventual consistency where two users register the same handle simultaneously?
- Adding complex out-of-band locking mechanisms (e.g. Redis locks or dual-writes to relational SQL tables) that break Event Sourcing guarantees?

---

## 🏛 Traditional Approaches

Historically, event-driven architectures address global uniqueness through one of three common trade-offs:

### 1. Eventual Consistency & Post-Facto Correction

- **Mechanism**: Execute command checks against an asynchronously updated Read Model index. If two concurrent requests claim the same handle, record both events and rely on background workers or sagas to detect the collision later and revoke one account.
- **Drawback**: Poor user experience (a user receives a registration confirmation only to have their handle revoked moments later), administrative overhead, and security risks associated with temporary identity confusion.

### 2. Dedicated Out-of-Band Storage / Relational Unique Constraints

- **Mechanism**: Maintain a dedicated relational table or key-value cache (e.g., Redis) storing claimed handles. Before writing an event, perform a synchronous check-and-insert into the external store.
- **Drawback**: Creates a dual-write problem. If the event store append fails after inserting into the unique index (or vice versa), the system enters an inconsistent state with orphan locks. Doing both atomically requires complex distributed transactions (2PC).

### 3. Reservation Pattern & Sagas

- **Mechanism**: Initiate handle allocation using a two-phase saga: first emit a `UsernameReserved` event, verify global uniqueness asynchronously, and then emit `UsernameConfirmed` or `UsernameReservationFailed`.
- **Drawback**: High architectural complexity, multiple state transitions for a simple registration request, latency delays, and the need to manage expired or abandoned reservations.

---

## ⚡ Filin Approaches (Dynamic Consistency Boundaries)

The **Filin** library solves this challenge cleanly using **Dynamic Consistency Boundaries (DCB)**. Instead of rigid aggregate roots or out-of-band locks, consistency boundaries are formed dynamically around the specific tags declared by incoming commands.

### Key Concepts in Filin:

#### 1. Dynamic Tag-Based Boundaries

Accounts are identified by their normalized `Username`; there is no separate account identifier. Commands declare domain tags using declarative attributes:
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
When `RegisterAccount` or `CloseAccount` is executed, Filin dynamically locks only the streams tagged with `username:{username}`. For `ChangeUsername`, the input tag `new-username:{newUsername}` is mapped to the target tag `username:{newUsername}` by `[QueryTagParameters(2, "username", From = "new-username")]`, so the decision state includes the history of both the current and the new handle. Unrelated usernames execute completely in parallel without lock contention.

#### 2. Specialized Decision States & Deciders

Filin projects only the relevant events into lightweight decision states designed specifically for command validation:

- **`RegisterAccountDecider`**: Evaluates whether a handle is taken or within its 3-day retention period.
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

- **`ChangeUsernameDecider`**: Validates that the current handle is present and active, while simultaneously checking availability and retention of the new handle.
- **`UsernameChangeStateProjector`**: Builds the `Usernames` dictionary keyed by `Username`. It combines events for the current username using `[QueryTagParameters(1, "username")]` with events for the new username using `[QueryTagParameters(2, "username", From = "new-username")]`:
```csharp
[Projector("UsernameChangeStateProjector")]
[QueryEventTypes(1, "AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters(1, "username")]
[QueryEventTypes(2, "AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters(2, "username", From = "new-username")]
sealed partial class UsernameChangeStateProjector : IProjector<UsernameChangeState>
```
- **`CloseAccountDecider`**: Emits only a single `AccountClosed` event keyed by the username.

#### 3. Deterministic Username Retention Logic

The domain enforces a **3-day retention duration** (`TimeSpan.FromDays(3)`) for released handles. The decision logic compares the command timestamp (`command.Now`) against `ReleasedAt` stored in `UsernameState`, ensuring deterministic behavior without side effects. Both `AccountClosed` and `UsernameReleased` events mark a username as released and record the event timestamp as `ReleasedAt`.

#### 4. Atomic Multi-Event Emission

When an account changes its handle, `ChangeUsernameDecider` emits two events in a single atomic transaction. Both events are created with `.ToDcbEvent([])` so that command input tags do not pollute the event tags; each event carries only its own `username` tag:
```csharp
// ChangeUsernameDecider emits two events atomically:
return (
    new V1.UsernameReleased(command.CurrentUsername).ToDcbEvent([]),
    new V1.UsernameClaimed(command.NewUsername).ToDcbEvent([])
);

// CloseAccountDecider emits only AccountClosed:
return new V1.AccountClosed(command.Username).ToDcbEvent(command);
```

#### 5. FailFast Projectors

All projectors enforce the **FailFast** principle by throwing `UnexpectedEventTypeException` when encountering unhandled event types:
```csharp
var evt => throw UnexpectedEventTypeException(evt)
```

#### 6. DomainErrors Factory

Business rule violations return strongly-typed `DecideResult` domain errors mapped directly to HTTP `422 Unprocessable Entity` RFC 7807 responses (`USERNAME_TAKEN`, `ACCOUNT_NOT_FOUND`, `ACCOUNT_CLOSED`).

#### 7. In-Memory Projections

`AccountStateProjector`, `AccountViewProjector`, `UsernameChangeStateProjector`, and `UsernameStateProjector` are marked `InMemoryOnly = true`: each username sees only a handful of small register/claim/close/release events, so replay is cheaper than projection store load/save. The aggregate accounts list stays persistent, and `Playground.Web` still registers `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API Endpoints Overview

- `GET /unique-username/accounts` — List all accounts (`200 OK`)
- `POST /unique-username/accounts` — Register a new account identified by its username (`201 Created` with `Location` header)
- `GET /unique-username/accounts/{username}` — Retrieve account details by username (`200 OK`)
- `PATCH /unique-username/accounts/{username}` — Change an account's username (`204 No Content`)
- `DELETE /unique-username/accounts/{username}` — Close an account (`204 No Content`)

---

## 💡 Conclusion

The **Filin Approach (DCB)** offers an elegant solution to the classic unique constraint problem in Event Sourcing:

1. **Targeted Consistency Boundaries**: The consistency boundary is scoped strictly to `username:{username}`. Registration of different handles occurs in parallel without global database bottlenecks.
2. **Strong Uniqueness Guarantees**: Global uniqueness and retention policies are validated synchronously during command evaluation without eventual consistency race conditions.
3. **Pure Domain Logic**: Deciders and projectors are side-effect-free, deterministic, and easily unit-tested functions.
4. **Zero Out-of-Band Dependencies**: Eliminates the need for external Redis locks, SQL unique constraints, or multi-step saga orchestration.
