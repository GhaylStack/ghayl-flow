using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Features.v1.CreatePurchase;

public sealed class ListPurchasesQueryHandler(WorkflowsDbContext db, WorkflowAccess access)
    : IQueryHandler<ListPurchasesQuery, IReadOnlyList<PurchaseDto>>
{
    public async ValueTask<IReadOnlyList<PurchaseDto>> Handle(ListPurchasesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        string tenant = access.Tenant;
        var rows = from record in db.Purchases.AsNoTracking()
                   join request in db.Requests.AsNoTracking() on record.RequestId equals request.Id
                   where record.TenantId == tenant && request.TenantId == tenant
                   select new { Record = record, Request = request };
        if (query.RequestId is Guid id)
            rows = rows.Where(x => x.Request.Id == id);
        else
            rows = rows.Where(x => x.Request.RequesterId == access.Actor);

        var result = new List<PurchaseDto>();
        foreach (var row in await rows.OrderByDescending(x => x.Request.Id).Take(100)
            .ToListAsync(cancellationToken).ConfigureAwait(false))
        {
            if (!await access.CanReadAsync(row.Request, cancellationToken).ConfigureAwait(false)) continue;
            result.Add(new PurchaseDto(row.Record.Id, await access.ProjectAsync(row.Request, cancellationToken).ConfigureAwait(false),
                row.Record.Amount, row.Record.Currency, row.Record.Due));
        }
        if (query.RequestId.HasValue && result.Count == 0) throw WorkflowWriter.Missing();
        return result;
    }
}
