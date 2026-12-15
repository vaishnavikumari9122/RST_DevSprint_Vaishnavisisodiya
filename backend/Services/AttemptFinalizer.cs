using ExamSphere.Api.Data;
using ExamSphere.Api.Hubs;
using ExamSphere.Api.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Services;
public sealed class AttemptFinalizer(AppDbContext db, IHubContext<MonitoringHub> monitorHub)
{
    public async Task FinalizeAsync(ExamAttempt attempt, DateTime now, CancellationToken ct = default)
    {
        if (attempt.SubmittedUtc != null || attempt.Exam is null) return;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await db.ExamAttempts.Include(a => a.Exam)!.ThenInclude(e => e!.Questions).ThenInclude(q => q.Question).Include(a => a.Answers).SingleOrDefaultAsync(a => a.Id == attempt.Id, ct);
        if (current is null || current.SubmittedUtc != null) return;
        var total = current.Exam!.Questions.Sum(q => q.Question!.Marks);
        var score = current.Answers.Sum(a => current.Exam.Questions.Single(q => q.QuestionId == a.QuestionId).Question!.Correct == a.Choice ? current.Exam.Questions.Single(q => q.QuestionId == a.QuestionId).Question!.Marks : 0);
        current.SubmittedUtc = now; db.ExamResults.Add(new ExamResult { AttemptId = current.Id, ExamId = current.ExamId, StudentId = current.StudentId, Marks = score, TotalMarks = total, Passed = score >= current.Exam.PassingMarks, PublishedUtc = now });
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            try
            {
                await monitorHub.Clients.Group(MonitoringHub.MonitorGroup(current.ExamId)).SendAsync("AttemptFinalized", new
                {
                    attemptId = current.Id,
                    examId = current.ExamId,
                    studentId = current.StudentId,
                    submittedUtc = now
                }, ct);
            }
            catch (Exception)
            {
                // Live delivery is best-effort; persisted finalization remains authoritative.
            }
        }
        catch (DbUpdateException) { await tx.RollbackAsync(ct); }
    }
}
public sealed class ExpiryWorker(IServiceScopeFactory scopes, ILogger<ExpiryWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) { while (!stoppingToken.IsCancellationRequested) { try { using var scope = scopes.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); var finalizer = scope.ServiceProvider.GetRequiredService<AttemptFinalizer>(); var now = DateTime.UtcNow; var expired = await db.ExamAttempts.Include(a => a.Exam).Where(a => a.SubmittedUtc == null && a.DeadlineUtc <= now).OrderBy(a => a.DeadlineUtc).Take(100).ToListAsync(stoppingToken); foreach (var a in expired) await finalizer.FinalizeAsync(a, now, stoppingToken); } catch (Exception ex) { log.LogError(ex, "Expiry worker error"); } await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); } }
}
