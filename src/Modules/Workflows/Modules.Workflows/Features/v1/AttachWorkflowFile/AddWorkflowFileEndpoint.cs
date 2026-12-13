using GhaylFlow.Framework.Web.Idempotency;
using GhaylFlow.Framework.Shared.Identity.Authorization;
using GhaylFlow.Modules.Workflows.Contracts;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylFlow.Modules.Workflows.Features.v1.AttachWorkflowFile;

public static class AddWorkflowFileEndpoint
{
    internal static RouteHandlerBuilder MapAddWorkflowFileEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/requests/attachments", async (AttachWorkflowFileCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("AddWorkflowFile").RequirePermission(WorkflowPermissions.Request)
            .WithIdempotency();
}
