using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylFlow.Modules.Workflows.Features.v1.ListWorkflowTasks;

public static class ListWorkflowTasksEndpoint
{
    internal static RouteHandlerBuilder MapListWorkflowTasksEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/tasks", async (int? page, string? sort, HttpRequest request, IMediator mediator, CancellationToken ct) =>
        {
            if (request.Query.TryGetValue("sort", out var values) &&
                (values.Count != 1 || sort is not ("due" or "oldest" or "newest")))
                return Results.BadRequest();
            return Results.Ok(await mediator.Send(new ListWorkflowTasksQuery(page ?? 1, sort ?? "due"), ct).ConfigureAwait(false));
        })
            .WithName("ListWorkflowTasks");
}
