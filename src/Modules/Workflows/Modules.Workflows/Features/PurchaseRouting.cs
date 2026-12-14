using GhaylFlow.Modules.Workflows.Contracts.v1;

namespace GhaylFlow.Modules.Workflows.Features;

public static class PurchaseRouting
{
    public static bool IsValid(PurchaseRule? rule) =>
        rule is null || (rule.Currency is { Length: 3 } && rule.Currency.All(c => c is >= 'A' and <= 'Z') &&
            (rule.Minimum.HasValue || rule.Below.HasValue) &&
            ValidLimit(rule.Minimum) && ValidLimit(rule.Below) &&
            (!rule.Minimum.HasValue || !rule.Below.HasValue || rule.Minimum < rule.Below));

    private static bool ValidLimit(decimal? value) =>
        !value.HasValue || (value is > 0 and <= 999999999999.999m && value.Value.Scale <= 3);

    public static int[] Select(IReadOnlyList<ApprovalStep> steps, decimal amount, string currency)
    {
        ArgumentNullException.ThrowIfNull(steps);
        return Select(steps.Select(s => s.When).ToArray(), amount, currency);
    }

    public static int[] Select(IReadOnlyList<PurchaseRule?> rules, decimal amount, string currency)
    {
        ArgumentNullException.ThrowIfNull(rules);
        // Retain original stage indices so decisions, leases and notices always refer to the pinned version.
        return rules.Select((rule, index) => (When: rule, index))
            .Where(s => s.When is null || (s.When.Currency == currency &&
                (!s.When.Minimum.HasValue || amount >= s.When.Minimum) &&
                (!s.When.Below.HasValue || amount < s.When.Below)))
            .Select(s => s.index).ToArray();
    }
}
