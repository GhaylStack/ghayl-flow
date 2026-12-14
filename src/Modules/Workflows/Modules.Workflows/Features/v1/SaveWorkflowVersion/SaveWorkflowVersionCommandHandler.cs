using System.Text.Json;
using System.Text.Json.Nodes;
using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Modules.Organizations.Contracts;
using GhaylFlow.Modules.Workflows.Domain;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Features.v1.SaveWorkflowVersion;

public sealed class SaveWorkflowVersionCommandHandler(WorkflowWriter writer, IOrganizationParticipants organizations, IRoleService roles) : ICommandHandler<SaveWorkflowVersionCommand, Guid>
{
    public ValueTask<Guid> Handle(SaveWorkflowVersionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            await writer.Access.RequireAsync(command.UnitId, P.ManageDefinitions, cancellationToken).ConfigureAwait(false);
            Guid family = command.FamilyId ?? Guid.CreateVersion7();
            var last = await db.Definitions.Where(d => d.FamilyId == family).OrderByDescending(d => d.Version)
                .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
            if (command.FamilyId.HasValue && last?.UnitId != command.UnitId) throw WorkflowWriter.Missing();
            var steps = new JsonArray();
            foreach (var step in command.Steps)
            {
                bool exists = step.AssigneeKind switch
                {
                    "User" => await writer.Access.HasAsync(step.TargetId, command.UnitId, P.Approve, cancellationToken).ConfigureAwait(false),
                    "Unit" => step.TargetId == command.UnitId && await organizations.IsActiveUnitAsync(step.TargetId, cancellationToken).ConfigureAwait(false),
                    "Role" => await roles.GetRoleAsync(step.TargetId.ToString(), cancellationToken).ConfigureAwait(false) is not null,
                    _ => false
                };
                foreach (var id in new[] { step.CoReviewerId, step.EscalationId }.OfType<Guid>())
                    if (!await writer.Access.HasAsync(id, command.UnitId, P.Approve, cancellationToken).ConfigureAwait(false))
                        throw WorkflowWriter.Missing();
                if (!exists) throw WorkflowWriter.Missing();
                var saved = JsonSerializer.SerializeToNode(step)!.AsObject();
                if (step.AssigneeKind != "User")
                {
                    var reviewers = await writer.Access.FreezeAsync(step, command.UnitId, cancellationToken).ConfigureAwait(false);
                    if (reviewers.Length == 0) throw WorkflowWriter.Missing();
                    saved["Reviewers"] = JsonSerializer.SerializeToNode(reviewers);
                }
                steps.Add(saved);
            }
            var version = new WorkflowDefinition
            {
                TenantId = writer.Access.Tenant, FamilyId = family, Version = (last?.Version ?? 0) + 1,
                UnitId = command.UnitId, Name = command.Name.Trim(), PreventSelfApproval = command.PreventSelfApproval,
                StepsJson = steps.ToJsonString()
            };
            db.Definitions.Add(version);
            return version.Id;
        }, cancellationToken);
    }
}
