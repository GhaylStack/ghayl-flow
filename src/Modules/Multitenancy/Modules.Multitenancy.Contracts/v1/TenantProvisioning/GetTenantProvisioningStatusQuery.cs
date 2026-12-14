using GhaylFlow.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Multitenancy.Contracts.v1.TenantProvisioning;

public sealed record GetTenantProvisioningStatusQuery(string TenantId) : IQuery<TenantProvisioningStatusDto>;