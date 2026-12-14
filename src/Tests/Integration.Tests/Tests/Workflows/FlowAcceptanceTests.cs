using System.Diagnostics;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylFlow.Framework.Eventing.Abstractions;
using GhaylFlow.Framework.Shared.Multitenancy;
using GhaylFlow.Framework.Persistence;
using GhaylFlow.Modules.Identity.Contracts.Services;
using GhaylFlow.Modules.Notifications.Data;
using GhaylFlow.Modules.Organizations.Contracts;
using GhaylFlow.Modules.Workflows.Contracts.Events;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Data;
using GhaylFlow.Modules.Workflows.Features;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;

namespace Integration.Tests.Tests.Workflows;

public sealed partial class WorkflowTests
{
    [Fact]
    public async Task Flow_upgrade_can_resolve_reviewers_without_web_profile_or_storage_services()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var actor = await ActorAsync(admin);
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync("root");
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var directory = services.GetRequiredService<IActiveUserDirectory>();
        var ids = await directory.ListIdsAsync(TestContext.Current.CancellationToken);
        ids.ShouldContain(actor.ToString());

        // The console host has neither IWebHostEnvironment nor a profile image store.
        var registrations = new ServiceCollection();
        registrations.AddLogging();
        registrations.AddSingleton(directory);
        registrations.AddSingleton(services.GetRequiredService<WorkflowsDbContext>());
        registrations.AddSingleton(services.GetRequiredService<IOrganizationDuty>());
        registrations.AddSingleton(services.GetRequiredService<IUserRoleService>());
        registrations.AddTransient<IDbInitializer, WorkflowsDbInitializer>();
        await using var host = registrations.BuildServiceProvider();
        await host.GetRequiredService<IDbInitializer>().MigrateAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Flow_upgrade_pins_a_legacy_group_once_and_preserves_a_pending_claim()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        async Task<HttpClient> Join()
        {
            var (user, email) = await _scenario.CreateUserAsync(admin, P.Approve);
            await ScopeAsync(admin, unit, user, P.Approve);
            await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/memberships",
                new { id = unit, userId = user, isPrimary = true, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
            return await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        }
        using var first = await Join();
        var path = await PostAsync(admin, "definitions", new SaveWorkflowVersionCommand(null, unit, "Pool",
            true, [new("Review", "Unit", unit, "مراجعة")]));
        await PostAsync(admin, "definitions/activate", new { id = path });
        var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(path, Guid.NewGuid(), "Paper", 12.750m,
            "OMR", new DateOnly(2031, 4, 1)));
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        (await ActAsync(first, id, 3, "Claim")).EnsureSuccessStatusCode();
        var before = await DetailsAsync(admin, id);
        using var lookup = factory.Services.CreateScope();
        var tenant = await lookup.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync("root");
        async Task Apply(bool legacy)
        {
            using var scope = factory.Services.CreateScope();
            var services = scope.ServiceProvider;
            services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            var db = services.GetRequiredService<WorkflowsDbContext>();
            if (legacy)
            {
                var fields = new[] { "0", "Reviewers" };
                (await db.Database.ExecuteSqlAsync($"""
                    UPDATE workflows."Definitions" SET "StepsJson" = "StepsJson" #- {fields}
                    WHERE "Id" = {path} AND "TenantId" = 'root'
                    """)).ShouldBe(1);
            }
            await services.GetServices<IDbInitializer>().OfType<WorkflowsDbInitializer>().Single()
                .MigrateAsync(TestContext.Current.CancellationToken);
        }
        await Apply(true);
        using var late = await Join();
        await Apply(false);
        var after = await DetailsAsync(admin, id);
        after.Request.ShouldBe(before.Request);
        after.History.ToArray().ShouldBe(before.History.ToArray());
        (await ActAsync(first, id, 4, "Release")).EnsureSuccessStatusCode();
        (await ActAsync(late, id, 5, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ActAsync(first, id, 5, "Approve")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Flow_group_version_excludes_late_members_and_first_response_wins()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var other = await NewUnitAsync(admin);
        var command = new SaveWorkflowVersionCommand(null, unit, "Pool", true, [new("Review", "Unit", unit, "مراجعة")]);
        (await admin.PostAsJsonAsync($"{Base}/definitions", command)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        async Task<HttpClient> Join()
        {
            var (user, email) = await _scenario.CreateUserAsync(admin, P.Approve);
            await ScopeAsync(admin, unit, user, P.Approve);
            await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/memberships",
                new { id = unit, userId = user, isPrimary = true, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
            return await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        }
        using var first = await Join();
        using var second = await Join();
        (await admin.PostAsJsonAsync($"{Base}/definitions", command with { UnitId = other }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var path = await PostAsync(admin, "definitions", command);
        using var late = await Join();
        await PostAsync(admin, "definitions/activate", new { id = path });
        var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(path, Guid.NewGuid(), "Paper", 12.750m,
            "OMR", new DateOnly(2031, 4, 1)));
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        (await ActAsync(late, id, 3, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await late.GetFromJsonAsync<List<WorkflowRequestDto>>($"{Base}/tasks"))!.ShouldNotContain(r => r.Id == id);
        var race = await Task.WhenAll(ActAsync(first, id, 3, "Approve"), ActAsync(second, id, 3, "Reject"));
        race.Count(response => response.IsSuccessStatusCode).ShouldBe(1);
        var result = await DetailsAsync(admin, id);
        result.Request.Status.ShouldBe(race[0].IsSuccessStatusCode ? "Approved" : "Rejected");
        result.History.Count.ShouldBe(4);
        result.History[^1].Comment.ShouldBe("Reviewed");
        foreach (var user in new[] { first, second })
            (await user.GetFromJsonAsync<List<WorkflowRequestDto>>($"{Base}/tasks"))!.ShouldNotContain(r => r.Id == id);
    }

    [Fact]
    public async Task Flow_delegated_alert_rechecks_grantor_membership_before_scan_and_delivery()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (a, emailA) = await _scenario.CreateUserAsync(admin, P.Approve, P.Delegate);
        var (b, emailB) = await _scenario.CreateUserAsync(admin, P.Approve);
        await ScopeAsync(admin, unit, a, P.Delegate);
        await ScopeAsync(admin, unit, a, P.Approve);
        await ScopeAsync(admin, unit, b, P.Approve);
        var member = await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/memberships",
            new { id = unit, userId = a, isPrimary = true, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        var path = await PostAsync(admin, "definitions", new SaveWorkflowVersionCommand(null, unit, "Pool",
            true, [new("Review", "Unit", unit, "مراجعة")]));
        await PostAsync(admin, "definitions/activate", new { id = path });
        // The delegate has independent approval scope and membership but is outside the frozen seats.
        await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/memberships",
            new { id = unit, userId = b, isPrimary = true, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        using var from = await _auth.CreateAuthenticatedClientAsync(emailA, TestConstants.DefaultPassword);
        using var to = await _auth.CreateAuthenticatedClientAsync(emailB, TestConstants.DefaultPassword);
        var grant = await PostAsync(from, "delegations", new GrantWorkflowDelegationCommand(unit, b, P.Approve,
            DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1)));
        async Task<Guid> Claim(DateOnly due)
        {
            var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(path, Guid.NewGuid(), "Paper", 12.750m, "OMR", due));
            (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
            (await ActAsync(to, id, 3, "Claim", grant)).EnsureSuccessStatusCode();
            return id;
        }
        var queued = await Claim(new DateOnly(2020, 1, 1));
        var pending = await Claim(new DateOnly(2020, 1, 2));
        (await ActAsync(admin, queued, 4, "Remind")).EnsureSuccessStatusCode();
        using var lookup = factory.Services.CreateScope();
        var tenant = await lookup.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync("root");
        async Task<bool> Deliver()
        {
            using var scope = factory.Services.CreateScope();
            var services = scope.ServiceProvider;
            services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            var message = new WorkflowNotificationEvent(Guid.CreateVersion7(), DateTime.UtcNow, "root",
                queued.ToString(), "Workflows", queued, b, "Remind", 5);
            await services.GetRequiredService<IIntegrationEventHandler<WorkflowNotificationEvent>>().HandleAsync(message);
            return await services.GetRequiredService<NotificationsDbContext>().Notifications.AnyAsync(n => n.Id == message.Id);
        }
        (await Deliver()).ShouldBeTrue();
        (await admin.PostAsync($"/api/v1/organizations/units/{unit}/memberships/{member}/end", null)).EnsureSuccessStatusCode();
        (await Deliver()).ShouldBeFalse();
        using var job = factory.Services.CreateScope();
        await job.ServiceProvider.GetRequiredService<FlowDeadlineJob>().RunAsync();
        (await DetailsAsync(admin, pending)).Request.Revision.ShouldBe(4);
        (await ActAsync(to, pending, 4, "Approve", grant)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ActAsync(admin, pending, 4, "Cancel")).EnsureSuccessStatusCode();
        (await ActAsync(admin, queued, 5, "Cancel")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Flow_expired_cover_loses_claim_queue_and_direct_access_and_requester_cannot_cover()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (a, emailA) = await _scenario.CreateUserAsync(admin, P.Approve, P.Delegate);
        var (b, emailB) = await _scenario.CreateUserAsync(admin);
        await ScopeAsync(admin, unit, a, P.Approve);
        await ScopeAsync(admin, unit, a, P.Delegate);
        await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/memberships",
            new { id = unit, userId = a, isPrimary = true, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        using var from = await _auth.CreateAuthenticatedClientAsync(emailA, TestConstants.DefaultPassword);
        using var to = await _auth.CreateAuthenticatedClientAsync(emailB, TestConstants.DefaultPassword);
        var version = await PostAsync(admin, "definitions", new SaveWorkflowVersionCommand(null, unit, "Pool",
            true, [new("Review", "Unit", unit, "مراجعة")]));
        await PostAsync(admin, "definitions/activate", new { id = version });
        var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(version, Guid.NewGuid(), "Paper", 12.750m,
            "OMR", new DateOnly(2031, 4, 1)));
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        var conflict = await PostAsync(from, "delegations", new GrantWorkflowDelegationCommand(unit,
            await ActorAsync(admin), P.Approve, DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1)));
        (await ActAsync(admin, id, 3, "Approve", conflict)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var end = DateTimeOffset.UtcNow.AddSeconds(5);
        var grant = await PostAsync(from, "delegations", new GrantWorkflowDelegationCommand(unit, b, P.Approve,
            end.AddMinutes(-1), end));
        (await ActAsync(to, id, 3, "Claim", grant)).EnsureSuccessStatusCode();
        var delay = end - DateTimeOffset.UtcNow;
        if (delay > TimeSpan.Zero) await Task.Delay(delay + TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);
        (await ActAsync(to, id, 4, "Approve", grant)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await to.GetAsync($"{Base}/requests/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await to.GetFromJsonAsync<List<WorkflowRequestDto>>($"{Base}/tasks"))!.ShouldNotContain(r => r.Id == id);
        (await DetailsAsync(admin, id)).Request.ClaimedBy.ShouldBeNull();
        (await ActAsync(from, id, 4, "Approve")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Flow_queue_pages_and_deadline_batches_preserve_order_and_uniqueness()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (a, email) = await _scenario.CreateUserAsync(admin, P.Approve);
        await ScopeAsync(admin, unit, a, P.Approve);
        await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/memberships",
            new { id = unit, userId = a, isPrimary = true, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        using var reviewer = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var path = await PathAsync(admin, unit, a, preventSelf: true);
        var start = new DateOnly(2041, 4, 1);
        var ids = new List<Guid>();
        for (int i = 50; i >= 0; i--)
        {
            var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(path, Guid.NewGuid(), "Paper",
                12.750m, "OMR", start.AddDays(i)));
            ids.Add(id);
        }
        // Draft creation, submission and purchase deadlines deliberately differ.
        var submitted = ids.Skip(1).Append(ids[0]).ToArray();
        foreach (var id in submitted)
            (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        ids.Reverse();
        var watch = Stopwatch.StartNew();
        var rows = new List<WorkflowRequestDto>();
        for (int page = 1; page <= 3; page++)
        {
            var batch = await reviewer.GetFromJsonAsync<List<WorkflowRequestDto>>($"{Base}/tasks?page={page}");
            batch!.Count.ShouldBe(page == 3 ? 1 : 25);
            rows.AddRange(batch);
        }
        rows.Select(row => row.Id).ShouldBe(ids);
        var pages = watch.ElapsedMilliseconds;
        foreach (var sort in new[] { "oldest", "newest" })
        {
            var ordered = new List<Guid>();
            for (int page = 1; page <= 3; page++)
            {
                var batch = await reviewer.GetFromJsonAsync<List<WorkflowRequestDto>>($"{Base}/tasks?page={page}&sort={sort}");
                batch!.Count.ShouldBe(page == 3 ? 1 : 25);
                ordered.AddRange(batch.Select(row => row.Id));
            }
            ordered.ShouldBe(sort == "oldest" ? submitted : submitted.Reverse().ToArray());
        }
        foreach (var unsupported in new[] { "priority", "Newest", "", "oldest&sort=newest" })
            (await reviewer.GetAsync($"{Base}/tasks?sort={unsupported}")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var lookup = factory.Services.CreateScope();
        var tenant = await lookup.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync("root");
        async Task Scan()
        {
            using var scope = factory.Services.CreateScope();
            var services = scope.ServiceProvider;
            services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            await ActivatorUtilities.CreateInstance<FlowDeadlineScanner>(services,
                new ScanClock(new DateTimeOffset(2041, 6, 1, 0, 0, 0, TimeSpan.Zero))).ScanAsync();
        }
        watch.Restart();
        await Task.WhenAll(Scan(), Scan());
        await Scan();
        var scans = watch.ElapsedMilliseconds;
        TestContext.Current.TestOutputHelper?.WriteLine($"51 purchases, 3 queue pages {pages} ms, 3 scans {scans} ms");
        using var read = factory.Services.CreateScope();
        read.ServiceProvider.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var db = read.ServiceProvider.GetRequiredService<WorkflowsDbContext>();
        var reminders = await db.Decisions.Where(d => ids.Contains(d.RequestId) && d.Action == "Remind")
            .Select(d => d.RequestId).ToListAsync();
        reminders.Count.ShouldBe(51);
        reminders.Distinct().Count().ShouldBe(51);
        (await db.Requests.CountAsync(r => ids.Contains(r.Id) && r.Status == "Pending")).ShouldBe(51);
    }
}
