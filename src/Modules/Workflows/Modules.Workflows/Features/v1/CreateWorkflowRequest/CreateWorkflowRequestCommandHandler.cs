using GhaylFlow.Modules.Workflows.Domain;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Workflows.Features.v1.CreateWorkflowRequest;

public sealed class CreateWorkflowRequestCommandHandler(WorkflowWriter writer) : ICommandHandler<CreateWorkflowRequestCommand, Guid>
{
    public ValueTask<Guid> Handle(CreateWorkflowRequestCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return writer.WriteAsync(async () =>
        {
            if (string.Equals(command.SourceType?.Trim(), "GhaylFlow", StringComparison.OrdinalIgnoreCase))
                throw WorkflowWriter.Conflict();
            var db = writer.Db;
            var path = await db.Definitions.SingleOrDefaultAsync(d => d.Id == command.VersionId && d.Active, cancellationToken)
                .ConfigureAwait(false) ?? throw WorkflowWriter.Missing();
            await writer.Access.RequireAsync(path.UnitId, P.Request, cancellationToken).ConfigureAwait(false);
            if (WorkflowProjection.Definition(path).Steps.Any(step => step.When is not null))
                throw WorkflowWriter.Conflict();
            var request = new WorkflowRequest
            {
                TenantId = writer.Access.Tenant, UnitId = path.UnitId, VersionId = path.Id, RequesterId = writer.Access.Actor,
                Subject = command.Subject.Trim(), SourceType = command.SourceType?.Trim(), SourceId = command.SourceId?.Trim()
            };
            db.Requests.Add(request);
            writer.Record(request, "Create", "Draft");
            return request.Id;
        }, cancellationToken);
    }
}
