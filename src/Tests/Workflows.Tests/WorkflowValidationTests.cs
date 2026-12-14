using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Features.v1.ActOnWorkflow;
using GhaylFlow.Modules.Workflows.Features.v1.SaveWorkflowVersion;
using Shouldly;
using Xunit;

namespace Workflows.Tests;

public sealed class WorkflowValidationTests
{
    [Fact]
    public void Reject_embedded_null_in_decision_comment()
    {
        var command = new ActOnWorkflowCommand(Guid.NewGuid(), 1, "Reject", "reason\0invalid", null);
        var validator = new ActOnWorkflowCommandValidator();
        validator.Validate(command).IsValid.ShouldBeFalse();
        validator.Validate(command with { Comment = "سبب واضح" }).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Skip", 1)]
    [InlineData("Approve", 0)]
    public void Invalid_action_or_revision_is_rejected(string action, int revision) =>
        new ActOnWorkflowCommandValidator().Validate(new ActOnWorkflowCommand(Guid.NewGuid(), revision, action, null, null)).IsValid.ShouldBeFalse();

    [Fact]
    public void Path_requires_an_ordered_step_with_a_supported_assignee()
    {
        var validator = new SaveWorkflowVersionCommandValidator();
        var command = new SaveWorkflowVersionCommand(null, Guid.NewGuid(), "Review", true, []);
        validator.Validate(command).IsValid.ShouldBeFalse();
        validator.Validate(command with { Steps = [new ApprovalStep("Review", "Unknown", Guid.NewGuid(), "مراجعة")] }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Steps = [new ApprovalStep("Review", "Role", Guid.NewGuid(), "مراجعة")] }).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Two_person_review_requires_distinct_named_users()
    {
        var validator = new SaveWorkflowVersionCommandValidator();
        var step = new ApprovalStep("Review", "User", Guid.NewGuid(), "مراجعة", Guid.NewGuid(), Guid.NewGuid());
        bool Valid(ApprovalStep value) => validator.Validate(new SaveWorkflowVersionCommand(
            null, Guid.NewGuid(), "Review", true, [value])).IsValid;
        Valid(step).ShouldBeTrue();
        Valid(step with { ArabicName = "  " }).ShouldBeFalse();
        Valid(step with { ArabicName = null }).ShouldBeFalse();
        Valid(step with { CoReviewerId = step.TargetId }).ShouldBeFalse();
        Valid(step with { EscalationId = step.CoReviewerId }).ShouldBeFalse();
        Valid(step with { AssigneeKind = "Role" }).ShouldBeFalse();
        Valid(step with { ArabicName = new string('a', 161) }).ShouldBeFalse();
    }
}
