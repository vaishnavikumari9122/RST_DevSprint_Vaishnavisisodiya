using System.Security.Claims;
using ExamSphere.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Controllers;

[ApiController, Authorize(Roles = "Administrator,Examiner"), Route("api/analytics")]
public sealed class AnalyticsController(AppDbContext db) : ControllerBase
{
    private Guid Me => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Summary()
    {
        var exams = db.Exams.AsNoTracking().AsQueryable();
        if (User.IsInRole("Examiner")) exams = exams.Where(x => x.ExaminerId == Me);
        var examIds = await exams.Select(x => x.Id).ToListAsync();
        var activity = db.ActivityLogs.AsNoTracking().Where(x => examIds.Contains(x.ExamId));

        var eventCounts = await activity.GroupBy(x => x.EventType)
            .Select(g => new { Type = g.Key, Count = g.Count() }).ToListAsync();
        int Count(params string[] types) => eventCounts.Where(x => types.Contains(x.Type)).Sum(x => x.Count);
        var activityDistribution = new
        {
            copy = Count("Copy"),
            paste = Count("Paste"),
            tabSwitching = Count("TabSwitch", "Tab Switching"),
            fullscreenExit = Count("FullscreenExit", "Fullscreen Exit"),
            focusLoss = Count("FocusLoss", "Focus Loss"),
            rightClick = Count("ContextMenu", "RightClick"),
            total = eventCounts.Sum(x => x.Count)
        };

        var perAttempt = await activity.GroupBy(x => new { x.StudentId, x.ExamId, x.AttemptId })
            .Select(g => new
            {
                g.Key.AttemptId,
                Copy = g.Count(x => x.EventType == "Copy"),
                Paste = g.Count(x => x.EventType == "Paste"),
                Tabs = g.Count(x => x.EventType == "TabSwitch" || x.EventType == "Tab Switching"),
                Fullscreen = g.Count(x => x.EventType == "FullscreenExit" || x.EventType == "Fullscreen Exit"),
                Focus = g.Count(x => x.EventType == "FocusLoss" || x.EventType == "Focus Loss"),
                RightClick = g.Count(x => x.EventType == "ContextMenu" || x.EventType == "RightClick")
            }).ToDictionaryAsync(x => x.AttemptId);
        var attempts = await db.ExamAttempts.AsNoTracking().Where(x => examIds.Contains(x.ExamId))
            .Select(x => x.Id).ToListAsync();
        var riskCounts = new Dictionary<string, int> { ["Low"] = 0, ["Medium"] = 0, ["High"] = 0 };
        foreach (var attemptId in attempts)
        {
            perAttempt.TryGetValue(attemptId, out var events);
            var clipboard = Math.Min(35, ((events?.Copy ?? 0) + (events?.Paste ?? 0)) * 3);
            var attention = Math.Min(45, Math.Max(events?.Tabs ?? 0, Math.Max(events?.Fullscreen ?? 0, events?.Focus ?? 0)) * 9);
            var rightClick = Math.Min(20, (events?.RightClick ?? 0) * 5);
            var score = Math.Min(100, clipboard + attention + rightClick);
            var category = score >= 60 ? "High" : score >= 30 ? "Medium" : "Low";
            riskCounts[category]++;
        }

        var completion = await exams.OrderBy(x => x.Title).Select(x => new
        {
            x.Id,
            x.Title,
            assigned = db.ExamAssignments.Count(a => a.ExamId == x.Id),
            started = db.ExamAssignments.Count(a => a.ExamId == x.Id && db.ExamAttempts.Any(t => t.ExamId == x.Id && t.StudentId == a.StudentId)),
            submitted = db.ExamAssignments.Count(a => a.ExamId == x.Id && db.ExamAttempts.Any(t => t.ExamId == x.Id && t.StudentId == a.StudentId && t.SubmittedUtc != null))
        }).ToListAsync();
        var resultCounts = await db.ExamResults.AsNoTracking().Where(x => examIds.Contains(x.ExamId))
            .GroupBy(x => x.Passed).Select(g => new { Passed = g.Key, Count = g.Count() }).ToListAsync();

        return Ok(new
        {
            activityDistribution,
            riskCategories = riskCounts,
            completion,
            performance = new
            {
                passed = resultCounts.Where(x => x.Passed).Sum(x => x.Count),
                failed = resultCounts.Where(x => !x.Passed).Sum(x => x.Count)
            }
        });
    }
}
