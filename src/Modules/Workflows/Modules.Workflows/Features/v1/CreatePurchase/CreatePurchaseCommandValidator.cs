using FluentValidation;
using GhaylFlow.Modules.Workflows.Contracts.v1;

namespace GhaylFlow.Modules.Workflows.Features.v1.CreatePurchase;

public sealed class CreatePurchaseCommandValidator : AbstractValidator<CreatePurchaseCommand>
{
    public CreatePurchaseCommandValidator()
    {
        RuleFor(x => x.VersionId).NotEmpty();
        RuleFor(x => x.SubmissionKey).NotEmpty();
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(240).Must(value => value?.Contains('\0', StringComparison.Ordinal) != true);
        RuleFor(x => x.Amount).GreaterThan(0m).PrecisionScale(15, 3, false);
        RuleFor(x => x.Currency).NotEmpty().Matches("\\A[A-Z]{3}\\z");
        RuleFor(x => x.Due).NotEmpty().LessThan(DateOnly.MaxValue);
    }
}
