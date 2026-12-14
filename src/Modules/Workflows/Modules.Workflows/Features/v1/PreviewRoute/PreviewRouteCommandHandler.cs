using FluentValidation;
using GhaylFlow.Modules.Workflows.Contracts;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;

namespace GhaylFlow.Modules.Workflows.Features.v1.PreviewRoute;

public sealed class PreviewRouteCommandValidator : AbstractValidator<PreviewRouteCommand>
{
    public PreviewRouteCommandValidator()
    {
        RuleFor(c => c.UnitId).NotEmpty();
        RuleFor(c => c.Currency).NotEmpty().Matches(@"\A[A-Z]{3}\z");
        RuleFor(c => c.Amount).GreaterThan(0m).PrecisionScale(15, 3, false);
        RuleFor(c => c.Rules).Must(rules => rules is { Count: > 0 and <= 64 } &&
            rules[0] is null && rules.All(PurchaseRouting.IsValid));
    }
}

public sealed class PreviewRouteCommandHandler(WorkflowAccess access) : ICommandHandler<PreviewRouteCommand, int[]>
{
    public async ValueTask<int[]> Handle(PreviewRouteCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        await access.RequireAsync(command.UnitId, WorkflowPermissions.ManageDefinitions, cancellationToken).ConfigureAwait(false);
        return PurchaseRouting.Select(command.Rules, command.Amount, command.Currency);
    }
}
