using GhaylFlow.Framework.Core.Context;
using GhaylFlow.Framework.Core.Exceptions;
using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Modules.Organizations.Contracts;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Data;
using GhaylFlow.Modules.Workflows.Domain;
using Microsoft.EntityFrameworkCore;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;

namespace GhaylFlow.Modules.Workflows.Features;

public sealed class WorkflowAccess(WorkflowsDbContext db, ICurrentUser caller, IOrganizationParticipants organizations,
    IUserProfileService profiles, IUserRoleService roles, TimeProvider clock)
{
    internal Guid Actor => caller.GetUserId();
    internal string Tenant => caller.IsAuthenticated() && db.TenantInfo?.Id is { } id && caller.GetTenant() == id
        ? id : throw new ForbiddenException();

    internal async Task<bool> ActiveUserAsync(Guid id, CancellationToken ct)
    {
        _ = Tenant;
        try
        {
            var profile = await profiles.GetAsync(id.ToString(), ct).ConfigureAwait(false);
            return profile.IsActive;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }

    internal async Task<bool> HasAsync(Guid user, Guid unit, string permission, CancellationToken ct) =>
        await ActiveUserAsync(user, ct).ConfigureAwait(false) &&
        await organizations.IsActiveUnitAsync(unit, ct).ConfigureAwait(false) &&
        await organizations.HasScopeAsync(user, unit, permission, ct).ConfigureAwait(false);

    internal async Task RequireAsync(Guid unit, string permission, CancellationToken ct)
    {
        if (!await HasAsync(Actor, unit, permission, ct).ConfigureAwait(false))
            throw new ForbiddenException();
    }

    internal async Task<Guid[]> FreezeAsync(ApprovalStep step, Guid unit, CancellationToken ct)
    {
        var candidates = await profiles.GetListAsync(ct).ConfigureAwait(false);
        var reviewers = new List<Guid>();
        foreach (var profile in candidates)
        {
            if (profile.IsActive && Guid.TryParse(profile.Id, out var user) &&
                await MatchesAsync(user, step, ct).ConfigureAwait(false) &&
                await HasAsync(user, unit, P.Approve, ct).ConfigureAwait(false))
                reviewers.Add(user);
        }
        return reviewers.ToArray();
    }

    internal async Task RequireStaffAsync(DefinitionVersionDto path, Guid? requester, CancellationToken ct)
    {
        foreach (var step in path.Steps)
        {
            if (step.EscalationId is Guid supervisor && (supervisor == requester ||
                !await HasAsync(supervisor, path.UnitId, P.Approve, ct).ConfigureAwait(false)))
                throw WorkflowWriter.Conflict();
            if (step.AssigneeKind == "User")
            {
                foreach (var user in new[] { step.TargetId, step.CoReviewerId }.OfType<Guid>())
                    if (user == requester || !await HasAsync(user, path.UnitId, P.Approve, ct).ConfigureAwait(false))
                        throw WorkflowWriter.Conflict();
                continue;
            }

            bool staffed = false;
            foreach (var user in step.Reviewers ?? [])
            {
                if (user == requester || !await MatchesAsync(user, step, ct).ConfigureAwait(false) ||
                    !await HasAsync(user, path.UnitId, P.Approve, ct).ConfigureAwait(false)) continue;
                staffed = true;
                break;
            }
            if (!staffed) throw WorkflowWriter.Conflict();
        }
    }

    private async Task<bool> AssignedAsync(Guid user, ApprovalStep step, CancellationToken ct) =>
        (step.AssigneeKind == "User" || step.Reviewers?.Contains(user) == true) &&
        await MatchesAsync(user, step, ct).ConfigureAwait(false);

    private async Task<bool> MatchesAsync(Guid user, ApprovalStep step, CancellationToken ct) =>
        step.AssigneeKind switch
        {
            "User" => step.TargetId == user || step.CoReviewerId == user,
            "Unit" => await organizations.IsActiveMemberAsync(user, step.TargetId, ct).ConfigureAwait(false),
            "Role" => (await roles.GetUserRolesAsync(user.ToString(), ct).ConfigureAwait(false))
                .Any(r => r.Enabled && r.RoleId == step.TargetId.ToString()),
            _ => false
        };

    // A null result means ineligible. A direct assignment has no delegation or grantor.
    internal async Task<Authority?> ResolveAsync(Guid user, WorkflowRequest request, DefinitionVersionDto path,
        Guid? delegationId, CancellationToken ct)
    {
        var candidate = await CandidateAsync(user, request, path, delegationId, ct).ConfigureAwait(false);
        if (candidate is null || request.ClaimedBy == user) return candidate;
        return await HeldAsync(request, path, ct).ConfigureAwait(false) ? null : candidate;
    }

    // Membership, role and scope can end before the lease expires.
    internal async Task<bool> HeldAsync(WorkflowRequest request, DefinitionVersionDto path, CancellationToken ct) =>
        request.ClaimedBy is Guid holder && request.ClaimUntil > clock.GetUtcNow() &&
        await CandidateAsync(holder, request, path, null, ct).ConfigureAwait(false) is not null;

    internal async Task<WorkflowRequestDto> ProjectAsync(WorkflowRequest request, CancellationToken ct,
        DefinitionVersionDto? path = null)
    {
        var dto = WorkflowProjection.Request(request);
        if (request.ClaimedBy is null) return dto;
        path ??= WorkflowProjection.Definition(await db.Definitions.AsNoTracking()
            .SingleAsync(d => d.Id == request.VersionId, ct).ConfigureAwait(false));
        return await HeldAsync(request, path, ct).ConfigureAwait(false)
            ? dto : dto with { ClaimedBy = null, ClaimUntil = null };
    }

    private async Task<Authority?> CandidateAsync(Guid user, WorkflowRequest request, DefinitionVersionDto path,
        Guid? delegationId, CancellationToken ct)
    {
        if (request.FirstActor == user || request.FirstApproval == user ||
            request.Status != "Pending" || (path.PreventSelfApproval && user == request.RequesterId) ||
            !await ActiveUserAsync(user, ct).ConfigureAwait(false))
            return null;
        var step = path.Steps[request.Step];
        if (delegationId is null && await organizations.HasScopeAsync(user, request.UnitId, P.Approve, ct).ConfigureAwait(false) &&
            await organizations.IsActiveUnitAsync(request.UnitId, ct).ConfigureAwait(false) &&
            await AssignedAsync(user, step, ct).ConfigureAwait(false))
            return new Authority(null, null);
        // A named participant cannot use the other seat's delegation in a two-person review.
        if (step.CoReviewerId.HasValue && (step.TargetId == user || step.CoReviewerId == user)) return null;
        var now = clock.GetUtcNow();
        var grants = await db.Delegations.AsNoTracking().Where(d => d.DelegateId == user && d.UnitId == request.UnitId &&
            d.Permission == P.Approve && d.RevokedAt == null && d.StartsAt <= now && d.EndsAt > now &&
            (delegationId == null || d.Id == delegationId)).OrderBy(d => d.Id).ToListAsync(ct).ConfigureAwait(false);
        foreach (var grant in grants)
        {
            if (grant.GrantorId != request.FirstApproval && await EligibleGrantorAsync(grant, request, path, request.Step, ct).ConfigureAwait(false))
                return new Authority(grant.GrantorId, grant.Id);
        }

        return null;
    }

    private async Task<bool> EligibleGrantorAsync(WorkflowDelegation grant, WorkflowRequest request, DefinitionVersionDto path,
        int step, CancellationToken ct) =>
        (!path.PreventSelfApproval || grant.GrantorId != request.RequesterId) &&
        await HasAsync(grant.GrantorId, request.UnitId, P.Delegate, ct).ConfigureAwait(false) &&
        await HasAsync(grant.GrantorId, request.UnitId, P.Approve, ct).ConfigureAwait(false) &&
        await AssignedAsync(grant.GrantorId, path.Steps[step], ct).ConfigureAwait(false);

    internal async Task<bool> OwnerAsync(WorkflowRequest request, CancellationToken ct) =>
        request.RequesterId == Actor && await HasAsync(Actor, request.UnitId, P.Request, ct).ConfigureAwait(false);

    internal async Task<bool> CanReadAsync(WorkflowRequest request, CancellationToken ct)
    {
        if (await OwnerAsync(request, ct).ConfigureAwait(false)) return true;
        var path = WorkflowProjection.Definition(await db.Definitions.SingleAsync(d => d.Id == request.VersionId, ct).ConfigureAwait(false));
        if (await ResolveAsync(Actor, request, path, null, ct).ConfigureAwait(false) is not null)
            return true;
        // The supervisor may follow a delivered escalation, without acquiring decision authority.
        var escalatedSteps = path.Steps.Select((step, index) => (step, index))
            .Where(s => s.step.EscalationId == Actor).Select(s => s.index).ToArray();
        if (escalatedSteps.Length > 0 && await HasAsync(Actor, request.UnitId, P.Approve, ct).ConfigureAwait(false) &&
            await db.Decisions.AnyAsync(d => d.RequestId == request.Id && d.Action == "Escalate" &&
                escalatedSteps.Contains(d.Step), ct).ConfigureAwait(false)) return true;
        if (await HasAsync(Actor, request.UnitId, P.Approve, ct).ConfigureAwait(false) &&
            await db.Decisions.AnyAsync(d => d.RequestId == request.Id && (d.ActorId == Actor || d.GrantorId == Actor) &&
                (d.Action == "Approve" || d.Action == "Reject" || d.Action == "Return"), ct).ConfigureAwait(false))
            return true;
        if (!await ActiveUserAsync(Actor, ct).ConfigureAwait(false)) return false;

        var now = clock.GetUtcNow();
        var prior = await (from decision in db.Decisions.AsNoTracking()
            join grant in db.Delegations.AsNoTracking() on decision.DelegationId equals grant.Id
            where decision.RequestId == request.Id && decision.ActorId == Actor && grant.DelegateId == Actor &&
                grant.UnitId == request.UnitId && grant.Permission == P.Approve && grant.RevokedAt == null &&
                grant.StartsAt <= now && grant.EndsAt > now
            select new { grant, decision.Step }).ToListAsync(ct).ConfigureAwait(false);
        foreach (var row in prior)
            if (await EligibleGrantorAsync(row.grant, request, path, row.Step, ct).ConfigureAwait(false)) return true;
        return false;
    }

    internal sealed record Authority(Guid? Grantor, Guid? Delegation);
}
