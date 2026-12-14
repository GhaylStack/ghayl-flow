using FluentValidation;
using GhaylFlow.Framework.Core.Localization;
using GhaylFlow.Framework.Web.Validation;
using GhaylFlow.Modules.Identity.Contracts.v1.Users.SearchUsers;
using Microsoft.Extensions.Localization;

namespace GhaylFlow.Modules.Identity.Features.v1.Users.SearchUsers;

public sealed class SearchUsersQueryValidator : AbstractValidator<SearchUsersQuery>
{
    public SearchUsersQueryValidator(IStringLocalizer<SharedResources> localizer)
    {
        Include(new PagedQueryValidator<SearchUsersQuery>(localizer));

        RuleFor(q => q.Search)
            .MaximumLength(200)
            .When(q => !string.IsNullOrEmpty(q.Search));

        RuleFor(q => q.RoleId)
            .MaximumLength(450)
            .When(q => !string.IsNullOrEmpty(q.RoleId));
    }
}