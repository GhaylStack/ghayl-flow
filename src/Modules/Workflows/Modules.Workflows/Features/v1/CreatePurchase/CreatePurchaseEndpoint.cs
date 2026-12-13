using GhaylFlow.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylFlow.Modules.Workflows.Features.v1.CreatePurchase;

public static class CreatePurchaseEndpoint
{
    // The transactional submission key compares content and rechecks scope on every retry.
    // Header-only response replay would skip both checks when a draft changes.
    internal static RouteHandlerBuilder MapCreatePurchaseEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/flow", async (CreatePurchaseCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("CreatePurchase");
}

public static class ListPurchasesEndpoint
{
    internal static RouteHandlerBuilder MapListPurchasesEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/flow", async (Guid? requestId, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListPurchasesQuery(requestId), ct).ConfigureAwait(false)))
            .WithName("ListPurchases");
}
