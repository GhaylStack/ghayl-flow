using System.Text.Json;
using GhaylFlow.Modules.Workflows.Contracts.v1;
using GhaylFlow.Modules.Workflows.Domain;

namespace GhaylFlow.Modules.Workflows.Features;

internal static class WorkflowProjection
{
    internal static DefinitionVersionDto Definition(WorkflowDefinition d) => new(d.Id, d.FamilyId, d.Version,
        d.UnitId, d.Name, d.PreventSelfApproval, d.Active, ReadSteps(d.StepsJson));

    private static ApprovalStep[] ReadSteps(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.EnumerateArray().Select(element =>
        {
            var step = element.Deserialize<ApprovalStep>()!;
            return element.TryGetProperty("Reviewers", out var reviewers)
                ? step with { Reviewers = reviewers.Deserialize<Guid[]>() }
                : step;
        }).ToArray();
    }

    internal static WorkflowRequestDto Request(WorkflowRequest r) => new(r.Id, r.VersionId, r.UnitId, r.RequesterId,
        r.Subject, r.SourceType, r.SourceId, r.Status, r.Step, r.Revision, r.ClaimedBy, r.ClaimUntil, r.FirstApproval);
}
