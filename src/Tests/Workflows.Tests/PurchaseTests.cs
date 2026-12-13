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
        validator.Validate(command with { Amount = 12.7500m }).IsValid.ShouldBeFalse();
        validator.Validate(command with { VersionId = Guid.Empty }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Subject = " " }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Subject = "test\0invalid" }).IsValid.ShouldBeFalse();
        validator.Validate(command with { SubmissionKey = Guid.Empty }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Amount = -1m }).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12.7501)]
    public void Reject_invalid_precision_or_zero(double amount) =>
        new CreatePurchaseCommandValidator().Validate(new CreatePurchaseCommand(Guid.NewGuid(), Guid.NewGuid(),
            "Test", (decimal)amount, "OMR", new DateOnly(2031, 1, 1))).IsValid.ShouldBeFalse();

    [Theory]
    [InlineData(3, 9, 5)]
    [InlineData(11, 2, 4)]
    public void Havana_deadline_begins_at_first_valid_instant(int month, int day, int utcHour)
    {
        var step = new ApprovalStep("Review", "User", Guid.NewGuid(), TimeZone: "America/Havana");
        var due = new DateOnly(2025, month, day);
        var start = GhaylFlow.Modules.Workflows.Features.FlowDeadlines.Start(due, step);
        start.ShouldBe(new DateTimeOffset(2025, month, day, utcHour, 0, 0, TimeSpan.Zero));
        GhaylFlow.Modules.Workflows.Features.FlowDeadlines.Today(start.AddTicks(-1), step).ShouldBe(due.AddDays(-1));
    }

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
