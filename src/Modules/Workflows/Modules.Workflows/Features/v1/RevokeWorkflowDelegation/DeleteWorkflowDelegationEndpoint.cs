using GhaylFlow.Framework.Web.Idempotency;
using GhaylFlow.Framework.Shared.Identity.Authorization;
using GhaylFlow.Modules.Workflows.Contracts;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylFlow.Modules.Workflows.Features.v1.RevokeWorkflowDelegation;

public static class DeleteWorkflowDelegationEndpoint
{
    internal static RouteHandlerBuilder MapDeleteWorkflowDelegationEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/delegations/revoke", async (RevokeWorkflowDelegationCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("DeleteWorkflowDelegation").RequirePermission(WorkflowPermissions.Delegate)
            .WithIdempotency();
}
