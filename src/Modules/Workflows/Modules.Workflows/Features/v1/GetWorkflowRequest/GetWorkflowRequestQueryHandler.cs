using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Data;
using GhaylFlow.Framework.Eventing.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Features.v1.GetWorkflowRequest;

public sealed class GetWorkflowRequestQueryHandler(WorkflowsDbContext db, WorkflowAccess access, EventingDbContext events) : IQueryHandler<GetWorkflowRequestQuery, WorkflowDetailsDto>
{
    public async ValueTask<WorkflowDetailsDto> Handle(GetWorkflowRequestQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        _ = access.Tenant;
        var request = await db.Requests.AsNoTracking().SingleOrDefaultAsync(r => r.Id == query.Id, cancellationToken).ConfigureAwait(false);
        if (request is null || !await access.CanReadAsync(request, cancellationToken).ConfigureAwait(false)) throw WorkflowWriter.Missing();
        var version = WorkflowProjection.Definition(await db.Definitions.AsNoTracking().SingleAsync(d => d.Id == request.VersionId, cancellationToken).ConfigureAwait(false));
        var history = await db.Decisions.AsNoTracking().Where(d => d.RequestId == request.Id).OrderBy(d => d.Revision)
            .Select(d => new WorkflowDecisionDto(d.Revision, d.Action, d.Status, d.Step, d.ActorId, d.GrantorId, d.DelegationId, d.Comment, d.At, d.PriorPurchase))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var files = await db.Attachments.Where(a => a.RequestId == request.Id).OrderBy(a => a.Id).Select(a => a.FileId).ToListAsync(cancellationToken).ConfigureAwait(false);
        int[]? route = null;
        CallbackStatusDto? callback = null;
        if (request.SourceType == "GhaylFlow")
        {
            var purchase = await db.Purchases.AsNoTracking().SingleAsync(p => p.RequestId == request.Id, cancellationToken).ConfigureAwait(false);
            route = PurchaseRouting.Select(version.Steps, purchase.Amount, purchase.Currency);
            var correlation = FlowCallback.Correlation(request.Id);
            callback = await events.OutboxMessages.AsNoTracking()
                .Where(m => m.TenantId == request.TenantId && m.CorrelationId == correlation)
                .Select(m => new CallbackStatusDto(m.IsDead ? "Failed" : m.ProcessedOnUtc.HasValue ? "Delivered" :
                    m.RetryCount > 0 ? "Retry" : "Queued", m.RetryCount, m.NextRetryAt))
                .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        }
        return new WorkflowDetailsDto(await access.ProjectAsync(request, cancellationToken, version).ConfigureAwait(false), version, history, files,
            await access.ResolveAsync(access.Actor, request, version, null, cancellationToken).ConfigureAwait(false) is not null,
            await access.OwnerAsync(request, cancellationToken).ConfigureAwait(false), route, callback);
    }
}
