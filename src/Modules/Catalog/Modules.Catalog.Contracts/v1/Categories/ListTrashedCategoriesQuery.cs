using GhaylFlow.Framework.Shared.Persistence;
using GhaylFlow.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Catalog.Contracts.v1.Categories;

public sealed record ListTrashedCategoriesQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<CategoryDto>>;
