using GhaylFlow.Framework.Shared.Persistence;
using GhaylFlow.Modules.Tickets.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Tickets.Contracts.v1.Tickets;

public sealed record ListTrashedTicketsQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<TicketDto>>;
