using GhaylFlow.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Catalog.Contracts.v1.Products;

public sealed record GetProductByIdQuery(Guid ProductId) : IQuery<ProductDto>;
