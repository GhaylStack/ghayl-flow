using Microsoft.AspNetCore.Identity;

namespace GhaylFlow.Modules.Identity.Domain;

[GhaylFlow.Framework.Core.StoredName("FshRoleClaim")]
public class GhaylRoleClaim : IdentityRoleClaim<string>
{
    public string? CreatedBy { get; init; }
    public DateTimeOffset CreatedOn { get; init; }
}