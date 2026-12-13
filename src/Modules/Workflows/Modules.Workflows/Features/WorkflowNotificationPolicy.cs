using GhaylFlow.Framework.Core.Exceptions;
using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Modules.Organizations.Contracts;
using GhaylFlow.Modules.Workflows.Contracts.Events;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Data;
using GhaylFlow.Modules.Workflows.Domain;
using Microsoft.EntityFrameworkCore;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;

namespace GhaylFlow.Modules.Workflows.Features;

public sealed class WorkflowNotificationPolicy(WorkflowsDbContext db, IOrganizationDuty duty,
    IUserProfileService profiles, IUserRoleService roles, TimeProvider clock) : IWorkflowNotificationPolicy
{
    public async Task<bool> CanDeliverAsync(WorkflowNotificationEvent notice, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notice);
        var ct = cancellationToken;
        if (notice.TenantId is null || db.TenantInfo?.Id != notice.TenantId) return false;
        var row = await (from request in db.Requests.AsNoTracking()
            join path in db.Definitions.AsNoTracking() on request.VersionId equals path.Id
            where request.Id == notice.RequestId && request.TenantId == notice.TenantId && path.TenantId == notice.TenantId
            select new { request, path }).SingleOrDefaultAsync(ct).ConfigureAwait(false);
        if (row is null) return false;
        var r = row.request;
        var user = notice.RecipientId;
        bool deadline = notice.Action is "Remind" or "Escalate";
        if (!deadline && user == r.RequesterId && r.Revision == notice.Revision)
            return await EligibleAsync(r, user, P.Request, false, ct).ConfigureAwait(false);
        if (r.Status != "Pending" || r.Revision < notice.Revision) return false;
        bool automatic = false;
        if (deadline)
        {
            // A return and resubmission may re-enter the same numbered stage.
            var decision = await db.Decisions.AsNoTracking().SingleOrDefaultAsync(d => d.RequestId == r.Id &&
                d.Step == r.Step && d.Revision == notice.Revision && d.Action == notice.Action, ct).ConfigureAwait(false);
            if (decision is null ||
                await db.Decisions.AnyAsync(d => d.RequestId == r.Id && d.Revision > notice.Revision &&
                    (d.Action == "Queue" || d.Action == "Escalate"), ct).ConfigureAwait(false)) return false;
            automatic = decision.ActorId == Guid.Empty;
        }
        else if (r.Revision != notice.Revision) return false;

        var step = WorkflowProjection.Definition(row.path).Steps[r.Step];
        if (notice.Action == "Escalate")
            return step.EscalationId == user && user != r.RequesterId &&
                await EligibleAsync(r, user, P.Approve, automatic, ct).ConfigureAwait(false);
        if (user == r.RequesterId)
            return await EligibleAsync(r, user, P.Request, automatic, ct).ConfigureAwait(false);
        var now = clock.GetUtcNow();
        if (r.ClaimedBy.HasValue && r.ClaimUntil > now && r.ClaimedBy != user) return false;
        if (automatic && step.AssigneeKind != "User" && (r.ClaimedBy != user || !(r.ClaimUntil > now))) return false;
        return await ReviewerAsync(r, step, user, now, automatic, ct).ConfigureAwait(false);
    }

    internal async Task<bool> EligibleAsync(WorkflowRequest r, Guid user, string permission, bool member, CancellationToken ct)
    {
        if (!await ActiveAsync(user, ct).ConfigureAwait(false)) return false;
        return member
            ? await duty.IsEligibleAsync(r.TenantId, user, r.UnitId, permission, ct).ConfigureAwait(false)
            : await duty.HasActiveScopeAsync(r.TenantId, user, r.UnitId, permission, ct).ConfigureAwait(false);
    }

    private async Task<bool> ActiveAsync(Guid user, CancellationToken ct)
    {
        try
        {
            return (await profiles.GetAsync(user.ToString(), ct).ConfigureAwait(false)).IsActive;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }

    internal async Task<bool> ReviewerAsync(WorkflowRequest r, ApprovalStep step, Guid user,
        DateTimeOffset now, bool deadline, CancellationToken ct)
    {
        if (user == r.RequesterId || user == r.FirstApproval || user == r.FirstActor) return false;
        var claim = r.ClaimedBy == user && r.ClaimUntil > now
            ? await db.Decisions.AsNoTracking().Where(d => d.RequestId == r.Id && d.Action == "Claim")
                .OrderByDescending(d => d.Revision).FirstOrDefaultAsync(ct).ConfigureAwait(false)
            : null;
        if (claim?.DelegationId is null && await AssignedAsync(user).ConfigureAwait(false)) return true;
        if (claim is { DelegationId: null } || (step.CoReviewerId.HasValue &&
            (user == step.TargetId || user == step.CoReviewerId)) || !await ActiveAsync(user, ct).ConfigureAwait(false))
            return false;
        var grantId = claim?.DelegationId;
        var grantors = await db.Delegations.AsNoTracking().Where(g => g.UnitId == r.UnitId &&
            g.DelegateId == user && g.Permission == P.Approve && g.RevokedAt == null && g.StartsAt <= now &&
            g.EndsAt > now && (grantId == null || g.Id == grantId)).Select(g => g.GrantorId).ToListAsync(ct).ConfigureAwait(false);
        foreach (var grantor in grantors)
            if (grantor != r.RequesterId && grantor != r.FirstApproval &&
                await AssignedAsync(grantor).ConfigureAwait(false) &&
                await EligibleAsync(r, grantor, P.Delegate, false, ct).ConfigureAwait(false)) return true;
        return false;

        async Task<bool> AssignedAsync(Guid actor)
        {
            if (step.AssigneeKind == "User")
            {
                if (actor != step.TargetId && actor != step.CoReviewerId) return false;
            }
            else
            {
                if (step.Reviewers?.Contains(actor) != true) return false;
                if (step.AssigneeKind == "Role" && !(await roles.GetUserRolesAsync(actor.ToString(), ct)
                    .ConfigureAwait(false)).Any(role => role.Enabled && role.RoleId == step.TargetId.ToString())) return false;
                if (step.AssigneeKind == "Unit" && step.TargetId != r.UnitId) return false;
            }
            return await EligibleAsync(r, actor, P.Approve, deadline || step.AssigneeKind == "Unit", ct).ConfigureAwait(false);
        }
    }
}
