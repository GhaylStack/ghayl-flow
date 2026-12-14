using GhaylFlow.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Multitenancy.Contracts.v1.GetTenantMigrations;

public sealed record GetTenantMigrationsQuery : IQuery<IReadOnlyCollection<TenantMigrationStatusDto>>;