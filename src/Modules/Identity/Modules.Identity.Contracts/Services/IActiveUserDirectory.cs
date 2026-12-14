namespace GhaylFlow.Modules.Identity.Contracts.Services;

/// <summary>Active user IDs in the current tenant, without profile or file access.</summary>
public interface IActiveUserDirectory
{
    Task<IReadOnlyList<string>> ListIdsAsync(CancellationToken cancellationToken);
}
