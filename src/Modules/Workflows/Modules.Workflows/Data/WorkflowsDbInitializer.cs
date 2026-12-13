using System.Text.Json;
using System.Text.Json.Nodes;
using GhaylFlow.Framework.Persistence;
using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Modules.Organizations.Contracts;
using GhaylFlow.Modules.Workflows.Contracts;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GhaylFlow.Modules.Workflows.Data;

public sealed class WorkflowsDbInitializer(
    WorkflowsDbContext dbContext, IOrganizationDuty duty, IUserProfileService users, IUserRoleService roles,
    ILogger<WorkflowsDbInitializer> logger) : IDbInitializer
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        if ((await dbContext.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            logger.LogInformation("[Workflows] applied migrations");
        }
        await PinLegacyGroupsAsync(cancellationToken).ConfigureAwait(false);
    }

    // Older versions resolved each group at decision time. Preserve existing requests,
    // including retired versions, by recording their eligible seats at cutover.
    private async Task PinLegacyGroupsAsync(CancellationToken ct)
    {
        var tenant = dbContext.TenantInfo?.Id ?? throw new InvalidOperationException("Missing workflow migration tenant.");
        await using var tx = await dbContext.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({tenant}, 4104))", ct).ConfigureAwait(false);
        var definitions = await dbContext.Definitions.Where(d => d.TenantId == tenant &&
            (d.Active || dbContext.Requests.Any(r => r.VersionId == d.Id &&
                (r.Status == "Pending" || r.Status == "Draft" || r.Status == "Returned"))) &&
            (EF.Functions.JsonContains(d.StepsJson, """[{"AssigneeKind":"Role"}]""") ||
             EF.Functions.JsonContains(d.StepsJson, """[{"AssigneeKind":"Unit"}]""")))
            .ToListAsync(ct).ConfigureAwait(false);
        foreach (var definition in definitions)
        {
            var steps = JsonNode.Parse(definition.StepsJson)!.AsArray();
            bool changed = false;
            foreach (var node in steps)
            {
                var saved = node!.AsObject();
                var step = saved.Deserialize<ApprovalStep>()!;
                if (step.AssigneeKind is not ("Role" or "Unit") || saved.ContainsKey("Reviewers")) continue;
                if (step.AssigneeKind == "Unit" && step.TargetId != definition.UnitId)
                    throw new InvalidOperationException($"Workflow version {definition.Id} requires a same-unit replacement before migration.");
                var eligible = new List<Guid>();
                foreach (var profile in await users.GetListAsync(ct).ConfigureAwait(false))
                {
                    if (!profile.IsActive || !Guid.TryParse(profile.Id, out var user)) continue;
                    bool assigned = step.AssigneeKind == "Unit"
                        ? await duty.IsEligibleAsync(tenant, user, definition.UnitId, WorkflowPermissions.Approve, ct).ConfigureAwait(false)
                        : await duty.HasActiveScopeAsync(tenant, user, definition.UnitId, WorkflowPermissions.Approve, ct).ConfigureAwait(false) &&
                            (await roles.GetUserRolesAsync(user.ToString(), ct).ConfigureAwait(false))
                                .Any(r => r.Enabled && r.RoleId == step.TargetId.ToString());
                    if (assigned) eligible.Add(user);
                }
                if (eligible.Count == 0)
                    throw new InvalidOperationException($"Workflow version {definition.Id} requires eligible reviewers before migration.");
                saved["Reviewers"] = JsonSerializer.SerializeToNode(eligible);
                changed = true;
            }
            if (changed) definition.StepsJson = steps.ToJsonString();
        }
        await dbContext.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
    }

    public Task SeedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
