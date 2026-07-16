using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Dtos;
using POSModern.Api.Models;
using POSModern.Api.Services;

namespace POSModern.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly PosDbContext _db;
    private readonly TokenService _tokens;

    public AuthController(PosDbContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        // Users table isn't tenant-filtered (no query filter), so email uniquely identifies the account.
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
        if (user is null || string.IsNullOrEmpty(user.PasswordHash)
            || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password." });

        if (user.TenantId is int tid)
        {
            var tenant = await _db.Tenants.FindAsync(tid);
            if (tenant is { IsActive: false })
                return Unauthorized(new { message = "This store is deactivated. Contact the administrator." });
        }

        return Ok(Build(user));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.FindAsync(id);
        if (user is null) return NotFound();
        return Ok(ToDto(user));
    }

    private AuthResponse Build(User user) => new(_tokens.CreateToken(user), ToDto(user));

    private static UserDto ToDto(User u) =>
        new(u.Id, u.Username, u.Email, u.UserGroup, u.AvatarUrl, u.TenantId, u.IsPlatformAdmin);
}
