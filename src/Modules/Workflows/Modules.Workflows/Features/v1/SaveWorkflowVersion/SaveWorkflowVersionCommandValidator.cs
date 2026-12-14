using FluentValidation;
using GhaylFlow.Modules.Workflows.Contracts.v1;

namespace GhaylFlow.Modules.Workflows.Features.v1.SaveWorkflowVersion;

public sealed class SaveWorkflowVersionCommandValidator : AbstractValidator<SaveWorkflowVersionCommand>
{
    public SaveWorkflowVersionCommandValidator()
    {
        RuleFor(x => x.UnitId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160).Must(value => value?.Contains('\0', StringComparison.Ordinal) != true);
        RuleFor(x => x.Steps).NotEmpty().Must(s => s is { Count: > 0 and <= 64 } && s[0]?.When is null);
        RuleFor(x => x.PreventSelfApproval).Equal(true)
            .When(x => x.Steps?.Any(s => s?.When is not null) == true);
        RuleForEach(x => x.Steps).NotNull().ChildRules(step =>
        {
            step.RuleFor(x => x.When).Must(PurchaseRouting.IsValid);
            step.RuleFor(x => x.Name).NotEmpty().MaximumLength(160).Must(value => value?.Contains('\0', StringComparison.Ordinal) != true);
            step.RuleFor(x => x.AssigneeKind).Must(k => k is "User" or "Unit" or "Role");
            step.RuleFor(x => x.TargetId).NotEmpty();
            step.RuleFor(x => x.TimeZone).MaximumLength(100).Must(zone =>
                zone is null || (zone.Length is > 0 and <= 100 && TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _)));
            step.RuleFor(x => x.ArabicName).NotEmpty().MaximumLength(160).Must(value => value?.Contains('\0', StringComparison.Ordinal) != true);
            step.RuleFor(x => x.CoReviewerId).Must((s, id) => !id.HasValue ||
                (s.AssigneeKind == "User" && id != Guid.Empty && id != s.TargetId));
            step.RuleFor(x => x.EscalationId).Must((s, id) => !id.HasValue ||
                (id != Guid.Empty && id != s.TargetId && id != s.CoReviewerId));
        });
    }
}
