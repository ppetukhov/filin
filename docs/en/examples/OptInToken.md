# Opt-In Token — Dynamic Consistency Boundaries (DCB) with Filin

[English](OptInToken.md) | [Русский](../../ru/examples/OptInToken.md)

This repository contains a complete, production-ready implementation of the **Opt-In Token** example based on the specification from [dcb.events/examples/opt-in-token/](https://dcb.events/examples/opt-in-token/), implemented using the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Challenge

In modern web applications, double opt-in email verification and passwordless authentication rely on one-time verification tokens or passwords (OTP). Enforcing business invariants for double opt-in registration introduces specific technical challenges:

1. **Simple OTP Verification**: A user receives an OTP code (e.g., via email or SMS) that must match the pending sign-up request exactly.
2. **Expiring OTP Verification**: OTP codes are time-bound (e.g., valid for 60 minutes). Attempting to confirm an expired code must be rejected.
3. **Single-Use Enforcement**: An OTP code can be confirmed exactly once. Subsequent attempts to confirm the same code must fail with a clear business error.
4. **Preventing Duplicate Pending Sign-Ups**: Initiating a sign-up with an active, non-expired OTP code must prevent duplicate pending registration requests.

### The Core Problem in Event Sourcing & DDD:

How do you validate short-lived verification codes and enforce single-use and expiration constraints without:
- Storing bloated state inside a monolithic `User` or `Account` aggregate root?
- Maintaining external token tables in relational databases with background TTL cleanup jobs?
- Passing excessively long cryptographic signed tokens (JWTs) that cannot be revoked prior to expiration?

---

## 🏛 Traditional Approaches

Historically, domain-driven architectures handle email verification and OTP tokens through one of three common trade-offs:

### 1. Stateless Cryptographic Tokens (e.g., Signed JWTs / HMAC URLs)

- **Mechanism**: Encode user claims, expiration timestamps, and cryptographic signatures directly into the token payload or URL sent to the user.
- **Drawback**: Tokens can become very long and unwieldy for manual code entry (like 6-digit PINs). Crucially, stateless tokens cannot be explicitly revoked or invalidated after a single use without maintaining a server-side revocation blacklist, nullifying their stateless advantage.

### 2. Database Token Tables / Redis KV Stores with TTL

- **Mechanism**: Persist OTP tokens in a relational database table or Redis cache alongside status flags (`is_used`, `expires_at`).
- **Drawback**: Bypasses Event Sourcing principles by storing mutable state out-of-band. Requires scheduled background cleanup jobs to prune millions of expired tokens, and introduces concurrency race conditions if a user clicks the confirmation link multiple times simultaneously.

### 3. Monolithic User Aggregate Root

- **Mechanism**: Append all sign-up attempts, OTP codes, and confirmation timestamps to a single `UserAggregate`.
- **Drawback**: Causes database contention if the user triggers multiple resend/confirmation events concurrently, bloating the aggregate stream with transient verification attempts that clutter long-term domain event history.

---

## ⚡ Filin Approaches (Dynamic Consistency Boundaries)

The **Filin** library solves this challenge using **Dynamic Consistency Boundaries (DCB)**. Instead of rigid aggregate roots or external token stores, consistency boundaries are dynamically constructed based on event tags assigned to commands and events.

### Key Concepts in Filin:

#### 1. Dynamic Tag-Based Boundaries

Commands and events declare affected domain tags using attributes:
```csharp
public sealed partial record InitiateSignUp(
    [EventTag("emailAddress")] EmailAddress EmailAddress,
    [EventTag("otp")] Otp Otp,
    string Name,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset InitiatedAt) : ICommand<OptInState>;
```
When `InitiateSignUp` or `ConfirmSignUp` is executed, Filin dynamically forms a consistency boundary containing events tagged with `emailAddress:{email}` **AND** `otp:{otp}`. This isolates the lifecycle of each specific OTP code to its own narrow stream without locking unrelated user registrations.

#### 2. Specialized Decision States & Deciders

Instead of loading full user history, `OptInStateProjector` projects only the events matching the dynamic `emailAddress` and `otp` tags into a lightweight decision state (`OptInState`):
```csharp
public sealed record OptInState
{
    public bool IsPending { get; init; }
    public bool IsUsed { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTimeOffset? ExpiresAt { get; init; }
}
```
The deciders validate all business rules deterministically:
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

#### 3. Single-Use & Expiration Validation

The boundary ensures that once a `SignUpConfirmed` event is appended, `state.IsUsed` transitions to `true`. Any subsequent `ConfirmSignUp` command within the same boundary immediately evaluates to `DomainErrors.OptIn.AlreadyUsed`.

#### 4. FailFast Projectors

All projectors enforce the **FailFast** principle by throwing `UnexpectedEventTypeException` when encountering unknown or unexpected event types:
```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. DomainErrors Factory

Business rule violations return explicit, strongly-typed `DecideResult` instances via `DomainErrors`, mapping directly to HTTP `422 Unprocessable Entity` RFC 7807 `ProblemDetails` responses.

#### 6. In-Memory Projections

`OptInStateProjector` and `OptInViewProjector` are marked `InMemoryOnly = true`: OTP state is ephemeral and consists of one or two small `SignUpInitiated`/`SignUpConfirmed` events, so replaying it is cheaper than persisting it. The aggregate opt-ins list stays persistent, and `Playground.Web` still registers `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API Endpoints Overview

- `GET /opt-in-token/sign-ups` — Retrieve all opt-in registrations (`200 OK`)
- `POST /opt-in-token/sign-ups` — Initiate double opt-in sign-up process (`201 CreatedAtRoute`)
- `POST /opt-in-token/sign-ups/confirm` — Confirm double opt-in sign-up with OTP code (`200 OK`)
- `GET /opt-in-token/sign-ups/{emailAddress}/{otp}` — Retrieve sign-up status by email address and OTP code (`200 OK` or `404 Not Found`)

---

## 💡 Conclusion

The **Filin Approach (DCB)** provides an elegant, event-sourced solution for double opt-in verification and OTP token management:

1. **Zero External Storage**: Eliminates the need for external token tables, Redis caches, or background TTL cleanup jobs.
2. **Strict Single-Use Guarantees**: Prevents double-confirmation race conditions through strong consistency within the dynamic `emailAddress` + `otp` boundary.
3. **Clean Domain Logic**: Deciders and projectors remain pure, side-effect-free, and highly testable functions.
4. **Declarative Boundaries**: Boundaries are configured declaratively using attributes (`[EventTag]`), isolating individual verification attempts completely in parallel.
