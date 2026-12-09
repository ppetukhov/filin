using DynamicProductPrice.ReadModels;

using Filin;

namespace DynamicProductPrice.UseCases;

/// <summary>
/// Query to retrieve details for a specific order by its identifier.
/// </summary>
/// <param name="OrderId">The unique identifier of the target order.</param>
public sealed partial record GetOrder(
    [EventTag("order")] OrderId OrderId) : IQuery<OrderView>;
