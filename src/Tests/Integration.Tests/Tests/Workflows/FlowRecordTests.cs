using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;

namespace Integration.Tests.Tests.Workflows;

public sealed partial class WorkflowTests
{
    [Fact]
    public async Task Flow_draft_retries_are_atomic_and_foreign_tenants_cannot_access_the_record()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (reviewer, _) = await _scenario.CreateUserAsync(admin, P.Approve);
        await ScopeAsync(admin, unit, reviewer, P.Approve);
        var path = await PathAsync(admin, unit, reviewer, preventSelf: true);
        var command = new CreatePurchaseCommand(path, Guid.NewGuid(), "Synthetic", 12.750m, "OMR", new DateOnly(2031, 4, 3));
        var ids = await Task.WhenAll(PostAsync(admin, "flow", command), PostAsync(admin, "flow", command));
        ids[0].ShouldBe(ids[1]);
        (await admin.PostAsJsonAsync($"{Base}/flow", command with { Amount = 12.751m }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        foreach (decimal invalid in new[] { 0m, 12.7500m })
        {
            var response = await admin.PostAsJsonAsync($"{Base}/flow", command with { SubmissionKey = Guid.NewGuid(), Amount = invalid });
            response.StatusCode.ShouldBeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.UnprocessableEntity);
        }
        var url = $"{Base}/flow?requestId={ids[0]}";
        var rows = await admin.GetFromJsonAsync<List<PurchaseDto>>(url);
        rows!.Single().Request.Status.ShouldBe("Draft");
        admin.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        (await PostAsync(admin, "flow", command)).ShouldBe(ids[0]);
        (await admin.PostAsJsonAsync($"{Base}/flow", command with { Subject = "Another" }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        admin.DefaultRequestHeaders.Remove("Idempotency-Key");
        (await admin.PostAsJsonAsync($"{Base}/requests", new CreateWorkflowRequestCommand(path, "Spoof", "GhaylFlow", "X")))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ActAsync(admin, ids[0], 1, "Submit")).EnsureSuccessStatusCode();
        (await ActAsync(admin, ids[0], 3, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var tenant = "wf" + Guid.NewGuid().ToString("N")[..10];
        string email = tenant + "@example.com";
        (await admin.PostAsJsonAsync(TestConstants.TenantsBasePath, new { id = tenant, name = tenant, adminEmail = email,
            adminPassword = TestConstants.DefaultPassword, issuer = tenant })).EnsureSuccessStatusCode();
        await TenantProvisioningWait.WaitForProvisioningAsync(admin, tenant);
        using var other = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenant);
        (await other.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await other.PostAsJsonAsync($"{Base}/flow", command)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Flow_reviewer_can_read_and_approve_only_after_submission()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (reviewerId, email) = await _scenario.CreateUserAsync(admin, P.Approve);
        await ScopeAsync(admin, unit, reviewerId, P.Approve);
        using var reviewer = await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword);
        var path = await PathAsync(admin, unit, reviewerId, preventSelf: true);
        var command = new CreatePurchaseCommand(path, Guid.NewGuid(), "Synthetic", 12.750m, "OMR", new DateOnly(2031, 4, 3));
        var id = await PostAsync(admin, "flow", command);
        var url = $"{Base}/flow?requestId={id}";
        (await reviewer.GetAsync(url)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        var record = (await reviewer.GetFromJsonAsync<List<PurchaseDto>>(url))!.Single();
        record.Request.Status.ShouldBe("Pending");
        record.Amount.ShouldBe(command.Amount);
        (await reviewer.PostAsJsonAsync($"{Base}/requests/act", new ActOnWorkflowCommand(id, 3, "Reject", null, null)))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ActAsync(reviewer, id, 3, "Approve")).EnsureSuccessStatusCode();
        (await DetailsAsync(admin, id)).Request.Status.ShouldBe("Approved");
        (await ActAsync(reviewer, id, 3, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }
}
