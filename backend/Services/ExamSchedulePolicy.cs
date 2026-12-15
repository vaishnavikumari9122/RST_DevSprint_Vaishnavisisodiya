namespace ExamSphere.Api.Services;

/// <summary>Pure UTC scheduling rules shared by the API and deterministic boundary checks.</summary>
public static class ExamSchedulePolicy
{
    /// <summary>An exam is startable at its start instant and not startable at its end instant.</summary>
    public static bool IsWithinStartWindow(DateTime nowUtc, DateTime startsUtc, DateTime endsUtc) =>
        nowUtc >= startsUtc && nowUtc < endsUtc;

    public static DateTime GetAttemptDeadline(DateTime startedUtc, DateTime scheduledEndUtc, int? durationMinutes) =>
        durationMinutes is null
            ? scheduledEndUtc
            : new[] { scheduledEndUtc, startedUtc.AddMinutes(durationMinutes.Value) }.Min();
}
