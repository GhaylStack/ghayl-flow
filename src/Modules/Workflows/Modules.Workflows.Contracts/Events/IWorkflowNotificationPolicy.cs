namespace GhaylFlow.Modules.Workflows.Contracts.Events;

public interface IWorkflowNotificationPolicy
{
    Task<bool> CanDeliverAsync(WorkflowNotificationEvent notice, CancellationToken cancellationToken);
}
