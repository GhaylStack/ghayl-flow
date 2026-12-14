using Mediator;

namespace GhaylFlow.Modules.Catalog.Contracts.v1.Categories;

public sealed record DeleteCategoryCommand(Guid CategoryId) : ICommand<Unit>;
