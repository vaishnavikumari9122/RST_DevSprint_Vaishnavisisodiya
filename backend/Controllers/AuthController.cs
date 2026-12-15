using ExamSphere.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ExamSphere.Api.Controllers;
[ApiController, Route("api/auth")]
public sealed class AuthController(UserManager<AppUser> users, JwtTokenService tokens) : ControllerBase
{
    public record LoginRequest(string Email, string Password);
    [HttpPost("login")] public async Task<IActionResult> Login(LoginRequest r) { var u = await users.FindByEmailAsync(r.Email); if (u is null || !u.IsActive || !await users.CheckPasswordAsync(u, r.Password)) return Unauthorized(new { error = "Invalid email or password" }); return Ok(new { token = tokens.Create(u, await users.GetRolesAsync(u)), user = new { id = u.Id, email = u.Email, roles = await users.GetRolesAsync(u) } }); }
}
