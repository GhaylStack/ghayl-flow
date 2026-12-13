using Mediator;

namespace GhaylFlow.Modules.Workflows.Contracts.v1;

public sealed record CreatePurchaseCommand(Guid VersionId, Guid SubmissionKey, string Subject,
    decimal Amount, string Currency, DateOnly Due) : ICommand<Guid>;
public sealed record PurchaseDto(Guid Id, WorkflowRequestDto Request,
    decimal Amount, string Currency, DateOnly Due);
public sealed record ListPurchasesQuery(Guid? RequestId) : IQuery<IReadOnlyList<PurchaseDto>>;
