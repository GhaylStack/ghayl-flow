using GhaylFlow.Framework.Shared.Identity.Authorization;
using GhaylFlow.Modules.Workflows.Contracts;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylFlow.Modules.Workflows.Features.v1.PreviewRoute;

public static class GetRoutePreviewEndpoint
{
    internal static RouteHandlerBuilder MapGetRoutePreviewEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/flow/preview", async (PreviewRouteCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("PreviewPurchaseRoute").RequirePermission(WorkflowPermissions.ManageDefinitions);
}
