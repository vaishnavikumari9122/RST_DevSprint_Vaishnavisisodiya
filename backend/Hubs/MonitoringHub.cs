using System.Security.Claims;
using ExamSphere.Api.Data;
using ExamSphere.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Hubs;

[Authorize]
public sealed class MonitoringHub(AppDbContext db, ExamPresence presence) : Hub
{
    public static string MonitorGroup(int examId) => $"exam-monitor-{examId}";

    public async Task JoinExam(int examId)
    {
        if (!Context.User!.IsInRole("Administrator") && !Context.User.IsInRole("Examiner"))
            throw new HubException("Only examiners and administrators can monitor examinations.");

        var exam = await db.Exams.AsNoTracking().SingleOrDefaultAsync(x => x.Id == examId);
        var userId = Guid.Parse(Context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (exam is null || (Context.User.IsInRole("Examiner") && exam.ExaminerId != userId))
            throw new HubException("You are not allowed to monitor this examination.");

        await Groups.AddToGroupAsync(Context.ConnectionId, MonitorGroup(examId));
    }

    public async Task JoinAttempt(string attemptId)
    {
        if (!Context.User!.IsInRole("Student") || !Guid.TryParse(attemptId, out var id))
            throw new HubException("A valid student attempt is required.");

        var studentId = Guid.Parse(Context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var attempt = await db.ExamAttempts.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == id && x.StudentId == studentId && x.SubmittedUtc == null && x.DeadlineUtc > DateTime.UtcNow);
        if (attempt is null) throw new HubException("The attempt is not active or does not belong to this student.");

        presence.Connect(Context.ConnectionId, studentId, attempt.ExamId, attempt.Id);
        await Clients.Group(MonitorGroup(attempt.ExamId)).SendAsync("PresenceChanged", new
        {
            attemptId = attempt.Id,
            studentId,
            isOnline = true,
            occurredUtc = DateTime.UtcNow
        });
    }

    public async Task Heartbeat(string attemptId)
    {
        if (!Guid.TryParse(attemptId, out var id)) throw new HubException("Invalid attempt.");
        var studentId = Guid.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var attempt = await db.ExamAttempts.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == id && x.StudentId == studentId && x.SubmittedUtc == null && x.DeadlineUtc > DateTime.UtcNow);
        if (attempt is null || !presence.Heartbeat(Context.ConnectionId))
            throw new HubException("The attempt connection is no longer active.");
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var connection = presence.Disconnect(Context.ConnectionId);
        if (connection is not null && !presence.HasOtherConnection(connection.AttemptId, Context.ConnectionId))
            await Clients.Group(MonitorGroup(connection.ExamId)).SendAsync("PresenceChanged", new
            {
                attemptId = connection.AttemptId,
                studentId = connection.StudentId,
                isOnline = false,
                occurredUtc = DateTime.UtcNow
            });
        await base.OnDisconnectedAsync(exception);
    }
}
