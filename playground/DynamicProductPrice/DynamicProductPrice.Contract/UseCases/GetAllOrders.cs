using DynamicProductPrice.ReadModels;

using Filin;

namespace DynamicProductPrice.UseCases;

/// <summary>
/// Query to retrieve all placed orders across all products.
/// </summary>
public sealed partial record GetAllOrders : IQuery<OrdersView>;
