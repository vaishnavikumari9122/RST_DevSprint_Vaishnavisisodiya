using System.Security.Claims;
using ExamSphere.Api.Data;
using ExamSphere.Api.Hubs;
using ExamSphere.Api.Models;
using ExamSphere.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Controllers;
[ApiController, Authorize, Route("api")]
public sealed class CoreController(AppDbContext db, UserManager<AppUser> users, AttemptFinalizer finalizer, IHubContext<MonitoringHub> monitorHub) : ControllerBase
{
    Guid Me => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public record UserDto(string Email, string Password, string Role);
    public record UserUpdateDto(string Email, string Role, bool Active);
    public record SubjectDto(string Name, string Description);
    public record QuestionDto(int SubjectId, string Text, string A, string B, string C, string D, char Correct, int Marks, string Difficulty);
    public record ExamDto(string Title, string Description, int SubjectId, int PassingMarks, DateTime StartsUtc, DateTime EndsUtc, int? DurationMinutes, List<int> QuestionIds, List<Guid> StudentIds, bool IsPublished = true);
    public record AnswerDto(char Choice);
    static readonly HashSet<string> SupportedActivityEvents = new(StringComparer.Ordinal)
        { "TabSwitch", "FocusLoss", "FullscreenExit", "Copy", "Paste", "ContextMenu" };
    [HttpGet("users"), Authorize(Roles = "Administrator,Examiner")] public async Task<IActionResult> Users() { var q = users.Users.AsQueryable(); if (User.IsInRole("Examiner")) { var students = await users.GetUsersInRoleAsync("Student"); var ids = students.Select(u => u.Id).ToHashSet(); q = q.Where(u => ids.Contains(u.Id)); } var list = await q.ToListAsync(); var result = new List<object>(); foreach (var u in list) result.Add(new { id = u.Id, email = u.Email, active = u.IsActive, role = (await users.GetRolesAsync(u)).FirstOrDefault() ?? "Student" }); return Ok(result); }
    [HttpPost("users"), Authorize(Roles = "Administrator")] public async Task<IActionResult> CreateUser(UserDto d) { if (!new[] { "Administrator", "Examiner", "Student" }.Contains(d.Role)) return BadRequest("Unknown role."); var u = new AppUser { UserName = d.Email, Email = d.Email }; var x = await users.CreateAsync(u, d.Password); if (!x.Succeeded) return BadRequest(x.Errors); await users.AddToRoleAsync(u, d.Role); return Ok(new { id = u.Id, email = u.Email }); }
    [HttpPut("users/{id:guid}"), Authorize(Roles = "Administrator")] public async Task<IActionResult> UpdateUser(Guid id, UserUpdateDto d) { if (!new[] { "Administrator", "Examiner", "Student" }.Contains(d.Role)) return BadRequest("Unknown role."); var u = await users.FindByIdAsync(id.ToString()); if (u == null) return NotFound(); u.Email = d.Email; u.UserName = d.Email; u.IsActive = d.Active; var result = await users.UpdateAsync(u); if (!result.Succeeded) return BadRequest(result.Errors); var old = await users.GetRolesAsync(u); await users.RemoveFromRolesAsync(u, old); await users.AddToRoleAsync(u, d.Role); return Ok(new { id = u.Id, email = u.Email, active = u.IsActive, role = d.Role }); }
    [HttpPut("users/{id:guid}/deactivate"), Authorize(Roles = "Administrator")] public async Task<IActionResult> Deactivate(Guid id) { var u = await users.FindByIdAsync(id.ToString()); if (u == null) return NotFound(); u.IsActive = false; await users.UpdateAsync(u); return NoContent(); }
    [HttpGet("subjects")] public async Task<IActionResult> Subjects() => Ok(await db.Subjects.ToListAsync());
    [HttpPost("subjects"), Authorize(Roles = "Administrator,Examiner")] public async Task<IActionResult> AddSubject(SubjectDto d) { var s = new Subject { Name = d.Name, Description = d.Description }; db.Subjects.Add(s); await db.SaveChangesAsync(); return Ok(s); }
    [HttpPut("subjects/{id:int}"), Authorize(Roles = "Administrator,Examiner")] public async Task<IActionResult> EditSubject(int id, SubjectDto d) { var s = await db.Subjects.FindAsync(id); if (s == null) return NotFound(); s.Name = d.Name; s.Description = d.Description; await db.SaveChangesAsync(); return Ok(s); }
    [HttpDelete("subjects/{id:int}"), Authorize(Roles = "Administrator")] public async Task<IActionResult> DeleteSubject(int id) { var s = await db.Subjects.FindAsync(id); if (s == null) return NotFound(); db.Subjects.Remove(s); await db.SaveChangesAsync(); return NoContent(); }
    [HttpGet("questions"), Authorize(Roles = "Administrator,Examiner")] public async Task<IActionResult> Questions() => Ok(await db.Questions.Include(q => q.Subject).ToListAsync());
    static bool IsQuestionValid(QuestionDto d) => d.SubjectId > 0 && !string.IsNullOrWhiteSpace(d.Text) && d.Text.Length <= 1000 && new[] { d.A, d.B, d.C, d.D }.All(x => !string.IsNullOrWhiteSpace(x) && x.Length <= 300) && "ABCD".Contains(char.ToUpperInvariant(d.Correct)) && d.Marks is >= 1 and <= 100 && new[] { "Easy", "Medium", "Hard" }.Contains(d.Difficulty);
    [HttpPost("questions"), Authorize(Roles = "Administrator,Examiner")] public async Task<IActionResult> AddQuestion(QuestionDto d) { if (!IsQuestionValid(d) || !await db.Subjects.AnyAsync(s => s.Id == d.SubjectId)) return BadRequest("MCQs require a valid subject, prompt, four options, one correct answer and valid difficulty/marks."); var q = new Question { SubjectId = d.SubjectId, Text = d.Text, A = d.A, B = d.B, C = d.C, D = d.D, Correct = char.ToUpperInvariant(d.Correct), Marks = d.Marks, Difficulty = d.Difficulty }; db.Questions.Add(q); await db.SaveChangesAsync(); return Ok(new { id = q.Id }); }
    [HttpPut("questions/{id:int}"), Authorize(Roles = "Administrator,Examiner")]
    public async Task<IActionResult> EditQuestion(int id, QuestionDto d)
    {
        if (!IsQuestionValid(d) || !await db.Subjects.AnyAsync(s => s.Id == d.SubjectId))
            return BadRequest("MCQs require a valid subject, prompt, four options, one correct answer and valid difficulty/marks.");

        var q = await db.Questions.FindAsync(id);
        if (q == null) return NotFound();

        var isUsedByExam = await db.ExamQuestions.AnyAsync(x => x.QuestionId == id);
        var isUnchanged = q.SubjectId == d.SubjectId
            && q.Text == d.Text && q.A == d.A && q.B == d.B && q.C == d.C && q.D == d.D
            && q.Correct == char.ToUpperInvariant(d.Correct)
            && q.Marks == d.Marks && q.Difficulty == d.Difficulty;
        if (isUsedByExam && !isUnchanged)
            return Conflict("This question is linked to an examination and cannot be changed. Create a new question to preserve exam history.");

        q.SubjectId = d.SubjectId; q.Text = d.Text; q.A = d.A; q.B = d.B; q.C = d.C; q.D = d.D;
        q.Correct = char.ToUpperInvariant(d.Correct); q.Marks = d.Marks; q.Difficulty = d.Difficulty;
        await db.SaveChangesAsync();
        return Ok(new { id = q.Id });
    }

    [HttpDelete("questions/{id:int}"), Authorize(Roles = "Administrator,Examiner")]
    public async Task<IActionResult> DeleteQuestion(int id)
    {
        var q = await db.Questions.FindAsync(id);
        if (q == null) return NotFound();
        if (await db.ExamQuestions.AnyAsync(x => x.QuestionId == id))
            return Conflict("This question is linked to an examination and cannot be deleted.");
        db.Questions.Remove(q);
        await db.SaveChangesAsync();
        return NoContent();
    }
    [HttpPost("exams"), Authorize(Roles = "Administrator,Examiner")]
    public async Task<IActionResult> AddExam(ExamDto d)
    {
        if (d.EndsUtc <= d.StartsUtc || d.PassingMarks < 0 || d.DurationMinutes is <= 0 || d.QuestionIds.Count == 0 || d.StudentIds.Count == 0)
            return BadRequest("Invalid schedule, marks, duration, questions or assignments.");
        var selected = await db.Questions.Where(q => d.QuestionIds.Contains(q.Id) && q.SubjectId == d.SubjectId).Select(q => new { q.Id, q.Marks }).ToListAsync();
        if (selected.Count != d.QuestionIds.Distinct().Count()) return BadRequest("Questions must belong to selected subject.");
        if (d.PassingMarks > selected.Sum(q => q.Marks)) return BadRequest("Passing marks cannot exceed the exam total.");
        var studentIds = (await users.GetUsersInRoleAsync("Student")).Select(u => u.Id).ToHashSet();
        if (d.StudentIds.Distinct().Any(id => !studentIds.Contains(id))) return BadRequest("Assignments must reference student accounts.");
        var e = new Exam { Title = d.Title, Description = d.Description, SubjectId = d.SubjectId, PassingMarks = d.PassingMarks, StartsUtc = DateTime.SpecifyKind(d.StartsUtc, DateTimeKind.Utc), EndsUtc = DateTime.SpecifyKind(d.EndsUtc, DateTimeKind.Utc), DurationMinutes = d.DurationMinutes, IsPublished = d.IsPublished, ExaminerId = Me };
        e.Questions = selected.Select(q => new ExamQuestion { QuestionId = q.Id }).ToList();
        e.Assignments = d.StudentIds.Distinct().Select(id => new ExamAssignment { StudentId = id }).ToList();
        db.Exams.Add(e);
        await db.SaveChangesAsync();
        return Ok(new { id = e.Id });
    }
    [HttpGet("exams"), Authorize(Roles = "Administrator,Examiner")] public async Task<IActionResult> Exams() { var q = db.Exams.Include(e => e.Subject).Include(e => e.Assignments).AsQueryable(); if (User.IsInRole("Examiner")) q = q.Where(e => e.ExaminerId == Me); return Ok(await q.Select(e => new { id = e.Id, e.Title, e.StartsUtc, e.EndsUtc, e.IsPublished, e.ResultsPublished, assigned = e.Assignments.Count, participated = db.ExamAttempts.Count(a => a.ExamId == e.Id) }).ToListAsync()); }
    [HttpPut("exams/{id:int}/publish"), Authorize(Roles = "Administrator,Examiner")] public async Task<IActionResult> Publish(int id, [FromBody] bool published) { var e = await db.Exams.FindAsync(id); if (e == null) return NotFound(); if (User.IsInRole("Examiner") && e.ExaminerId != Me) return Forbid(); e.IsPublished = published; await db.SaveChangesAsync(); return Ok(new { id = e.Id, e.IsPublished }); }
    [HttpPut("exams/{id:int}/results/publish"), Authorize(Roles = "Administrator,Examiner")] public async Task<IActionResult> PublishResults(int id, [FromBody] bool published) { var e = await db.Exams.FindAsync(id); if (e == null) return NotFound(); if (User.IsInRole("Examiner") && e.ExaminerId != Me) return Forbid(); e.ResultsPublished = published; await db.SaveChangesAsync(); return Ok(new { id = e.Id, e.ResultsPublished }); }
    [HttpGet("student/exams"), Authorize(Roles = "Student")] public async Task<IActionResult> StudentExams() => Ok(await db.ExamAssignments.Where(a => a.StudentId == Me && a.Exam!.IsPublished).Select(a => new { id = a.ExamId, a.Exam!.Title, a.Exam.Description, a.Exam.StartsUtc, a.Exam.EndsUtc, a.Exam.DurationMinutes, attempt = db.ExamAttempts.Where(x => x.ExamId == a.ExamId && x.StudentId == Me).OrderByDescending(x => x.StartedUtc).Select(x => new { id = x.Id, x.DeadlineUtc, x.SubmittedUtc }).FirstOrDefault() }).ToListAsync());
    [HttpPost("exams/{id:int}/start"), Authorize(Roles = "Student")] public async Task<IActionResult> Start(int id) { var e = await db.Exams.Include(x => x.Questions).ThenInclude(q => q.Question).SingleOrDefaultAsync(x => x.Id == id && x.IsPublished); var now = DateTime.UtcNow; if (e == null || !await db.ExamAssignments.AnyAsync(a => a.ExamId == id && a.StudentId == Me)) return NotFound(); if (now < e.StartsUtc || now >= e.EndsUtc) return BadRequest("Exam is outside its scheduled window."); var existing = await db.ExamAttempts.Include(a => a.Answers).FirstOrDefaultAsync(a => a.ExamId == id && a.StudentId == Me && a.SubmittedUtc == null); if (existing != null) { if (existing.DeadlineUtc <= now) { await finalizer.FinalizeAsync(existing, now); return BadRequest("Attempt expired."); } return Ok(new { id = existing.Id, deadlineUtc = existing.DeadlineUtc, serverUtc = now, answers = existing.Answers.Select(x => new { questionId = x.QuestionId, choice = x.Choice }), questions = e.Questions.Select(q => new { id = q.QuestionId, text = q.Question!.Text, options = new[] { q.Question.A, q.Question.B, q.Question.C, q.Question.D }, marks = q.Question.Marks }) }); } var deadline = e.DurationMinutes.HasValue ? new[] { e.EndsUtc, now.AddMinutes(e.DurationMinutes.Value) }.Min() : e.EndsUtc; var a = new ExamAttempt { ExamId = id, StudentId = Me, StartedUtc = now, DeadlineUtc = deadline }; db.ExamAttempts.Add(a); await db.SaveChangesAsync(); return Ok(new { id = a.Id, deadlineUtc = deadline, serverUtc = now, questions = e.Questions.Select(q => new { id = q.QuestionId, text = q.Question!.Text, options = new[] { q.Question.A, q.Question.B, q.Question.C, q.Question.D }, marks = q.Question.Marks }) }); }
    [HttpGet("attempts/{id:guid}")][Authorize(Roles = "Student")] public async Task<IActionResult> Restore(Guid id) { var a = await db.ExamAttempts.Include(x => x.Exam)!.ThenInclude(e => e!.Questions).ThenInclude(q => q.Question).Include(x => x.Answers).SingleOrDefaultAsync(x => x.Id == id && x.StudentId == Me); if (a == null) return NotFound(); var now = DateTime.UtcNow; if (a.SubmittedUtc == null && a.DeadlineUtc <= now) { await finalizer.FinalizeAsync(a, now); return BadRequest("Attempt expired and finalized."); } return Ok(new { id = a.Id, a.DeadlineUtc, a.SubmittedUtc, serverUtc = now, questions = a.Exam!.Questions.Select(q => new { id = q.QuestionId, text = q.Question!.Text, options = new[] { q.Question.A, q.Question.B, q.Question.C, q.Question.D } }), answers = a.Answers.Select(x => new { questionId = x.QuestionId, choice = x.Choice, updatedUtc = x.UpdatedUtc }) }); }
    [HttpPut("attempts/{id:guid}/answers/{qid:int}"), Authorize(Roles = "Student")] public async Task<IActionResult> Answer(Guid id, int qid, AnswerDto d) { var a = await db.ExamAttempts.Include(x => x.Exam)!.ThenInclude(e => e!.Questions).SingleOrDefaultAsync(x => x.Id == id && x.StudentId == Me); var now = DateTime.UtcNow; if (a == null) return NotFound(); if (a.SubmittedUtc != null || now >= a.DeadlineUtc) { await finalizer.FinalizeAsync(a, now); return Conflict("Attempt is finalized or expired."); } if (!"ABCD".Contains(char.ToUpperInvariant(d.Choice)) || !a.Exam!.Questions.Any(q => q.QuestionId == qid)) return BadRequest(); var ans = await db.StudentAnswers.SingleOrDefaultAsync(x => x.AttemptId == id && x.QuestionId == qid); if (ans == null) db.StudentAnswers.Add(new StudentAnswer { AttemptId = id, QuestionId = qid, Choice = char.ToUpperInvariant(d.Choice), UpdatedUtc = now }); else { ans.Choice = char.ToUpperInvariant(d.Choice); ans.UpdatedUtc = now; } await db.SaveChangesAsync(); var answered = await db.StudentAnswers.Where(x => x.AttemptId == id).Select(x => x.QuestionId).Distinct().CountAsync(); await monitorHub.Clients.Group(MonitoringHub.MonitorGroup(a.ExamId)).SendAsync("ProgressChanged", new { attemptId = id, studentId = a.StudentId, answeredQuestions = answered, totalQuestions = a.Exam.Questions.Count, occurredUtc = now }, HttpContext.RequestAborted); return Ok(new { saved = true, serverUtc = now }); }
    [HttpPost("attempts/{id:guid}/submit"), Authorize(Roles = "Student")] public async Task<IActionResult> Submit(Guid id) { var a = await db.ExamAttempts.Include(x => x.Exam).SingleOrDefaultAsync(x => x.Id == id && x.StudentId == Me); if (a == null) return NotFound(); if (a.SubmittedUtc != null) return Conflict("Already submitted."); await finalizer.FinalizeAsync(a, DateTime.UtcNow); var submittedUtc = await db.ExamAttempts.AsNoTracking().Where(x => x.Id == id && x.StudentId == Me).Select(x => x.SubmittedUtc).SingleAsync(); if (submittedUtc == null) return Conflict("Attempt finalization is still in progress."); return Ok(new { submitted = true, status = "Submitted", submittedUtc }); }
    [HttpGet("results"), Authorize] public async Task<IActionResult> Results() { var q = db.ExamResults.Include(r => r.Attempt).ThenInclude(a => a!.Exam).AsQueryable(); if (User.IsInRole("Student")) q = q.Where(r => r.StudentId == Me && r.Attempt!.Exam!.ResultsPublished); else if (User.IsInRole("Examiner")) q = q.Where(r => r.Attempt!.Exam!.ExaminerId == Me); return Ok(await q.Select(r => new { r.ExamId, r.StudentId, r.Marks, r.TotalMarks, percentage = r.TotalMarks == 0 ? 0 : Math.Round(100.0 * r.Marks / r.TotalMarks, 2), r.Passed, r.PublishedUtc }).ToListAsync()); }
    [HttpPost("attempts/{id:guid}/activity"), Authorize(Roles = "Student")]
    public async Task<IActionResult> Activity(Guid id, [FromBody] string eventType)
    {
        if (!SupportedActivityEvents.Contains(eventType)) return BadRequest("Unsupported browser activity event.");
        var a = await db.ExamAttempts.SingleOrDefaultAsync(x => x.Id == id && x.StudentId == Me && x.SubmittedUtc == null && x.DeadlineUtc > DateTime.UtcNow);
        if (a == null) return NotFound();
        var occurredUtc = DateTime.UtcNow;
        db.ActivityLogs.Add(new ActivityLog { AttemptId = id, ExamId = a.ExamId, StudentId = Me, EventType = eventType, OccurredUtc = occurredUtc });
        await db.SaveChangesAsync();
        await monitorHub.Clients.Group(MonitoringHub.MonitorGroup(a.ExamId)).SendAsync("ActivityRecorded", new { examId = a.ExamId, attemptId = a.Id, studentId = Me, studentEmail = User.FindFirstValue(ClaimTypes.Email), eventType, occurredUtc }, HttpContext.RequestAborted);
        return Ok();
    }
    [HttpGet("activity"), Authorize(Roles = "Administrator,Examiner")]
    public async Task<IActionResult> ActivityLogs()
    {
        var query = db.ActivityLogs.AsQueryable();
        if (User.IsInRole("Examiner"))
            query = query.Where(a => db.Exams.Any(e => e.Id == a.ExamId && e.ExaminerId == Me));

        var events = await query.OrderByDescending(a => a.OccurredUtc).Take(500)
            .Join(users.Users, activity => activity.StudentId, user => user.Id,
                (activity, user) => new { activity, studentEmail = user.Email })
            .Join(db.Exams, item => item.activity.ExamId, exam => exam.Id,
                (item, exam) => new
                {
                    item.activity.Id,
                    item.activity.ExamId,
                    item.activity.StudentId,
                    item.studentEmail,
                    examTitle = exam.Title,
                    item.activity.AttemptId,
                    item.activity.EventType,
                    item.activity.OccurredUtc
                })
            .ToListAsync();
        return Ok(events);
    }
    [HttpGet("activity/summary"), Authorize(Roles = "Administrator,Examiner")]
    public async Task<IActionResult> ActivitySummary()
    {
        // Group in PostgreSQL so every displayed count comes from persisted activity records.
        var activity = db.ActivityLogs.AsQueryable();
        if (User.IsInRole("Examiner"))
            activity = activity.Where(a => db.Exams.Any(e => e.Id == a.ExamId && e.ExaminerId == Me));

        var summaries = await activity
            .GroupBy(a => new { a.StudentId, a.ExamId, a.AttemptId })
            .Select(g => new
            {
                g.Key.StudentId,
                g.Key.ExamId,
                g.Key.AttemptId,
                TotalActivities = g.Count(),
                Copy = g.Count(a => a.EventType == "Copy"),
                Paste = g.Count(a => a.EventType == "Paste"),
                TabSwitching = g.Count(a => a.EventType == "TabSwitch" || a.EventType == "Tab Switching"),
                FullscreenExit = g.Count(a => a.EventType == "FullscreenExit" || a.EventType == "Fullscreen Exit"),
                FocusLoss = g.Count(a => a.EventType == "FocusLoss" || a.EventType == "Focus Loss"),
                RightClick = g.Count(a => a.EventType == "ContextMenu" || a.EventType == "RightClick")
            })
            .OrderByDescending(a => a.TotalActivities)
            .ToListAsync();

        var studentIds = summaries.Select(a => a.StudentId).Distinct().ToArray();
        var examIds = summaries.Select(a => a.ExamId).Distinct().ToArray();
        var studentEmails = await users.Users.Where(u => studentIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email ?? "Unknown student");
        var examTitles = await db.Exams.Where(e => examIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => e.Title);

        return Ok(summaries.Select(a =>
        {
            // Copy/paste are one clipboard signal; tab/focus/fullscreen may be correlated, so only
            // the largest count in that group contributes. These are review priorities, not guilt.
            var clipboardPoints = Math.Min(35, (a.Copy + a.Paste) * 3);
            var attentionEvents = Math.Max(a.TabSwitching, Math.Max(a.FocusLoss, a.FullscreenExit));
            var attentionPoints = Math.Min(45, attentionEvents * 9);
            var rightClickPoints = Math.Min(20, a.RightClick * 5);
            var riskScore = Math.Min(100, clipboardPoints + attentionPoints + rightClickPoints);
            var riskCategory = riskScore >= 60 ? "High" : riskScore >= 30 ? "Medium" : "Low";
            var recommendation = riskCategory switch
            {
                "High" => "Review the activity timeline and attempt context with the student before taking any action.",
                "Medium" => "Review the timeline for context; this score is not evidence of misconduct.",
                _ => "No elevated activity pattern; retain normal review procedures."
            };

            return new
            {
                a.StudentId,
                studentEmail = studentEmails.GetValueOrDefault(a.StudentId, "Unknown student"),
                a.ExamId,
                examTitle = examTitles.GetValueOrDefault(a.ExamId, "Unknown examination"),
                a.AttemptId,
                a.TotalActivities,
                a.Copy,
                a.Paste,
                a.TabSwitching,
                a.FullscreenExit,
                a.FocusLoss,
                a.RightClick,
                riskScore,
                riskCategory,
                examinerReviewRecommendation = recommendation,
                riskBreakdown = new { clipboardPoints, attentionPoints, rightClickPoints }
            };
        }));
    }
    [HttpGet("dashboard"), Authorize(Roles = "Administrator,Examiner")] public async Task<IActionResult> Dashboard() { var exams = db.Exams.AsQueryable(); var logs = db.ActivityLogs.AsQueryable(); if (User.IsInRole("Examiner")) { exams = exams.Where(e => e.ExaminerId == Me); logs = logs.Where(a => db.Exams.Any(e => e.Id == a.ExamId && e.ExaminerId == Me)); } var now = DateTime.UtcNow; var results = db.ExamResults.AsQueryable(); if (User.IsInRole("Examiner")) results = results.Where(r => db.Exams.Any(e => e.Id == r.ExamId && e.ExaminerId == Me)); return Ok(new { students = User.IsInRole("Administrator") ? (await users.GetUsersInRoleAsync("Student")).Count : await db.ExamAssignments.Where(a => exams.Any(e => e.Id == a.ExamId)).Select(a => a.StudentId).Distinct().CountAsync(), examiners = User.IsInRole("Administrator") ? (int?)(await users.GetUsersInRoleAsync("Examiner")).Count : null, totalExams = await exams.CountAsync(), upcoming = await exams.CountAsync(e => e.StartsUtc > now), active = await exams.CountAsync(e => e.StartsUtc <= now && e.EndsUtc > now), completed = await exams.CountAsync(e => e.EndsUtc <= now), participation = await db.ExamAttempts.CountAsync(a => exams.Any(e => e.Id == a.ExamId)), results = await results.CountAsync(), passed = await results.CountAsync(r => r.Passed), failed = await results.CountAsync(r => !r.Passed), activity = await logs.CountAsync(), tabSwitches = await logs.CountAsync(a => a.EventType == "TabSwitch"), fullscreenExits = await logs.CountAsync(a => a.EventType == "FullscreenExit"), copyPaste = await logs.CountAsync(a => a.EventType == "Copy" || a.EventType == "Paste") }); }
}


