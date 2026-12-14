using System.Net;
using GhaylFlow.Framework.Core.Exceptions;
using GhaylFlow.Framework.Eventing.Abstractions;
using GhaylFlow.Modules.Workflows.Contracts.Events;
using GhaylFlow.Modules.Workflows.Data;
using GhaylFlow.Modules.Workflows.Domain;
using GhaylFlow.Modules.Workflows.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace GhaylFlow.Modules.Workflows.Features;

public sealed class WorkflowWriter(WorkflowsDbContext db, WorkflowAccess access, TimeProvider clock,
    IOutboxWriter outbox, IConfiguration configuration)
{
    internal WorkflowsDbContext Db => db;
    internal WorkflowAccess Access => access;
    internal DateTimeOffset Now => clock.GetUtcNow();
    internal static CustomException Conflict() => new CustomException("The workflow action conflicts with the current state.",
        (IEnumerable<string>?)null, HttpStatusCode.Conflict).Localized<WorkflowsResources>("Workflow.Conflict");
    internal static CustomException Missing() => new CustomException("Workflow record unavailable.",
        (IEnumerable<string>?)null, HttpStatusCode.NotFound).Localized<WorkflowsResources>("Workflow.Missing");

    internal async ValueTask<Guid> WriteAsync(Func<Task<Guid>> change, CancellationToken ct)
    {
        string tenant = access.Tenant;
        await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        // The Organizations writer takes this same lock before moving a unit or changing a scope grant.
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({tenant}, 4104))", ct).ConfigureAwait(false);
        Guid result = await change().ConfigureAwait(false);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
        return result;
    }

    internal void Record(WorkflowRequest request, string action, string status, string? comment = null,
        WorkflowAccess.Authority? authority = null, string? priorPurchase = null)
    {
        request.Status = status;
        request.Revision++;
        db.Decisions.Add(new WorkflowDecision
        {
            TenantId = access.Tenant, RequestId = request.Id, Revision = request.Revision, Step = request.Step,
            PriorPurchase = priorPurchase, Action = action, Status = status, At = Now, ActorId = access.Actor, GrantorId = authority?.Grantor,
            DelegationId = authority?.Delegation, Comment = comment?.Trim()
        });
    }

    internal async Task NotifyAsync(WorkflowRequest request, WorkflowDefinition version, string action, CancellationToken ct)
    {
        if (request.SourceType == "GhaylFlow" && action is "Approve" or "Reject" &&
            FlowCallback.Read(configuration)?.Create(access.Tenant, request.UnitId, request.Id,
                request.Revision, request.Status, Now.UtcDateTime) is { } completed)
            await outbox.AddAsync(completed, ct).ConfigureAwait(false);
        var recipients = new HashSet<Guid>();
        if (action != "Escalate") recipients.Add(request.RequesterId);
        if (request.Status == "Pending")
        {
            var path = WorkflowProjection.Definition(version);
            var step = path.Steps[request.Step];
            if (action == "Escalate")
            {
                if (step.EscalationId is Guid supervisor) recipients.Add(supervisor);
            }
            else
            {
                var now = Now;
                var seats = step.AssigneeKind == "User"
                    ? new[] { step.TargetId, step.CoReviewerId }.OfType<Guid>().ToArray()
                    : step.Reviewers?.ToArray() ?? [];
                var delegates = await db.Delegations.AsNoTracking().Where(d => d.UnitId == request.UnitId &&
                    seats.Contains(d.GrantorId) && d.RevokedAt == null && d.StartsAt <= now && d.EndsAt > now)
                    .Select(d => d.DelegateId).Distinct().ToListAsync(ct).ConfigureAwait(false);
                foreach (Guid user in seats.Concat(delegates).Distinct())
                    if (await access.ResolveAsync(user, request, path, null, ct).ConfigureAwait(false) is not null)
                        recipients.Add(user);
            }
        }

        foreach (Guid recipient in recipients)
            await outbox.AddAsync(new WorkflowNotificationEvent(Guid.CreateVersion7(), Now.UtcDateTime, access.Tenant,
                request.Id.ToString(), "Workflows", request.Id, recipient, action, request.Revision), ct).ConfigureAwait(false);
    }
}
