# Opt-In Token

[English](OptInToken.md) | [Русский](../../ru/examples/OptInToken.md)

Based on [dcb.events/examples/opt-in-token](https://dcb.events/examples/opt-in-token/). Sample: [`samples/OptInToken`](../../../samples/OptInToken/README.md).

## Challenge

Implement a double opt-in flow that verifies an email address with a short one-time password (OTP). The code can be used once and expires after 60 minutes.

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
