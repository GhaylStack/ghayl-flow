using GhaylFlow.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylFlow.Modules.Identity.Contracts.v1.Users.GetUsers;

public sealed record GetUsersQuery : IQuery<List<UserDto>>;