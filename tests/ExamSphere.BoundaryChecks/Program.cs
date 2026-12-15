using ExamSphere.Api.Services;

static void Check(bool actual, bool expected, string name)
{
    if (actual != expected) throw new InvalidOperationException($"{name}: expected {expected}, got {actual}");
    Console.WriteLine($"PASS {name}");
}

var start = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
var end = start.AddHours(1);
Check(ExamSchedulePolicy.IsWithinStartWindow(start.AddTicks(-1), start, end), false, "one tick before start is rejected");
Check(ExamSchedulePolicy.IsWithinStartWindow(start, start, end), true, "exact start instant is accepted");
Check(ExamSchedulePolicy.IsWithinStartWindow(start.AddTicks(1), start, end), true, "one tick after start is accepted");
Check(ExamSchedulePolicy.IsWithinStartWindow(end.AddTicks(-1), start, end), true, "one tick before end is accepted");
Check(ExamSchedulePolicy.IsWithinStartWindow(end, start, end), false, "exact end instant is rejected");
Check(ExamSchedulePolicy.IsWithinStartWindow(end.AddTicks(1), start, end), false, "one tick after end is rejected");
Check(ExamSchedulePolicy.GetAttemptDeadline(start, end, null) == end, true, "no duration uses scheduled end");
Check(ExamSchedulePolicy.GetAttemptDeadline(start, end, 30) == start.AddMinutes(30), true, "individual duration caps scheduled window");
Check(ExamSchedulePolicy.GetAttemptDeadline(start, end, 90) == end, true, "scheduled end caps longer individual duration");
Console.WriteLine("PASS all 9 UTC scheduling boundary checks");
