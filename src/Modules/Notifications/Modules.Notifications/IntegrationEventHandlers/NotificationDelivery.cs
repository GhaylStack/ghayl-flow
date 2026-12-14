using GhaylFlow.Framework.Eventing.Abstractions;
using GhaylFlow.Framework.Web.Realtime;
using GhaylFlow.Modules.Notifications.Data;
using GhaylFlow.Modules.Notifications.Domain;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GhaylFlow.Modules.Notifications.IntegrationEventHandlers;

internal static class NotificationDelivery
{
    internal static async Task DeliverAsync(NotificationsDbContext db, IHubContext<AppHub> hub, string? tenantId, Notification item, CancellationToken ct, GhaylFlow.Modules.Identity.Contracts.Services.IMobileNotificationDelivery? push = null, Func<Task<bool>>? workflowCheck = null)
    {
        if (tenantId is null || db.TenantInfo?.Id != tenantId)
            throw new InvalidOperationException("Notification tenant mismatch.");

        await using var tx = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        string key = item.Id.ToString();
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 910))", ct).ConfigureAwait(false);
        if (await db.Notifications.AnyAsync(n => n.Id == item.Id, ct).ConfigureAwait(false)) return;
        if (workflowCheck is not null)
        {
            // Serialize the final check and insert with workflow and organization writes.
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({tenantId}, 4104))", ct).ConfigureAwait(false);
            if (!await workflowCheck().ConfigureAwait(false)) return;
        }
        db.Notifications.Add(item);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await tx.CommitAsync(ct).ConfigureAwait(false);
        await hub.Clients.Group($"user:{item.UserId}").SendAsync("NotificationCreated", new
        {
            id = item.Id, type = item.Type, title = item.Title, body = item.Body, link = item.Link,
            source = item.Source, createdAtUtc = item.CreatedAtUtc
        }, ct).ConfigureAwait(false);
        if (push is not null) await push.NotifyAsync(tenantId, item.UserId, ct).ConfigureAwait(false);
    }
}
