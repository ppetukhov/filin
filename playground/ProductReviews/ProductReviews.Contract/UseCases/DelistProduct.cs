using Filin;

using ProductReviews.ReadModels;

namespace ProductReviews.UseCases;

/// <summary>
/// Command that requests the delisting of a product.
/// </summary>
public sealed partial record DelistProduct([EventTag("product")] ProductId ProductId) : ICommand<ProductDelistState>;
