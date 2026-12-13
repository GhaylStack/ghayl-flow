using FluentValidation;
using GhaylFlow.Modules.Workflows.Contracts.v1;

namespace GhaylFlow.Modules.Workflows.Features.v1.ActOnWorkflow;

public sealed class ActOnWorkflowCommandValidator : AbstractValidator<ActOnWorkflowCommand>
{
    public ActOnWorkflowCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ExpectedRevision).GreaterThan(0);
        RuleFor(x => x.Action).Must(a => a is "Submit" or "Cancel" or "Approve" or "Reject" or "Return" or "Claim" or "Release" or "Remind" or "Escalate" or "Revise");
        RuleFor(x => x.Correction).NotNull().When(x => x.Action == "Revise");
        RuleFor(x => x.Correction).Null().Unless(x => x.Action == "Revise");
        RuleFor(x => x.Correction).ChildRules(values =>
        {
            values.RuleFor(x => x!.Subject).NotEmpty().MaximumLength(240).Must(value => value?.Contains('\0', StringComparison.Ordinal) != true);
            values.RuleFor(x => x!.Amount).GreaterThan(0m).PrecisionScale(15, 3, false);
            values.RuleFor(x => x!.Currency).NotEmpty().Matches(@"\A[A-Z]{3}\z");
            values.RuleFor(x => x!.Due).NotEmpty().LessThan(DateOnly.MaxValue);
        });
        RuleFor(x => x.Comment).MaximumLength(2000).Must(value => value?.Contains('\0', StringComparison.Ordinal) != true);
    }
}
