using FluentValidation;
using GhaylFlow.Modules.Organizations.Contracts.v1;
using GhaylFlow.Modules.Organizations.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylFlow.Modules.Organizations.Features.v1.EndMembership;

public sealed class EndMembershipCommandValidator : AbstractValidator<EndMembershipCommand>
{
    public EndMembershipCommandValidator(IStringLocalizer<OrganizationsResources> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        RuleFor(x => x.Id).NotEmpty().WithName(localizer["Organizations.Field.Id"]);
        RuleFor(x => x.RecordId).NotEmpty().WithName(localizer["Organizations.Field.RecordId"]);
    }
}
