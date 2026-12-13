using GhaylFlow.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Multitenancy.Contracts.v1.TenantProvisioning;

public sealed record RetryTenantProvisioningCommand(string TenantId) : ICommand<TenantProvisioningStatusDto>;