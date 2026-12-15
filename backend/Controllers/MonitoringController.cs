using System.Security.Claims;
using ExamSphere.Api.Data;
using ExamSphere.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Controllers;

[ApiController, Authorize(Roles = "Administrator,Examiner"), Route("api/monitoring")]
public sealed class MonitoringController(AppDbContext db, ExamPresence presence, ILogger<MonitoringController> logger) : ControllerBase
{
    private Guid Me => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("exams")]
    public async Task<IActionResult> Exams()
    {
        var query = db.Exams.AsNoTracking().AsQueryable();
        if (User.IsInRole("Examiner")) query = query.Where(x => x.ExaminerId == Me);
        return Ok(await query.OrderByDescending(x => x.StartsUtc).Select(x => new { x.Id, x.Title, x.StartsUtc, x.EndsUtc }).ToListAsync());
    }

    [HttpGet("exams/{examId:int}")]
    public async Task<IActionResult> Exam(int examId)
    {
        var exam = await db.Exams.AsNoTracking().Include(x => x.Questions)
            .SingleOrDefaultAsync(x => x.Id == examId);
        if (exam is null) return NotFound();
        if (User.IsInRole("Examiner") && exam.ExaminerId != Me) return Forbid();

        var assignments = await db.ExamAssignments.AsNoTracking()
            .Where(x => x.ExamId == examId)
            .Join(db.Users, assignment => assignment.StudentId, user => user.Id,
                (assignment, user) => new { assignment.StudentId, studentEmail = user.Email })
            .ToListAsync();
        var attempts = await db.ExamAttempts.AsNoTracking().Where(x => x.ExamId == examId)
            .Include(x => x.Answers).ToListAsync();
        var now = DateTime.UtcNow;
        var students = assignments.Select(assignment =>
        {
            var attempt = attempts.Where(x => x.StudentId == assignment.StudentId)
                .OrderByDescending(x => x.StartedUtc).FirstOrDefault();
            var status = attempt is null ? "Not started"
                : attempt.SubmittedUtc is not null ? "Submitted"
                : attempt.DeadlineUtc <= now ? "Finalizing" : "Active";
            var answered = attempt?.Answers.Select(x => x.QuestionId).Distinct().Count() ?? 0;
            var totalQuestions = exam.Questions.Count;
            return new
            {
                assignment.StudentId,
                assignment.studentEmail,
                attemptId = attempt?.Id,
                status,
                isOnline = attempt is not null && status == "Active" && presence.IsOnline(attempt.Id),
                answeredQuestions = answered,
                totalQuestions,
                completionPercent = totalQuestions == 0 ? 0 : (int)Math.Round(100.0 * answered / totalQuestions),
                deadlineUtc = attempt?.DeadlineUtc,
                remainingSeconds = attempt is null || status != "Active" ? 0 : Math.Max(0, (long)(attempt.DeadlineUtc - now).TotalSeconds)
            };
        }).ToList();

        var response = new
        {
            exam.Id,
            exam.Title,
            exam.StartsUtc,
            exam.EndsUtc,
            totalAssignedStudents = students.Count,
            activeStudents = students.Count(x => x.status == "Active"),
            notStarted = students.Count(x => x.status == "Not started"),
            submitted = students.Count(x => x.status == "Submitted"),
            students
        };
        logger.LogDebug("Loaded live monitoring snapshot for exam {ExamId}", examId);
        return Ok(response);
    }
}
