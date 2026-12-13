using GhaylFlow.Framework.Core.Exceptions;
using GhaylFlow.Framework.Eventing.Abstractions;
using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Modules.Organizations.Contracts;
using GhaylFlow.Modules.Workflows.Contracts;
using GhaylFlow.Modules.Workflows.Contracts.Events;
using GhaylFlow.Modules.Workflows.Data;
using GhaylFlow.Modules.Workflows.Domain;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Features;

public sealed class FlowDeadlineScanner(WorkflowsDbContext db, IOrganizationDuty duty, IUserProfileService users,
    TimeProvider clock, IOutboxWriter outbox)
{
    public async Task<int> ScanAsync(CancellationToken ct = default)
    {
        string tenant = db.TenantInfo?.Id ?? throw new ForbiddenException();
        await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({tenant}, 4104))", ct).ConfigureAwait(false);
        var now = clock.GetUtcNow();
        var rows = await (from r in db.Requests
            join p in db.Purchases on r.Id equals p.RequestId
            join d in db.Definitions on r.VersionId equals d.Id
            where r.TenantId == tenant && p.TenantId == tenant && d.TenantId == tenant &&
                r.Status == "Pending" && r.NextNoticeAt <= now
            orderby r.NextNoticeAt, r.Id
            select new { Request = r, p.Due, Definition = d }).Take(50).ToListAsync(ct).ConfigureAwait(false);
        int sent = 0;
        foreach (var row in rows)
        {
            var r = row.Request;
            var step = WorkflowProjection.Definition(row.Definition).Steps[r.Step];
            var queued = await db.Decisions.Where(d => d.RequestId == r.Id && d.Action == "Queue")
                .MaxAsync(d => d.Revision, ct).ConfigureAwait(false);
            var prior = await db.Decisions.Where(d => d.RequestId == r.Id && d.Step == r.Step && d.Revision > queued &&
                (d.Action == "Remind" || d.Action == "Escalate")).Select(d => d.Action).ToListAsync(ct).ConfigureAwait(false);
            bool escalate = prior.Contains("Remind");
            r.NextNoticeAt = null;
            if (prior.Contains("Escalate") || (escalate && step.EscalationId is null)) continue;
            if (escalate && FlowDeadlines.Today(now, step) <= row.Due)
            {
                r.NextNoticeAt = FlowDeadlines.Start(row.Due.AddDays(1), step);
                continue;
            }

            var recipients = new HashSet<Guid>();
            if (escalate)
            {
                if (step.EscalationId is Guid supervisor && supervisor != r.RequesterId &&
                    await EligibleAsync(supervisor, r, ct).ConfigureAwait(false)) recipients.Add(supervisor);
            }
            else
            {
                if (await duty.IsEligibleAsync(tenant, r.RequesterId, r.UnitId, WorkflowPermissions.Request, ct).ConfigureAwait(false))
                    recipients.Add(r.RequesterId);
                if (step.AssigneeKind == "User")
                {
                    foreach (var id in new[] { step.TargetId, step.CoReviewerId }.OfType<Guid>())
                        if (id != r.RequesterId && id != r.FirstApproval && await EligibleAsync(id, r, ct).ConfigureAwait(false))
                            recipients.Add(id);
                }
                else if (r.ClaimedBy is Guid owner && r.ClaimUntil > now && await EligibleAsync(owner, r, ct).ConfigureAwait(false))
                    recipients.Add(owner);
                if (step.EscalationId.HasValue) r.NextNoticeAt = FlowDeadlines.Start(row.Due.AddDays(1), step);
            }
            if (recipients.Count == 0)
            {
                r.NextNoticeAt = now.AddMinutes(15);
                // A missing reviewer must not prevent escalation to an eligible supervisor.
                if (!escalate && FlowDeadlines.Today(now, step) > row.Due &&
                    step.EscalationId is Guid fallback && fallback != r.RequesterId &&
                    await EligibleAsync(fallback, r, ct).ConfigureAwait(false))
                {
                    recipients.Add(fallback);
                    escalate = true;
                    r.NextNoticeAt = null;
                }
                if (recipients.Count == 0) continue;
            }
            var action = escalate ? "Escalate" : "Remind";
            db.Decisions.Add(new WorkflowDecision
            {
                TenantId = tenant, RequestId = r.Id, Revision = ++r.Revision, Step = r.Step,
                Action = action, Status = r.Status, ActorId = Guid.Empty, At = now
            });
            foreach (var id in recipients)
                await outbox.AddAsync(new WorkflowNotificationEvent(Guid.CreateVersion7(), now.UtcDateTime,
                    tenant, r.Id.ToString(), "Workflows", r.Id, id, action, r.Revision), ct).ConfigureAwait(false);
            sent++;
        }
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
        db.ChangeTracker.Clear();
        return sent;
    }

    private async Task<bool> EligibleAsync(Guid user, WorkflowRequest request, CancellationToken ct)
    {
        try
        {
            return await duty.IsEligibleAsync(request.TenantId, user, request.UnitId, WorkflowPermissions.Approve, ct)
                .ConfigureAwait(false) && (await users.GetAsync(user.ToString(), ct).ConfigureAwait(false)).IsActive;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }
}
