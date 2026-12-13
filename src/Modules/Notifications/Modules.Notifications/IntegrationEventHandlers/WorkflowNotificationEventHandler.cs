using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Framework.Eventing.Abstractions;
using GhaylFlow.Framework.Web.Realtime;
using GhaylFlow.Modules.Notifications.Data;
using GhaylFlow.Modules.Notifications.Domain;
using GhaylFlow.Modules.Workflows.Contracts.Events;
using Microsoft.AspNetCore.SignalR;

namespace GhaylFlow.Modules.Notifications.IntegrationEventHandlers;

public sealed class WorkflowNotificationEventHandler(NotificationsDbContext db, IHubContext<AppHub> hub, IWorkflowNotificationPolicy policy, IMobileNotificationDelivery? push = null)
    : IIntegrationEventHandler<WorkflowNotificationEvent>
{
    public async Task HandleAsync(WorkflowNotificationEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        var item = Notification.Create(@event.RecipientId.ToString(), "workflow.decision", "Workflow request updated",
            @event.Action, $"/workflows/requests/{@event.RequestId}", @event.Source,
            new { @event.RequestId, @event.Action, @event.Revision }, @event.Id);
        await NotificationDelivery.DeliverAsync(db, hub, @event.TenantId, item, ct, push, () => policy.CanDeliverAsync(@event, ct)).ConfigureAwait(false);
    }
}
