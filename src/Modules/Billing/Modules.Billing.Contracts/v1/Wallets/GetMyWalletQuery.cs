using GhaylFlow.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Billing.Contracts.v1.Wallets;

public sealed record GetMyWalletQuery : IQuery<WalletDto>;
