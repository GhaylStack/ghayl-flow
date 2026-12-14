using FluentValidation;
using GhaylFlow.Modules.Organizations.Contracts.v1;
using GhaylFlow.Modules.Organizations.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylFlow.Modules.Organizations.Features.v1.MoveUnit;

public sealed class MoveUnitCommandValidator : AbstractValidator<MoveUnitCommand>
{
    public MoveUnitCommandValidator(IStringLocalizer<OrganizationsResources> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        RuleFor(x => x.Id).NotEmpty().WithName(localizer["Organizations.Field.Id"]);
    }
}
