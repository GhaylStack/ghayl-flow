using GhaylFlow.Framework.Shared.Identity.Authorization;
using GhaylFlow.Modules.Chat.Contracts.Authorization;
using GhaylFlow.Modules.Chat.Contracts.v1.Commands;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylFlow.Modules.Chat.Features.v1.Channels.CreateChannel;

public static class CreateChannelEndpoint
{
    internal static RouteHandlerBuilder MapCreateChannelEndpoint(this IEndpointRouteBuilder endpoints)
        => endpoints.MapPost("/channels",
                async (CreateChannelCommand command, IMediator mediator, CancellationToken cancellationToken) =>
                    Results.Ok(await mediator.Send(command, cancellationToken)))
            .WithName("CreateChannel")
            .WithSummary("Create a new named chat channel")
            .RequirePermission(ChatPermissions.Channels.Create);
}
