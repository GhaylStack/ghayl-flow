using GhaylFlow.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Catalog.Contracts.v1.Categories;

public sealed record GetCategoryTreeQuery : IQuery<IReadOnlyList<CategoryTreeNodeDto>>;
