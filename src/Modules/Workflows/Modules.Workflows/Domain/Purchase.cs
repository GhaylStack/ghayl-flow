using GhaylFlow.Framework.Core.Domain;

namespace GhaylFlow.Modules.Workflows.Domain;

public sealed class Purchase : AggregateRoot<Guid>, IAuditableEntity
{
    public Purchase() => Id = Guid.CreateVersion7();

    public string TenantId { get; internal set; } = default!;
    public Guid RequestId { get; internal set; }
    public Guid SubmissionKey { get; internal set; }
    public Guid RequesterId { get; internal set; }
    public decimal Amount { get; internal set; }
    public string Currency { get; internal set; } = default!;
    public DateOnly Due { get; internal set; }
    public DateTimeOffset CreatedOnUtc { get; internal set; }
    public string? CreatedBy { get; internal set; }
    public DateTimeOffset? LastModifiedOnUtc { get; internal set; }
    public string? LastModifiedBy { get; internal set; }
}
