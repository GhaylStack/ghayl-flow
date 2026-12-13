using FluentValidation;
using GhaylFlow.Framework.Core.Localization;
using GhaylFlow.Modules.Identity.Contracts.v1.Sessions.RevokeSession;
using Microsoft.Extensions.Localization;

namespace GhaylFlow.Modules.Identity.Features.v1.Sessions.RevokeSession;

public sealed class RevokeSessionCommandValidator : AbstractValidator<RevokeSessionCommand>
{
    public RevokeSessionCommandValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.SessionId)
            .NotEmpty().WithMessage(_ => localizer["Validation.SessionIdRequired"]);
    }
}