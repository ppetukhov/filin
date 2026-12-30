# Opt-In Token

[English](../../en/examples/OptInToken.md) | [Русский](OptInToken.md)

По мотивам [dcb.events/examples/opt-in-token](https://dcb.events/examples/opt-in-token/). Пример: [`samples/OptInToken`](../../../samples/OptInToken/README.md).

## Задача

Реализовать double opt-in: подтвердить email коротким одноразовым паролем (OTP). Код можно использовать один раз, срок действия — 60 минут.

## Модель DCB

События: `SignUpInitiated` (с `expiresAt`) и `SignUpConfirmed`.

Команды: `InitiateSignUp(emailAddress, otp, name, now)` и `ConfirmSignUp(emailAddress, otp, now)`.

Проекции:

- `SignUpPending(email, otp)`;
- `SignUpName(email, otp)`;
- `OtpUsed(email, otp)`;
- `OtpExpiresAt(email, otp)`.

Подтверждение проверяет ожидание, одноразовость и срок действия относительно `now`. Время передаётся в команде, чтобы решение оставалось детерминированным.

## Реализация на Filin

События и команды объявляют `emailAddress` и `otp` атрибутами `[EventTag]`. `OptInStateProjector` хранит регистрации в словаре по `(emailAddress, otp)`. `ConfirmSignUpDecider` отклоняет отсутствующий, использованный и просроченный код; `InitiateSignUpDecider` сохраняет `now + 60 minutes` как срок действия.

## Сценарии

Тесты покрывают инициирование регистрации, подтверждение отсутствующего OTP, чужой email, уже использованный OTP, корректный OTP и просроченный OTP.

Запуск:

```bash
dotnet test samples/OptInToken/OptInToken.slnx -c Release
```
