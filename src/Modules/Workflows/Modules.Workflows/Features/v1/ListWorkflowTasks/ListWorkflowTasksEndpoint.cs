using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylFlow.Modules.Workflows.Features.v1.ListWorkflowTasks;

public static class ListWorkflowTasksEndpoint
{
    internal static RouteHandlerBuilder MapListWorkflowTasksEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/tasks", async (int? page, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListWorkflowTasksQuery(page ?? 1), ct).ConfigureAwait(false)))
            .WithName("ListWorkflowTasks");
}
