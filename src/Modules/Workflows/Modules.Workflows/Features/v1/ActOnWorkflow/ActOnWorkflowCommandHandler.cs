using System.Text.Json;
using GhaylFlow.Framework.Core.Exceptions;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Features.v1.ActOnWorkflow;

public sealed class ActOnWorkflowCommandHandler(WorkflowWriter writer) : ICommandHandler<ActOnWorkflowCommand, Guid>
{
    public ValueTask<Guid> Handle(ActOnWorkflowCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == command.Id, cancellationToken).ConfigureAwait(false)
                ?? throw WorkflowWriter.Missing();
            var version = await db.Definitions.SingleAsync(d => d.Id == request.VersionId, cancellationToken).ConfigureAwait(false);
            var path = WorkflowProjection.Definition(version);
            var step = path.Steps[request.Step];
            int priorStep = request.Step;
            int[]? route = null;
            if (request.SourceType == "GhaylFlow" && path.Steps.Any(s => s.When is not null))
            {
                var values = await db.Purchases.AsNoTracking().SingleAsync(p => p.RequestId == request.Id, cancellationToken)
                    .ConfigureAwait(false);
                route = PurchaseRouting.Select(path.Steps, values.Amount, values.Currency);
            }
            if (command.Action == "Revise")
            {
                if (command.DelegationId.HasValue || !await writer.Access.OwnerAsync(request, cancellationToken).ConfigureAwait(false))
                    throw new ForbiddenException();
                if (request.SourceType != "GhaylFlow" || request.Status != "Returned" ||
                    request.Revision != command.ExpectedRevision || command.Correction is not { } correction)
                    throw WorkflowWriter.Conflict();
                var purchase = await db.Purchases.SingleAsync(x => x.RequestId == request.Id, cancellationToken).ConfigureAwait(false);
                var original = new PurchaseValues(request.Subject, purchase.Amount, purchase.Currency, purchase.Due);
                var revised = correction with { Subject = correction.Subject.Trim() };
                if (original == revised) throw WorkflowWriter.Conflict();
                request.Subject = revised.Subject;
                purchase.Amount = revised.Amount;
                purchase.Due = revised.Due;
                purchase.Currency = revised.Currency;
                writer.Record(request, "Revise", "Draft", command.Comment, priorPurchase: JsonSerializer.Serialize(original));
            }
            else if (command.Action is "Remind" or "Escalate")
            {
                if (command.DelegationId.HasValue || !await writer.Access.OwnerAsync(request, cancellationToken).ConfigureAwait(false))
                    throw new ForbiddenException();
                if (request.SourceType != "GhaylFlow" || request.Status != "Pending" || request.Revision != command.ExpectedRevision)
                    throw WorkflowWriter.Conflict();
                var due = await db.Purchases.Where(x => x.RequestId == request.Id).Select(x => x.Due)
                    .SingleAsync(cancellationToken).ConfigureAwait(false);
                var today = FlowDeadlines.Today(writer.Now, step);
                var queued = await db.Decisions.Where(x => x.RequestId == request.Id && x.Action == "Queue")
                    .MaxAsync(x => x.Revision, cancellationToken).ConfigureAwait(false);
                if (today < due || await db.Decisions.AnyAsync(x => x.RequestId == request.Id && x.Step == request.Step &&
                    x.Revision > queued && (x.Action == command.Action || x.Action == "Escalate"), cancellationToken).ConfigureAwait(false))
                    throw WorkflowWriter.Conflict();
                if (command.Action == "Escalate" && (today == due || step.EscalationId is not Guid supervisor ||
                    supervisor == request.RequesterId || !await writer.Access.HasAsync(supervisor, request.UnitId,
                        Contracts.WorkflowPermissions.Approve, cancellationToken).ConfigureAwait(false)))
                    throw WorkflowWriter.Conflict();
                request.NextNoticeAt = command.Action == "Remind" && step.EscalationId.HasValue
                    ? FlowDeadlines.Start(due.AddDays(1), step) : null;
                writer.Record(request, command.Action, "Pending", command.Comment);
            }
            else if (command.Action is "Submit" or "Cancel")
            {
                if (command.DelegationId.HasValue || !await writer.Access.OwnerAsync(request, cancellationToken).ConfigureAwait(false))
                    throw new ForbiddenException();
                if (request.Revision != command.ExpectedRevision) throw WorkflowWriter.Conflict();
                if (command.Action == "Submit" && request.Status is "Draft" or "Returned")
                {
                    if (request.Status == "Returned" && request.SourceType == "GhaylFlow") throw WorkflowWriter.Conflict();
                    if (request.SourceType == "GhaylFlow")
                    {
                        var required = route is null ? path : path with { Steps = route.Select(i => path.Steps[i]).ToArray() };
                        await writer.Access.RequireStaffAsync(required, request.RequesterId, cancellationToken).ConfigureAwait(false);
                    }
                    request.Step = 0;
                    writer.Record(request, "Submit", "Submitted", command.Comment);
                    writer.Record(request, "Queue", "Pending");
                }
                else if (command.Action == "Cancel" && request.Status is "Draft" or "Returned" or "Pending")
                    writer.Record(request, "Cancel", "Cancelled", command.Comment);
                else throw WorkflowWriter.Conflict();
            }
            else
            {
                if (request.Revision != command.ExpectedRevision || request.Status != "Pending")
                {
                    if (!await writer.Access.CanReadAsync(request, cancellationToken).ConfigureAwait(false)) throw new ForbiddenException();
                    throw WorkflowWriter.Conflict();
                }
                var authority = await writer.Access.ResolveAsync(writer.Access.Actor, request, path, command.DelegationId, cancellationToken)
                    .ConfigureAwait(false) ?? throw new ForbiddenException();
                if (request.SourceType == "GhaylFlow" && command.Action is "Reject" or "Return" && string.IsNullOrWhiteSpace(command.Comment))
                    throw WorkflowWriter.Conflict();
                if (command.Action is "Claim" or "Release")
                {
                    bool claim = command.Action == "Claim";
                    bool held = await writer.Access.HeldAsync(request, path, cancellationToken).ConfigureAwait(false);
                    if (step.AssigneeKind == "User" || held == claim ||
                        (!claim && request.ClaimedBy != writer.Access.Actor)) throw WorkflowWriter.Conflict();
                    request.ClaimedBy = claim ? writer.Access.Actor : null;
                    request.ClaimUntil = claim ? writer.Now.AddMinutes(30) : null;
                    if (claim && authority.Delegation is Guid grantId)
                    {
                        var expires = await db.Delegations.Where(d => d.Id == grantId).Select(d => d.EndsAt)
                            .SingleAsync(cancellationToken).ConfigureAwait(false);
                        if (expires < request.ClaimUntil) request.ClaimUntil = expires;
                    }
                    writer.Record(request, command.Action, "Pending", command.Comment, authority);
                }
                else if (command.Action == "Approve" && step.CoReviewerId.HasValue && request.FirstApproval is null)
                {
                    request.FirstActor = writer.Access.Actor;
                    request.FirstApproval = authority.Grantor ?? writer.Access.Actor;
                    writer.Record(request, "Approve", "Pending", command.Comment, authority);
                }
                else
                {
                    int next = route is null ? request.Step + 1 : route.FirstOrDefault(i => i > request.Step, path.Steps.Count);
                    string status = command.Action switch
                    {
                        "Approve" => next == path.Steps.Count ? "Approved" : "Pending",
                        "Return" => "Returned",
                        "Reject" => "Rejected",
                        _ => throw WorkflowWriter.Conflict()
                    };
                    writer.Record(request, command.Action, status, command.Comment, authority);
                    if (status == "Pending") request.Step = next;
                    request.FirstActor = request.FirstApproval = request.ClaimedBy = null;
                    request.ClaimUntil = null;
                }
            }
            if (request.Status == "Cancelled")
            {
                request.FirstActor = request.FirstApproval = request.ClaimedBy = null;
                request.ClaimUntil = null;
            }
            if (request.Status != "Pending") request.NextNoticeAt = null;
            else if (request.SourceType == "GhaylFlow" && (command.Action == "Submit" || priorStep != request.Step))
            {
                var due = await db.Purchases.Where(x => x.RequestId == request.Id).Select(x => x.Due)
                    .SingleAsync(cancellationToken).ConfigureAwait(false);
                request.NextNoticeAt = FlowDeadlines.Start(due, path.Steps[request.Step]);
            }
            await writer.NotifyAsync(request, version, command.Action, cancellationToken).ConfigureAwait(false);
            return request.Id;
        }, cancellationToken);
    }
}
