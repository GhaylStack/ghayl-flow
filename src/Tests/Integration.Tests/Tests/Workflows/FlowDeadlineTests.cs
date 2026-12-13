using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylFlow.Framework.Eventing.Abstractions;
using GhaylFlow.Framework.Eventing.Outbox;
using GhaylFlow.Framework.Eventing.Persistence;
using GhaylFlow.Framework.Shared.Multitenancy;
using GhaylFlow.Modules.Notifications.Data;
using GhaylFlow.Modules.Workflows.Contracts.Events;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Features;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;

namespace Integration.Tests.Tests.Workflows;

public sealed partial class WorkflowTests
{
    private sealed class ScanClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FailingWriter(IOutboxWriter inner, Guid requestId) : IOutboxWriter
    {
        public async Task AddAsync(IIntegrationEvent @event, CancellationToken ct = default)
        {
            await inner.AddAsync(@event, ct);
            if (@event is WorkflowNotificationEvent notice && notice.RequestId == requestId)
                throw new IOException("Simulated failure after enqueue");
        }
    }

    [Fact]
    public async Task Flow_midnight_scan_rolls_back_and_escalates_after_a_23_hour_day()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (a, email) = await _scenario.CreateUserAsync(admin, P.Approve);
        var (b, _) = await _scenario.CreateUserAsync(admin, P.Approve);
        foreach (var user in new[] { a, b })
        {
            await ScopeAsync(admin, unit, user, P.Approve);
            await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/memberships",
                new { id = unit, userId = user, isPrimary = true, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        }
        using var reviewer = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var version = await PostAsync(admin, "definitions", new SaveWorkflowVersionCommand(null, unit, "Spring", true,
            [new("Manager", "User", a, "المدير", EscalationId: b, TimeZone: "America/New_York")]));
        await PostAsync(admin, "definitions/activate", new { id = version });
        var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(version, Guid.NewGuid(), "Paper", 12.750m,
            "OMR", new DateOnly(2031, 3, 9)));
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        using var lookup = factory.Services.CreateScope();
        var tenant = await lookup.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync("root");
        async Task Scan(DateTimeOffset now, bool fail = false)
        {
            using var scope = factory.Services.CreateScope();
            var services = scope.ServiceProvider;
            services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            var writer = services.GetRequiredService<IOutboxWriter>();
            if (fail) writer = new FailingWriter(writer, id);
            await ActivatorUtilities.CreateInstance<FlowDeadlineScanner>(services, new ScanClock(now), writer).ScanAsync();
        }
        async Task<WorkflowNotificationEvent[]> Notices()
        {
            using var scope = factory.Services.CreateScope();
            var services = scope.ServiceProvider;
            services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            var rows = await services.GetRequiredService<EventingDbContext>().Set<OutboxMessage>()
                .Where(m => m.CorrelationId == id.ToString()).ToListAsync();
            var serializer = services.GetRequiredService<IEventSerializer>();
            return rows.Select(m => serializer.Deserialize(m.Payload, m.Type)).OfType<WorkflowNotificationEvent>()
                .Where(e => e.Action is "Remind" or "Escalate").ToArray();
        }

        var due = new DateTimeOffset(2031, 3, 9, 5, 0, 0, TimeSpan.Zero);
        var next = due.AddHours(23);
        await Scan(due.AddSeconds(-1));
        (await DetailsAsync(admin, id)).Request.Revision.ShouldBe(3);
        await Should.ThrowAsync<IOException>(() => Scan(due, true));
        (await Notices()).ShouldBeEmpty();
        (await DetailsAsync(admin, id)).Request.Revision.ShouldBe(3);
        await Task.WhenAll(Scan(due), Scan(due));
        await Scan(next.AddSeconds(-1));
        (await DetailsAsync(admin, id)).Request.Revision.ShouldBe(4);
        (await Notices()).Count(e => e.Action == "Remind" && e.RecipientId == a).ShouldBe(1);
        await Task.WhenAll(Scan(next), Scan(next));
        (await Notices()).Single(e => e.Action == "Escalate").RecipientId.ShouldBe(b);
        (await ActAsync(reviewer, id, 5, "Approve")).EnsureSuccessStatusCode();
        var count = (await Notices()).Length;
        using (var delivery = factory.Services.CreateScope())
        {
            var services = delivery.ServiceProvider;
            services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            var handler = services.GetRequiredService<IIntegrationEventHandler<WorkflowNotificationEvent>>();
            foreach (var queued in await Notices())
            {
                var stale = queued with { Id = Guid.CreateVersion7() };
                await handler.HandleAsync(stale);
                (await services.GetRequiredService<NotificationsDbContext>().Notifications.AnyAsync(n => n.Id == stale.Id)).ShouldBeFalse();
            }
        }
        await Scan(next.AddDays(1));
        (await Notices()).Length.ShouldBe(count);
        (await DetailsAsync(admin, id)).Request.Revision.ShouldBe(6);
    }
}
