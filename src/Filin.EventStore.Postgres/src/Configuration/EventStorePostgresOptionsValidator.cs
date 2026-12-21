using Microsoft.Extensions.Options;

namespace Filin.Configuration;

/// <summary>
/// Provides compile-time generated validation for <see cref="EventStorePostgresOptions"/> using data annotations.
/// </summary>
[OptionsValidator]
sealed partial class EventStorePostgresOptionsValidator : IValidateOptions<EventStorePostgresOptions>
{
}
