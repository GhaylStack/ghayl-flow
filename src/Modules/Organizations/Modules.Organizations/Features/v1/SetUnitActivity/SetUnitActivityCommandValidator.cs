using FluentValidation;
using GhaylFlow.Modules.Organizations.Contracts.v1;
using GhaylFlow.Modules.Organizations.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylFlow.Modules.Organizations.Features.v1.SetUnitActivity;

public sealed class SetUnitActivityCommandValidator : AbstractValidator<SetUnitActivityCommand>
{
    public SetUnitActivityCommandValidator(IStringLocalizer<OrganizationsResources> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        RuleFor(x => x.Id).NotEmpty().WithName(localizer["Organizations.Field.Id"]);
    }
}
