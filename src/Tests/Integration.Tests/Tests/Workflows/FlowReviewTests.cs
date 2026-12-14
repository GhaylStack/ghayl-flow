using GhaylFlow.Modules.Workflows.Features;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using Integration.Tests.Infrastructure;
using Integration.Tests.Infrastructure.Extensions;
using P = GhaylFlow.Modules.Workflows.Contracts.WorkflowPermissions;

namespace Integration.Tests.Tests.Workflows;

public sealed partial class WorkflowTests
{
    [Theory]
    [InlineData("Approve", "Approved")]
    [InlineData("Reject", "Rejected")]
    public async Task Flow_two_distinct_reviewers_and_deadline_events(string decision, string status)
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (a, emailA) = await _scenario.CreateUserAsync(admin, P.Approve);
        var (b, emailB) = await _scenario.CreateUserAsync(admin, P.Approve);
        var (supervisor, supervisorEmail) = await _scenario.CreateUserAsync(admin, P.Approve);
        foreach (var user in new[] { a, b, supervisor }) await ScopeAsync(admin, unit, user, P.Approve);
        using var first = await _auth.CreateAuthenticatedClientAsync(emailA, TestConstants.DefaultPassword);
        using var second = await _auth.CreateAuthenticatedClientAsync(emailB, TestConstants.DefaultPassword);
        var version = await PostAsync(admin, "definitions", new SaveWorkflowVersionCommand(null, unit, "Procurement",
            true, [new("Review", "User", a, "مراجعة", b, supervisor)]));
        await PostAsync(admin, "definitions/activate", new { id = version });
        var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(version, Guid.NewGuid(), "Paper", 12.750m,
            "OMR", new DateOnly(2020, 1, 1)));
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        (await ActAsync(first, id, 3, "Escalate")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ActAsync(admin, id, 3, "Remind")).EnsureSuccessStatusCode();
        (await ActAsync(admin, id, 4, "Remind")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var monitor = await _auth.CreateAuthenticatedClientAsync(supervisorEmail, TestConstants.DefaultPassword);
        (await monitor.GetAsync($"{Base}/requests/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ActAsync(admin, id, 4, "Escalate")).EnsureSuccessStatusCode();
        (await DetailsAsync(monitor, id)).CanDecide.ShouldBeFalse();
        (await monitor.GetAsync($"{Base}/flow?requestId={id}")).EnsureSuccessStatusCode();
        (await ActAsync(monitor, id, 5, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ActAsync(admin, id, 5, "Remind")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ActAsync(admin, id, 5, "Escalate")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ActAsync(first, id, 5, "Approve")).EnsureSuccessStatusCode();
        (await DetailsAsync(admin, id)).Request.FirstApproval.ShouldBe(a);
        (await ActAsync(first, id, 6, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ActAsync(second, id, 6, decision)).EnsureSuccessStatusCode();
        var result = await DetailsAsync(admin, id);
        result.Request.Status.ShouldBe(status);
        result.History.Count.ShouldBe(7);
        result.History[^1].ActorId.ShouldBe(b);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Flow_group_claim_has_one_winner_and_can_be_released(bool revokeMembership)
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (a, emailA) = await _scenario.CreateUserAsync(admin, P.Approve);
        var (b, emailB) = await _scenario.CreateUserAsync(admin, P.Approve);
        var members = new Dictionary<Guid, Guid>();
        foreach (var user in new[] { a, b })
        {
            await ScopeAsync(admin, unit, user, P.Approve);
            members[user] = await OrganizationScenario.PostIdAsync(admin, $"units/{unit}/memberships",
                new { id = unit, userId = user, isPrimary = true, validFromUtc = DateTimeOffset.UtcNow.AddDays(-1) });
        }
        using var first = await _auth.CreateAuthenticatedClientAsync(emailA, TestConstants.DefaultPassword);
        using var second = await _auth.CreateAuthenticatedClientAsync(emailB, TestConstants.DefaultPassword);
        var path = await PostAsync(admin, "definitions", new SaveWorkflowVersionCommand(null, unit, "Pool",
            true, [new("Review", "Unit", unit, "مراجعة")]));
        await PostAsync(admin, "definitions/activate", new { id = path });
        var id = await DraftAsync(admin, path);
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        var responses = await Task.WhenAll(ActAsync(first, id, 3, "Claim"), ActAsync(second, id, 3, "Claim"));
        responses.Count(x => x.IsSuccessStatusCode).ShouldBe(1);
        var winner = responses[0].IsSuccessStatusCode ? first : second;
        var other = winner == first ? second : first;
        (await ActAsync(other, id, 4, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        if (revokeMembership)
        {
            var member = members[winner == first ? a : b];
            (await admin.PostAsync($"/api/v1/organizations/units/{unit}/memberships/{member}/end", null)).EnsureSuccessStatusCode();
            (await ActAsync(winner, id, 4, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await winner.GetAsync($"{Base}/requests/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await DetailsAsync(admin, id)).Request.ClaimedBy.ShouldBeNull();
            (await other.GetFromJsonAsync<List<WorkflowRequestDto>>($"{Base}/tasks?page=1"))!
                .ShouldContain(x => x.Id == id && x.ClaimedBy == null);
            (await ActAsync(other, id, 4, "Claim")).EnsureSuccessStatusCode();
        }
        else
        {
            (await ActAsync(winner, id, 4, "Release")).EnsureSuccessStatusCode();
        }
        var decisions = await Task.WhenAll(ActAsync(other, id, 5, "Approve"), ActAsync(other, id, 5, "Reject"));
        decisions.Count(x => x.IsSuccessStatusCode).ShouldBe(1);
        decisions.Count(x => x.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        var final = await DetailsAsync(admin, id);
        final.Request.Status.ShouldBe(decisions[0].IsSuccessStatusCode ? "Approved" : "Rejected");
        final.Request.Revision.ShouldBe(6);
        final.History.Count(h => h.Action is "Approve" or "Reject").ShouldBe(1);
    }

    [Fact]
    public async Task Flow_only_owner_can_revise_and_requeue_with_original_submission_preserved()
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var unit = await NewUnitAsync(admin);
        var (a, emailA) = await _scenario.CreateUserAsync(admin, P.Approve);
        var (b, emailB) = await _scenario.CreateUserAsync(admin, P.Approve);
        await ScopeAsync(admin, unit, a, P.Approve);
        using var first = await _auth.CreateAuthenticatedClientAsync(emailA, TestConstants.DefaultPassword);
        using var second = await _auth.CreateAuthenticatedClientAsync(emailB, TestConstants.DefaultPassword);
        var path = new SaveWorkflowVersionCommand(null, unit, "Review", true,
            [new("Manager", "User", a, "المدير"), new("Finance", "User", b, "المالية")]);
        (await admin.PostAsJsonAsync($"{Base}/definitions", path)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await ScopeAsync(admin, unit, b, P.Approve);
        var version = await PostAsync(admin, "definitions", path);
        await PostAsync(admin, "definitions/activate", new { id = version });
        var command = new CreatePurchaseCommand(version, Guid.NewGuid(), "Paper", 12.750m, "OMR", new DateOnly(2031, 1, 1));
        var id = await PostAsync(admin, "flow", command);
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        (await ActAsync(second, id, 3, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ActAsync(first, id, 3, "Approve")).EnsureSuccessStatusCode();
        (await second.PostAsJsonAsync($"{Base}/requests/act", new ActOnWorkflowCommand(id, 4, "Return", " ", null)))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ActAsync(second, id, 4, "Return")).EnsureSuccessStatusCode();
        (await ActAsync(admin, id, 5, "Submit")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var revise = new ActOnWorkflowCommand(id, 5, "Revise", null, null, new("Recycled paper", 12.751m, "OMR", command.Due));
        (await second.PostAsJsonAsync($"{Base}/requests/act", revise)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.PostAsJsonAsync($"{Base}/requests/act", revise with
        {
            Correction = new PurchaseValues("Paper", 12.7500m, "OMR", command.Due)
        })).StatusCode.ShouldBeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.UnprocessableEntity);
        await PostAsync(admin, "requests/act", revise);
        (await PostAsync(admin, "flow", command)).ShouldBe(id);
        (await admin.PostAsJsonAsync($"{Base}/flow", command with { Amount = 12.751m })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ActAsync(admin, id, 6, "Submit")).EnsureSuccessStatusCode();
        var result = await DetailsAsync(admin, id);
        result.Request.Step.ShouldBe(0);
        result.Request.Subject.ShouldBe("Recycled paper");
        result.History.Single(h => h.Action == "Revise").PriorPurchase!.ShouldContain("Paper");
        (await ActAsync(second, id, 4, "Approve")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await first.GetFromJsonAsync<List<WorkflowRequestDto>>($"{Base}/tasks?page=1"))!
            .ShouldContain(x => x.Id == id && x.Due == command.Due);
    }

    [Fact]
    public async Task Flow_scheduler_retries_share_one_reminder_and_one_escalation()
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
        var version = await PostAsync(admin, "definitions", new SaveWorkflowVersionCommand(null, unit, "Deadlines", true,
            [new("Manager", "User", a, "المدير", EscalationId: b)]));
        await PostAsync(admin, "definitions/activate", new { id = version });
        var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(version, Guid.NewGuid(), "Paper", 12.750m,
            "OMR", new DateOnly(2020, 1, 1)));
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        async Task Scan()
        {
            using var scope = factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<FlowDeadlineJob>().RunAsync();
        }
        await Task.WhenAll(Scan(), Scan());
        await Scan();
        var result = await DetailsAsync(admin, id);
        result.History.Count(h => h.Action == "Remind").ShouldBe(1);
        result.History.Count(h => h.Action == "Escalate").ShouldBe(1);
        result.Request.Status.ShouldBe("Pending");
        (await ActAsync(reviewer, id, 5, "Approve")).EnsureSuccessStatusCode();
        await Scan();
        (await DetailsAsync(admin, id)).Request.Revision.ShouldBe(6);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Flow_cannot_queue_a_purchase_requiring_its_requesters_vote(bool secondSeat)
    {
        using var admin = await _auth.CreateRootAdminClientAsync();
        var actor = await ActorAsync(admin);
        var unit = await NewUnitAsync(admin);
        var (other, _) = await _scenario.CreateUserAsync(admin, P.Approve);
        await ScopeAsync(admin, unit, other, P.Approve);
        var stage = new ApprovalStep("Finance", "User", secondSeat ? other : actor, "المالية", CoReviewerId: secondSeat ? actor : null);
        var version = await PostAsync(admin, "definitions", new SaveWorkflowVersionCommand(null, unit, "Review", true,
            [new("Manager", "User", other, "المدير"), stage]));
        await PostAsync(admin, "definitions/activate", new { id = version });
        var id = await PostAsync(admin, "flow", new CreatePurchaseCommand(version, Guid.NewGuid(), "Paper", 12.750m,
            "OMR", new DateOnly(2031, 1, 1)));
        (await ActAsync(admin, id, 1, "Submit")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await DetailsAsync(admin, id)).Request.Status.ShouldBe("Draft");
        (await DetailsAsync(admin, id)).History.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Flow_revoking_delegation_releases_its_claim_immediately()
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
        var path = await PostAsync(admin, "definitions", new SaveWorkflowVersionCommand(null, unit, "Pool",
            true, [new("Review", "Unit", unit, "مراجعة")]));
        await PostAsync(admin, "definitions/activate", new { id = path });
        var id = await DraftAsync(admin, path);
        var end = DateTimeOffset.UtcNow.AddMinutes(3);
        var grant = await PostAsync(from, "delegations", new GrantWorkflowDelegationCommand(unit, b, P.Approve,
            DateTimeOffset.UtcNow.AddMinutes(-1), end));
        (await ActAsync(admin, id, 1, "Submit")).EnsureSuccessStatusCode();
        (await ActAsync(to, id, 3, "Claim", grant)).EnsureSuccessStatusCode();
        (await DetailsAsync(admin, id)).Request.ClaimUntil!.Value.ShouldBeLessThanOrEqualTo(end);
        await PostAsync(from, "delegations/revoke", new { id = grant });
        var released = await DetailsAsync(admin, id);
        released.Request.ClaimedBy.ShouldBeNull();
        released.History[^1].Action.ShouldBe("Release");
        (await ActAsync(to, id, 5, "Approve", grant)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ActAsync(from, id, 5, "Approve")).EnsureSuccessStatusCode();
    }
}
