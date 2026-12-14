using GhaylFlow.Modules.Workflows.Contracts.v1;

namespace GhaylFlow.Modules.Workflows.Features;

public static class FlowDeadlines
{
    private static TimeZoneInfo Zone(ApprovalStep step) =>
        TimeZoneInfo.FindSystemTimeZoneById(step.TimeZone ?? "Asia/Muscat");

    public static DateOnly Today(DateTimeOffset now, ApprovalStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Zone(step)).DateTime);
    }

    public static DateTimeOffset Start(DateOnly date, ApprovalStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        var zone = Zone(step);
        var local = date.ToDateTime(TimeOnly.MinValue);
        // Some regions start daylight saving at midnight.
        while (zone.IsInvalidTime(local)) local = local.AddMinutes(1);
        // A repeated midnight begins with the larger UTC offset.
        if (zone.IsAmbiguousTime(local))
            return new DateTimeOffset(local, zone.GetAmbiguousTimeOffsets(local).Max()).ToUniversalTime();
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }
}
