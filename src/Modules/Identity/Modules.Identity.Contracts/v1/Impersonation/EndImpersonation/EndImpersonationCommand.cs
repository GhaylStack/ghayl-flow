using GhaylFlow.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylFlow.Modules.Identity.Contracts.v1.Impersonation.EndImpersonation;

public sealed record EndImpersonationCommand() : ICommand<TokenResponse>;
