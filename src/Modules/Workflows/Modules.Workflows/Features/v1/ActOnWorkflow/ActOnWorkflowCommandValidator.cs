using FluentValidation;
using GhaylFlow.Modules.Workflows.Contracts.v1;

namespace GhaylFlow.Modules.Workflows.Features.v1.ActOnWorkflow;

public sealed class ActOnWorkflowCommandValidator : AbstractValidator<ActOnWorkflowCommand>
{
    public ActOnWorkflowCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ExpectedRevision).GreaterThan(0);
        RuleFor(x => x.Action).Must(a => a is "Submit" or "Cancel" or "Approve" or "Reject" or "Return" or "Claim" or "Release" or "Remind" or "Escalate");
        RuleFor(x => x.Comment).MaximumLength(2000);
    }
}
