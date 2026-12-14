using GhaylFlow.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Multitenancy.Contracts.v1.UpdateTenantTheme;

public sealed record UpdateTenantThemeCommand(TenantThemeDto Theme) : ICommand;