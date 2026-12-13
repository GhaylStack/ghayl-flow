using Finbuckle.MultiTenant.Abstractions;
using GhaylFlow.Framework.Shared.Multitenancy;
using GhaylFlow.Modules.Multitenancy.Contracts.Authorization;
using GhaylFlow.Modules.Multitenancy.Contracts;
using GhaylFlow.Modules.Multitenancy.Contracts.v1.ResetTenantTheme;
using Mediator;

namespace GhaylFlow.Modules.Multitenancy.Features.v1.ResetTenantTheme;

public sealed class ResetTenantThemeCommandHandler(
    ITenantThemeService themeService,
    IMultiTenantContextAccessor<AppTenantInfo> tenantAccessor)
    : ICommandHandler<ResetTenantThemeCommand>
{
    public async ValueTask<Unit> Handle(ResetTenantThemeCommand command, CancellationToken cancellationToken)
    {
        var tenantId = tenantAccessor.MultiTenantContext?.TenantInfo?.Id
            ?? throw new InvalidOperationException("No tenant context available");

        await themeService.ResetThemeAsync(tenantId, cancellationToken);

        return Unit.Value;
    }
}