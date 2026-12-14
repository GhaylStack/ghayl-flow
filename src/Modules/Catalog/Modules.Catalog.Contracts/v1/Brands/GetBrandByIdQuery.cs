using GhaylFlow.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Catalog.Contracts.v1.Brands;

public sealed record GetBrandByIdQuery(Guid BrandId) : IQuery<BrandDto>;
