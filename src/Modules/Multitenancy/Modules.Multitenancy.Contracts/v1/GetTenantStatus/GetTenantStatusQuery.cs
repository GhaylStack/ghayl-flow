using GhaylFlow.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Multitenancy.Contracts.v1.GetTenantStatus;

public sealed record GetTenantStatusQuery(string TenantId) : IQuery<TenantStatusDto>;