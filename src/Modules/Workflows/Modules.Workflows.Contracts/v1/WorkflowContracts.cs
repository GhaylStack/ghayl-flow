using Mediator;

namespace GhaylFlow.Modules.Workflows.Contracts.v1;

public sealed record WorkflowUnitDto(Guid Id, string Name, string? ArabicName);
public sealed record ListWorkflowUnitsQuery(string Permission) : IQuery<IReadOnlyList<WorkflowUnitDto>>;

public sealed record PurchaseRule(string Currency, decimal? Minimum = null, decimal? Below = null);
public sealed record PreviewRouteCommand(Guid UnitId, decimal Amount, string Currency, IReadOnlyList<PurchaseRule?> Rules)
    : ICommand<int[]>;
public sealed record CallbackStatusDto(string State, int Failures, DateTime? NextRetryAt);
public sealed record ApprovalStep(string Name, string AssigneeKind, Guid TargetId,
    string? ArabicName = null, Guid? CoReviewerId = null, Guid? EscalationId = null, string? TimeZone = null, PurchaseRule? When = null)
{
    // Hydrated only from the server-owned version, never accepted or published over HTTP.
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<Guid>? Reviewers { get; init; }
}
public sealed record DefinitionVersionDto(Guid Id, Guid FamilyId, int Version, Guid UnitId, string Name,
    bool PreventSelfApproval, bool Active, IReadOnlyList<ApprovalStep> Steps);
public sealed record WorkflowRequestDto(Guid Id, Guid VersionId, Guid UnitId, Guid RequesterId, string Subject,
    string? SourceType, string? SourceId, string Status, int Step, int Revision, Guid? ClaimedBy = null,
    DateTimeOffset? ClaimUntil = null, Guid? FirstApproval = null, DateOnly? Due = null);
public sealed record WorkflowDecisionDto(int Revision, string Action, string Status, int Step, Guid ActorId,
    Guid? GrantorId, Guid? DelegationId, string? Comment, DateTimeOffset At, string? PriorPurchase = null);
public sealed record WorkflowDetailsDto(WorkflowRequestDto Request, DefinitionVersionDto Definition,
    IReadOnlyList<WorkflowDecisionDto> History, IReadOnlyList<Guid> Attachments, bool CanDecide, bool CanEdit,
    IReadOnlyList<int>? Route = null, CallbackStatusDto? Callback = null);
public sealed record WorkflowDelegationDto(Guid Id, Guid UnitId, Guid GrantorId, Guid DelegateId, string Permission,
    DateTimeOffset StartsAt, DateTimeOffset EndsAt, DateTimeOffset? RevokedAt);

public sealed record SaveWorkflowVersionCommand(Guid? FamilyId, Guid UnitId, string Name,
    bool PreventSelfApproval, IReadOnlyList<ApprovalStep> Steps) : ICommand<Guid>;
public sealed record ActivateWorkflowVersionCommand(Guid Id) : ICommand<Guid>;
public sealed record CreateWorkflowRequestCommand(Guid VersionId, string Subject, string? SourceType, string? SourceId) : ICommand<Guid>;
public sealed record PurchaseValues(string Subject, decimal Amount, string Currency, DateOnly Due);
public sealed record ActOnWorkflowCommand(Guid Id, int ExpectedRevision, string Action, string? Comment, Guid? DelegationId, PurchaseValues? Correction = null) : ICommand<Guid>;
public sealed record GrantWorkflowDelegationCommand(Guid UnitId, Guid DelegateId, string Permission,
    DateTimeOffset StartsAt, DateTimeOffset EndsAt) : ICommand<Guid>;
public sealed record RevokeWorkflowDelegationCommand(Guid Id) : ICommand<Guid>;
public sealed record AttachWorkflowFileCommand(Guid Id, Guid FileId) : ICommand<Guid>;
public sealed record ListWorkflowDefinitionsQuery : IQuery<IReadOnlyList<DefinitionVersionDto>>;
public sealed record ListMyWorkflowRequestsQuery : IQuery<IReadOnlyList<WorkflowRequestDto>>;
public sealed record ListWorkflowTasksQuery(int Page = 1, string Sort = "due") : IQuery<IReadOnlyList<WorkflowRequestDto>>;
public sealed record GetWorkflowRequestQuery(Guid Id) : IQuery<WorkflowDetailsDto>;
public sealed record ListWorkflowDelegationsQuery : IQuery<IReadOnlyList<WorkflowDelegationDto>>;
