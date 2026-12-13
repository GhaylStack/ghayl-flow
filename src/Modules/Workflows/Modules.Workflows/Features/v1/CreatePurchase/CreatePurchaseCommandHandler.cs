using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;

namespace GhaylFlow.Modules.Workflows.Features.v1.CreatePurchase;

public sealed class CreatePurchaseCommandHandler(WorkflowWriter writer) : ICommandHandler<CreatePurchaseCommand, Guid>
{
    public ValueTask<Guid> Handle(CreatePurchaseCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var ct = cancellationToken;
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            string tenant = writer.Access.Tenant;
            var actor = writer.Access.Actor;
            var path = await db.Definitions.SingleOrDefaultAsync(d => d.TenantId == tenant &&
                d.Id == command.VersionId, ct).ConfigureAwait(false) ?? throw WorkflowWriter.Missing();
            await writer.Access.RequireAsync(path.UnitId, P.Request, ct).ConfigureAwait(false);
            var previous = await db.Purchases.AsNoTracking().SingleOrDefaultAsync(x => x.TenantId == tenant &&
                x.RequesterId == actor && x.SubmissionKey == command.SubmissionKey, ct).ConfigureAwait(false);
            if (previous is not null)
            {
                var existing = await db.Requests.AsNoTracking().SingleAsync(r => r.TenantId == tenant &&
                    r.Id == previous.RequestId, ct).ConfigureAwait(false);
                if (existing.VersionId != path.Id || existing.RequesterId != actor || existing.Subject != command.Subject.Trim() ||
                    previous.Amount != command.Amount ||
                    previous.Currency != command.Currency ||
                    previous.Due != command.Due)
                    throw WorkflowWriter.Conflict();
                return existing.Id;
            }
            if (!path.Active) throw WorkflowWriter.Conflict();
            if (!path.PreventSelfApproval) throw WorkflowWriter.Conflict();
            var request = new WorkflowRequest
            {
                TenantId = tenant, UnitId = path.UnitId, RequesterId = actor, VersionId = path.Id,
                Subject = command.Subject.Trim(), SourceType = "GhaylFlow"
            };
            var record = new Purchase
            {
                TenantId = tenant, RequestId = request.Id, RequesterId = actor, SubmissionKey = command.SubmissionKey,
                Amount = command.Amount,
                Currency = command.Currency,
                Due = command.Due
            };
            request.SourceId = record.Id.ToString();
            db.Requests.Add(request);
            db.Purchases.Add(record);
            writer.Record(request, "Create", "Draft");
            return request.Id;
        }, cancellationToken);
    }
}
