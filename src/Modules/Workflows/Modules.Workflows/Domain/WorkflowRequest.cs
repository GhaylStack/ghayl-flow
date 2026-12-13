using GhaylFlow.Framework.Core.Domain;

namespace GhaylFlow.Modules.Workflows.Domain;

public sealed class WorkflowRequest : AggregateRoot<Guid>, IAuditableEntity
{
    public WorkflowRequest() => Id = Guid.CreateVersion7();

    public string TenantId { get; internal set; } = default!;
    public Guid VersionId { get; internal set; }
    public Guid UnitId { get; internal set; }
    public Guid RequesterId { get; internal set; }
    public string Subject { get; internal set; } = default!;
    public string? SourceType { get; internal set; }
    public string? SourceId { get; internal set; }
    public string Status { get; internal set; } = default!;
    public int Step { get; internal set; }
    public Guid? ClaimedBy { get; internal set; }
    public DateTimeOffset? ClaimUntil { get; internal set; }
    public Guid? FirstApproval { get; internal set; }
    public Guid? FirstActor { get; internal set; }
    public DateTimeOffset? NextNoticeAt { get; internal set; }
    public int Revision { get; internal set; }
    public DateTimeOffset CreatedOnUtc { get; internal set; }
    public string? CreatedBy { get; internal set; }
    public DateTimeOffset? LastModifiedOnUtc { get; internal set; }
    public string? LastModifiedBy { get; internal set; }
}
