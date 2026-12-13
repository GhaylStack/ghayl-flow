using GhaylFlow.Framework.Core.Exceptions;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Features.v1.RevokeWorkflowDelegation;

public sealed class RevokeWorkflowDelegationCommandHandler(WorkflowWriter writer) : ICommandHandler<RevokeWorkflowDelegationCommand, Guid>
{
    public ValueTask<Guid> Handle(RevokeWorkflowDelegationCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            var grant = await db.Delegations.SingleOrDefaultAsync(d => d.Id == command.Id, cancellationToken).ConfigureAwait(false)
                ?? throw WorkflowWriter.Missing();
            await writer.Access.RequireAsync(grant.UnitId, P.Delegate, cancellationToken).ConfigureAwait(false);
            if (grant.GrantorId != writer.Access.Actor) throw new ForbiddenException();
            if (grant.RevokedAt.HasValue) return grant.Id;
            var now = writer.Now;
            grant.RevokedAt = now;
            var claims = await db.Requests.Where(r => r.UnitId == grant.UnitId && r.Status == "Pending" &&
                r.ClaimedBy == grant.DelegateId && r.ClaimUntil > now &&
                db.Decisions.Where(d => d.RequestId == r.Id && d.Action == "Claim")
                    .OrderByDescending(d => d.Revision).Select(d => d.DelegationId).FirstOrDefault() == grant.Id)
                .ToListAsync(cancellationToken).ConfigureAwait(false);
            foreach (var request in claims)
            {
                request.ClaimedBy = null;
                request.ClaimUntil = null;
                writer.Record(request, "Release", "Pending", authority: new WorkflowAccess.Authority(grant.GrantorId, grant.Id));
                var version = await db.Definitions.SingleAsync(d => d.Id == request.VersionId, cancellationToken).ConfigureAwait(false);
                await writer.NotifyAsync(request, version, "Release", cancellationToken).ConfigureAwait(false);
            }
            return grant.Id;
        }, cancellationToken);
    }
}
