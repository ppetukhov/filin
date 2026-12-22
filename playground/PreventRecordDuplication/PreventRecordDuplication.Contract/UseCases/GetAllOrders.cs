using Filin;

using PreventRecordDuplication.ReadModels;

namespace PreventRecordDuplication.UseCases;

/// <summary>
/// Query to retrieve all placed orders.
/// </summary>
public sealed partial record GetAllOrders : IQuery<OrdersView>;
