using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Features.v1.ListWorkflowTasks;

public sealed class ListWorkflowTasksQueryHandler(WorkflowsDbContext db, WorkflowAccess access, TimeProvider clock) : IQueryHandler<ListWorkflowTasksQuery, IReadOnlyList<WorkflowRequestDto>>
{
    public async ValueTask<IReadOnlyList<WorkflowRequestDto>> Handle(ListWorkflowTasksQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        _ = access.Tenant;
        var result = new List<WorkflowRequestDto>();
        if (query.Page is < 1 or > 10000) throw WorkflowWriter.Conflict();
        int skip = (query.Page - 1) * 25;
        // Skip unrelated frozen assignments before doing live identity and authority checks.
        // A matching seat only admits a candidate to ResolveAsync, never directly to the result.
        var actor = access.Actor;
        var now = clock.GetUtcNow();
        var possible = (await db.Delegations.AsNoTracking().Where(g => g.DelegateId == actor &&
            g.Permission == Contracts.WorkflowPermissions.Approve && g.RevokedAt == null &&
            g.StartsAt <= now && g.EndsAt > now).Select(g => g.GrantorId)
            .ToListAsync(cancellationToken).ConfigureAwait(false)).ToHashSet();
        possible.Add(actor);
        var candidates = from request in db.Requests.AsNoTracking()
            join path in db.Definitions.AsNoTracking() on request.VersionId equals path.Id
            join purchase in db.Purchases.AsNoTracking() on request.Id equals purchase.RequestId into purchases
            from purchase in purchases.DefaultIfEmpty()
            where request.Status == "Pending"
            select new { request, path, Due = (DateOnly?)purchase.Due };
        // Use the most recent submission revision, not draft creation or later reminders.
        // Keep the deadline query independent of the decision history.
        var dated = candidates.Select(x => new
        {
            Row = x,
            Submitted = db.Decisions.Where(d => d.TenantId == x.request.TenantId &&
                    d.RequestId == x.request.Id && d.Action == "Submit")
                .OrderByDescending(d => d.Revision).Select(d => (DateTimeOffset?)d.At).FirstOrDefault()
        });
        var pending = query.Sort switch
        {
            "due" => candidates.OrderBy(x => x.Due).ThenBy(x => x.request.Id),
            "oldest" => dated.OrderBy(x => x.Submitted == null).ThenBy(x => x.Submitted)
                .ThenBy(x => x.Row.request.Id).Select(x => x.Row),
            "newest" => dated.OrderBy(x => x.Submitted == null).ThenByDescending(x => x.Submitted)
                .ThenBy(x => x.Row.request.Id).Select(x => x.Row),
            _ => throw WorkflowWriter.Conflict()
        };
        int offset = 0;
        while (result.Count < 25)
        {
            var batch = await pending.Skip(offset).Take(100).ToListAsync(cancellationToken).ConfigureAwait(false);
            foreach (var row in batch)
            {
                var version = WorkflowProjection.Definition(row.path);
                var step = version.Steps[row.request.Step];
                if (step.AssigneeKind == "User"
                    ? !possible.Contains(step.TargetId) && !(step.CoReviewerId is Guid co && possible.Contains(co))
                    : step.Reviewers is null || !possible.Overlaps(step.Reviewers)) continue;
                if (await access.ResolveAsync(actor, row.request, version, null, cancellationToken)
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
