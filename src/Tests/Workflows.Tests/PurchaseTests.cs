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
}
