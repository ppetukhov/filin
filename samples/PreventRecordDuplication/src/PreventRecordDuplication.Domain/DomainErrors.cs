using Filin;

namespace PreventRecordDuplication;

static class DomainErrors
{
    internal static DecideResult AlreadyPlaced(string idempotencyToken) =>
        ("ORDER_ALREADY_PLACED", $"Order with idempotency token '{idempotencyToken}' was already placed.");
}
