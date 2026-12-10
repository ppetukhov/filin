using Filin;

using PreventRecordDuplication.ReadModels;

namespace PreventRecordDuplication.UseCases;

/// <summary>
/// Query to retrieve details for a specific order by its identifier.
/// </summary>
/// <param name="OrderId">The unique identifier of the order.</param>
public sealed partial record GetOrderById(
    [EventTag("orderId")] OrderId OrderId) : IQuery<OrderView>;
