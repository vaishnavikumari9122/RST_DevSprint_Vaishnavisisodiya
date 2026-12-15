using ExamSphere.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Api.Data;
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser, Microsoft.AspNetCore.Identity.IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Subject> Subjects => Set<Subject>(); public DbSet<Question> Questions => Set<Question>(); public DbSet<Exam> Exams => Set<Exam>(); public DbSet<ExamQuestion> ExamQuestions => Set<ExamQuestion>(); public DbSet<ExamAssignment> ExamAssignments => Set<ExamAssignment>(); public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>(); public DbSet<StudentAnswer> StudentAnswers => Set<StudentAnswer>(); public DbSet<ExamResult> ExamResults => Set<ExamResult>(); public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    protected override void OnModelCreating(ModelBuilder b) { base.OnModelCreating(b); b.Entity<ExamQuestion>().HasKey(x => new { x.ExamId, x.QuestionId }); b.Entity<ExamAssignment>().HasKey(x => new { x.ExamId, x.StudentId }); b.Entity<StudentAnswer>().HasIndex(x => new { x.AttemptId, x.QuestionId }).IsUnique(); b.Entity<ExamResult>().HasIndex(x => x.AttemptId).IsUnique(); b.Entity<ExamAttempt>().HasIndex(x => new { x.ExamId, x.StudentId, x.SubmittedUtc }); b.Entity<Question>().Property(x => x.Correct).HasMaxLength(1); }
}
