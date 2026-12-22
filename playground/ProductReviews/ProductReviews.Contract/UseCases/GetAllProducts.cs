using Filin;

using ProductReviews.ReadModels;

namespace ProductReviews.UseCases;

/// <summary>
/// Represents a query to retrieve all products.
/// </summary>
public sealed partial record GetAllProducts : IQuery<ProductsView>;
