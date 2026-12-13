using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Features.v1.ListWorkflowTasks;

public sealed class ListWorkflowTasksQueryHandler(WorkflowsDbContext db, WorkflowAccess access) : IQueryHandler<ListWorkflowTasksQuery, IReadOnlyList<WorkflowRequestDto>>
{
    public async ValueTask<IReadOnlyList<WorkflowRequestDto>> Handle(ListWorkflowTasksQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        _ = access.Tenant;
        var result = new List<WorkflowRequestDto>();
        if (query.Page is < 1 or > 10000) throw WorkflowWriter.Conflict();
        int skip = (query.Page - 1) * 25;
        var pending = from request in db.Requests.AsNoTracking()
            join path in db.Definitions.AsNoTracking() on request.VersionId equals path.Id
            join purchase in db.Purchases.AsNoTracking() on request.Id equals purchase.RequestId into purchases
            from purchase in purchases.DefaultIfEmpty()
            where request.Status == "Pending"
            orderby purchase.Due, request.Id
            select new { request, path, Due = (DateOnly?)purchase.Due };
        int offset = 0;
        while (result.Count < 25)
        {
            var batch = await pending.Skip(offset).Take(100).ToListAsync(cancellationToken).ConfigureAwait(false);
            foreach (var row in batch)
            {
                var version = WorkflowProjection.Definition(row.path);
                if (await access.ResolveAsync(access.Actor, row.request, version, null, cancellationToken)
                    .ConfigureAwait(false) is null) continue;
                if (skip > 0) { skip--; continue; }
                result.Add((await access.ProjectAsync(row.request, cancellationToken, version).ConfigureAwait(false)) with { Due = row.Due });
                if (result.Count == 25) break;
            }
            if (batch.Count < 100) break;
            offset += batch.Count;
        }
        return result;
    }
}
