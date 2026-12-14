using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylFlow.Framework.Eventing.Abstractions;
using GhaylFlow.Framework.Eventing.Outbox;
using GhaylFlow.Framework.Eventing.Persistence;
using GhaylFlow.Framework.Shared.Multitenancy;
using GhaylFlow.Modules.Workflows.Contracts.Events;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Integration.Tests.Infrastructure;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;

namespace Integration.Tests.Tests.Workflows;

public sealed partial class WorkflowTests
{
    private async Task CheckCallbackJournalAsync(HttpClient admin, Guid unit, Guid id, int revision)
    {
        // A non-matching destination with the connector disabled can never reach a transport.
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync("root");
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var store = services.GetRequiredService<IOutboxStore>();
        var message = new FlowCompletedEvent(Guid.CreateVersion7(), DateTime.UtcNow, "root", $"flow-result-{id:N}",
            "Workflows", unit, id, revision, "Approved", "disabled");
        await store.AddAsync(message);
        (await DetailsAsync(admin, id)).Callback!.State.ShouldBe("Queued");
        var row = await services.GetRequiredService<EventingDbContext>().OutboxMessages.SingleAsync(m => m.Id == message.Id);
        var decoded = services.GetRequiredService<IEventSerializer>().Deserialize(row.Payload, row.Type);
        decoded.ShouldBe(message);
        var bus = services.GetRequiredService<IEventBus>();
        await Should.ThrowAsync<InvalidOperationException>(() => bus.PublishAsync(message));
        await store.MarkAsFailedAsync(row, "Test failure", isDead: false);
        var retry = (await DetailsAsync(admin, id)).Callback!;
        retry.State.ShouldBe("Retry");
        retry.Failures.ShouldBe(1);
        retry.NextRetryAt.ShouldNotBeNull();
        await store.MarkAsFailedAsync(row, "Test failure", isDead: true);
        var stopped = (await DetailsAsync(admin, id)).Callback!;
        stopped.State.ShouldBe("Failed");
        stopped.Failures.ShouldBe(2);
        stopped.NextRetryAt.ShouldBeNull();
    }

    [Fact]
    public async Task Flow_preview_matches_execution_and_cannot_be_used_to_skip_mandatory_review()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (manager, managerEmail) = await _scenario.CreateUserAsync(admin, P.Approve);
        var (finance, financeEmail) = await _scenario.CreateUserAsync(admin, P.Approve);
        await ScopeAsync(admin, unit, manager, P.Approve);
        await ScopeAsync(admin, unit, finance, P.Approve);
        using var first = await _auth.CreateAuthenticatedClientAsync(managerEmail, TestConstants.DefaultPassword);
        using var second = await _auth.CreateAuthenticatedClientAsync(financeEmail, TestConstants.DefaultPassword);
        var rule = new PurchaseRule("OMR", 50m);
        var path = new SaveWorkflowVersionCommand(null, unit, "Conditional review", true,
            [new("Manager", "User", manager, "المدير"), new("Finance", "User", finance, "المالية", When: rule)]);
        var version = await PostAsync(admin, "definitions", path);
        await PostAsync(admin, "definitions/activate", new { id = version });
        (await admin.PostAsJsonAsync($"{Base}/requests", new CreateWorkflowRequestCommand(version, "Other", null, null)))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var sample = new PreviewRouteCommand(unit, 50m, "OMR", [null, rule]);
        (await first.PostAsJsonAsync($"{Base}/flow/preview", sample)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        foreach (var amount in new[] { 49.999m, 50m })
        {
            var preview = await admin.PostAsJsonAsync($"{Base}/flow/preview", sample with { Amount = amount });
            preview.EnsureSuccessStatusCode();
            var indices = await preview.Content.ReadFromJsonAsync<int[]>();
            indices!.Length.ShouldBe(amount < 50m ? 1 : 2);
            var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(version, Guid.NewGuid(), "Paper",
                amount, "OMR", new DateOnly(2031, 4, 1)));
            (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
            (await ActAsync(second, id, 3, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await ActAsync(first, id, 3, "Approve")).EnsureSuccessStatusCode();
            if (amount >= 50m) (await ActAsync(second, id, 4, "Approve")).EnsureSuccessStatusCode();
            var result = await DetailsAsync(admin, id);
            result.Request.Status.ShouldBe("Approved");
            result.Route!.ToArray().ShouldBe(indices!);
            result.History.Where(h => h.Action == "Approve").Select(h => h.Step).ToArray().ShouldBe(indices!);
            result.Callback.ShouldBeNull();
            if (amount == 50m)
                await CheckCallbackJournalAsync(admin, unit, id, result.Request.Revision);
        }
    }
}
