# Opt-In Token

[English](OptInToken.md) | [Русский](../../ru/examples/OptInToken.md)

Based on [dcb.events/examples/opt-in-token](https://dcb.events/examples/opt-in-token/). Sample: [`samples/OptInToken`](../../../samples/OptInToken/README.md).

## Challenge

Implement a double opt-in flow that verifies an email address with a short one-time password (OTP). The code can be used once and expires after 60 minutes. The core problem is enforcing single use and expiration for a short code without a mutable out-of-band token store or a race between concurrent confirmations.

## Traditional approaches

- **Stateless signed token:** encode claims, expiry, and a signature in a JWT or HMAC link; tokens are too long for manual OTP entry, and single-use or revocation requires a server-side blacklist that removes the stateless benefit.
- **Persisted token:** store the OTP with `used` and `expires_at` flags in a database or TTL cache; this adds cleanup jobs, breaks event-sourced state, and needs locking against concurrent confirmation requests.

## DCB model

Events: `SignUpInitiated` (with `expiresAt`) and `SignUpConfirmed`.

Commands: `InitiateSignUp(emailAddress, otp, name, now)` and `ConfirmSignUp(emailAddress, otp, now)`.

Projections:

- `SignUpPending(email, otp)`;
- `SignUpName(email, otp)`;
- `OtpUsed(email, otp)`;
- `OtpExpiresAt(email, otp)`.

The confirmation checks pending state, single use, and expiration against `now`. Time is passed in the command so the decision stays deterministic.

## Filin implementation

Both events and commands declare `emailAddress` and `otp` with `[EventTag]`. `OptInStateProjector` stores sign-ups in a map keyed by `(emailAddress, otp)`. `ConfirmSignUpDecider` rejects missing, used, and expired codes; `InitiateSignUpDecider` stores `now + 60 minutes` as the expiration.

## Scenarios

The tests cover initiating sign-up, confirming a missing OTP, a wrong email address, an already-used OTP, a valid OTP, and an expired OTP.

Run:

```bash
dotnet test samples/OptInToken/OptInToken.slnx -c Release
```
