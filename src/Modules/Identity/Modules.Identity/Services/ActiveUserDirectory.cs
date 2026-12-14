using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Identity.Services;

internal sealed class ActiveUserDirectory(UserManager<GhaylUser> users) : IActiveUserDirectory
{
    // Use the same tenant-filtered source as UserProfileService, without resolving avatar storage.
    public async Task<IReadOnlyList<string>> ListIdsAsync(CancellationToken cancellationToken) =>
        await users.Users.AsNoTracking()
            .Where(user => user.IsActive)
            .Select(user => user.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
}
