using GhaylFlow.Framework.Eventing.Abstractions;

namespace GhaylFlow.Modules.Workflows.Contracts.Events;

public sealed record FlowCompletedEvent(Guid Id, DateTime OccurredOnUtc, string? TenantId, string CorrelationId,
    string Source, Guid UnitId, Guid RequestId, int Revision, string Outcome, string Destination) : IIntegrationEvent;
