using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Features.v1.CreatePurchase;
using Shouldly;
using Xunit;

namespace Workflows.Tests;

public sealed class PurchaseTests
{
    [Fact]
    public void Validate_required_identity_and_product_fields()
    {
        var validator = new CreatePurchaseCommandValidator();
        var command = new CreatePurchaseCommand(Guid.NewGuid(), Guid.NewGuid(), "Synthetic", 12.345m, "OMR", new DateOnly(2031, 4, 3));
        validator.Validate(command).IsValid.ShouldBeTrue();
        validator.Validate(command with { VersionId = Guid.Empty }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Subject = " " }).IsValid.ShouldBeFalse();
        validator.Validate(command with { SubmissionKey = Guid.Empty }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Amount = -1m }).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12.7501)]
    public void Reject_invalid_precision_or_zero(double amount) =>
        new CreatePurchaseCommandValidator().Validate(new CreatePurchaseCommand(Guid.NewGuid(), Guid.NewGuid(),
            "Test", (decimal)amount, "OMR", new DateOnly(2031, 1, 1))).IsValid.ShouldBeFalse();

    [Fact]
    public void Muscat_midnight_is_the_start_of_the_deadline()
    {
        var step = new ApprovalStep("Review", "User", Guid.NewGuid(), TimeZone: "Asia/Muscat");
        var due = new DateOnly(2031, 4, 1);
        var midnight = GhaylFlow.Modules.Workflows.Features.FlowDeadlines.Start(due, step);
        midnight.Hour.ShouldBe(20);
        GhaylFlow.Modules.Workflows.Features.FlowDeadlines.Today(midnight.AddSeconds(-1), step).ShouldBe(due.AddDays(-1));
        GhaylFlow.Modules.Workflows.Features.FlowDeadlines.Today(midnight, step).ShouldBe(due);
    }
}
