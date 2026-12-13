using GhaylFlow.Framework.Eventing.Abstractions;

namespace GhaylFlow.Modules.Tickets.Contracts.Events;

public sealed record TicketSlaBreachedEvent(Guid Id, DateTime OccurredOnUtc, string? TenantId,
    string CorrelationId, string Source, Guid TicketId, Guid RecipientId, string Target, DateTime DueAtUtc) : IIntegrationEvent;
