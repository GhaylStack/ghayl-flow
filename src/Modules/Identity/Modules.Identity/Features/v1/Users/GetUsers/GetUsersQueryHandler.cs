using GhaylFlow.Modules.Identity.Contracts.DTOs;
using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Modules.Identity.Contracts.v1.Users.GetUsers;
using Mediator;

namespace GhaylFlow.Modules.Identity.Features.v1.Users.GetUsers;

public sealed class GetUsersQueryHandler : IQueryHandler<GetUsersQuery, List<UserDto>>
{
    private readonly IUserService _userService;

    public GetUsersQueryHandler(IUserService userService)
    {
        _userService = userService;
    }

    public async ValueTask<List<UserDto>> Handle(GetUsersQuery query, CancellationToken cancellationToken)
    {
        return await _userService.GetListAsync(cancellationToken).ConfigureAwait(false);
    }
}