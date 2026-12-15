using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ExamSphere.Api.Data;
using ExamSphere.Api.Hubs;
using ExamSphere.Api.Models;
using ExamSphere.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var connection = Environment.GetEnvironmentVariable("EXAMSPHERE_DB") ?? builder.Configuration.GetConnectionString("Default") ?? "Host=/var/run/postgresql;Database=examsphere;Username=examdev";
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connection));
builder.Services.AddIdentityCore<AppUser>(o => { o.Password.RequiredLength = 8; o.User.RequireUniqueEmail = true; }).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AppDbContext>().AddSignInManager();
var jwtKey = Environment.GetEnvironmentVariable("JWT_SECRET") ?? builder.Configuration["Jwt:Key"] ?? Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
builder.Services.AddSingleton(new JwtTokenService(jwtKey));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => { o.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer = false, ValidateAudience = false, ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), ClockSkew = TimeSpan.FromSeconds(5) }; o.Events = new JwtBearerEvents { OnMessageReceived = context => { var accessToken = context.Request.Query["access_token"]; if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs/monitoring")) context.Token = accessToken; return Task.CompletedTask; }, OnTokenValidated = async context => { var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier); var manager = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>(); var account = userId is null ? null : await manager.FindByIdAsync(userId); var tokenRoles = context.Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).Order().ToArray() ?? []; var currentRoles = account is null ? [] : (await manager.GetRolesAsync(account)).Order().ToArray(); if (account is null || !account.IsActive || !tokenRoles.SequenceEqual(currentRoles)) context.Fail("Account is inactive or its access role has changed."); } }; });
builder.Services.AddAuthorization(); builder.Services.AddSignalR(); builder.Services.AddSingleton<ExamPresence>(); builder.Services.AddScoped<AttemptFinalizer>(); builder.Services.AddHostedService<ExpiryWorker>(); builder.Services.AddControllers(); builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen(); builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
var app = builder.Build();
app.UseMiddleware<ApiErrors>(); app.UseCors(); app.UseSwagger(); app.UseSwaggerUI(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers(); app.MapHub<MonitoringHub>("/hubs/monitoring");
using (var scope = app.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); await db.Database.MigrateAsync(); if (app.Environment.IsDevelopment()) await Seed.RunAsync(scope.ServiceProvider, db); }
app.Run();

public sealed class JwtTokenService(string key) { public string Create(AppUser u, IList<string> roles) { var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, u.Id.ToString()), new(ClaimTypes.NameIdentifier, u.Id.ToString()), new(ClaimTypes.Email, u.Email ?? ""), new(ClaimTypes.Name, u.UserName ?? "") }; claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r))); return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(claims: claims, expires: DateTime.UtcNow.AddHours(8), signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256))); } }
public sealed class ApiErrors(RequestDelegate next, ILogger<ApiErrors> log) { public async Task Invoke(HttpContext c) { try { await next(c); } catch (InvalidOperationException ex) { c.Response.StatusCode = 400; await c.Response.WriteAsJsonAsync(new { error = ex.Message }); } catch (Exception ex) { log.LogError(ex, "API failure"); c.Response.StatusCode = 500; await c.Response.WriteAsJsonAsync(new { error = "Unexpected server error" }); } } }
public static class Seed
{
    public static async Task RunAsync(IServiceProvider sp, AppDbContext db)
    {
        var users = sp.GetRequiredService<UserManager<AppUser>>(); var roles = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var r in new[] { "Administrator", "Examiner", "Student" }) if (!await roles.RoleExistsAsync(r)) await roles.CreateAsync(new IdentityRole<Guid>(r));
        foreach (var (email, role) in new[] { ("admin@examsphere.local", "Administrator"), ("examiner@examsphere.local", "Examiner"), ("student@examsphere.local", "Student") }) { var u = await users.FindByEmailAsync(email); if (u == null) { u = new AppUser { UserName = email, Email = email, EmailConfirmed = true }; await users.CreateAsync(u, "ExamSphere123!"); await users.AddToRoleAsync(u, role); } }
        if (!await db.Subjects.AnyAsync()) { var s = new Subject { Name = "Computer Science", Description = "Core computing concepts" }; db.Subjects.Add(s); await db.SaveChangesAsync(); db.Questions.AddRange(new Question { SubjectId = s.Id, Text = "Which language runs on the .NET runtime?", A = "C#", B = "CSS", C = "HTML", D = "SQL", Correct = 'A', Marks = 2, Difficulty = "Easy" }, new Question { SubjectId = s.Id, Text = "What does HTTP 401 mean?", A = "Not found", B = "Unauthorized", C = "Server error", D = "Redirect", Correct = 'B', Marks = 2, Difficulty = "Medium" }); await db.SaveChangesAsync(); }
        if (!await db.Exams.AnyAsync()) { var student = await users.FindByEmailAsync("student@examsphere.local"); var examiner = await users.FindByEmailAsync("examiner@examsphere.local"); var subject = await db.Subjects.FirstAsync(); var ids = await db.Questions.Where(q => q.SubjectId == subject.Id).Select(q => q.Id).ToListAsync(); var now = DateTime.UtcNow; db.Exams.Add(new Exam { Title = "Getting Started with .NET", Description = "Development demonstration exam", SubjectId = subject.Id, PassingMarks = 2, StartsUtc = now.AddMinutes(-5), EndsUtc = now.AddDays(7), DurationMinutes = 20, IsPublished = true, ExaminerId = examiner!.Id, Questions = ids.Select(id => new ExamQuestion { QuestionId = id }).ToList(), Assignments = [new ExamAssignment { StudentId = student!.Id }] }); await db.SaveChangesAsync(); }
    }
}
