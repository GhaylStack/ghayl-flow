using Finbuckle.MultiTenant.Abstractions;
using GhaylFlow.Framework.Core.Exceptions;
using GhaylFlow.Framework.Shared.Multitenancy;
using GhaylFlow.Modules.Billing.Contracts.Dtos;
using GhaylFlow.Modules.Billing.Contracts.v1.Wallets;
using GhaylFlow.Modules.Billing.Mappings;
using GhaylFlow.Modules.Billing.Services;
using Mediator;
using Microsoft.Extensions.Options;

namespace GhaylFlow.Modules.Billing.Features.v1.Wallets.GetMyWallet;

public sealed class GetMyWalletQueryHandler(
    IBillingService billingService,
    IMultiTenantContextAccessor<AppTenantInfo> tenantAccessor,
    IOptions<BillingCurrencyOptions> currencyOptions)
    : IQueryHandler<GetMyWalletQuery, WalletDto>
{
    public async ValueTask<WalletDto> Handle(GetMyWalletQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        // BillingDbContext is not tenant-filtered; resolve caller's own tenant and scope strictly to it.
        var tenantId = tenantAccessor.MultiTenantContext?.TenantInfo?.Id
            ?? throw new UnauthorizedException("Tenant context is required.").Localized("Error.TenantContextRequired");

        var wallet = await billingService.GetOrCreateWalletAsync(tenantId, currencyOptions.Value.DefaultCurrency, cancellationToken).ConfigureAwait(false);
        return wallet.ToDto();
    }
}
