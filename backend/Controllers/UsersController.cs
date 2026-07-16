using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Dtos;
using POSModern.Api.Models;
using POSModern.Api.Services;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly PosDbContext _db;
    private readonly ITenantProvider _tenant;
    public UsersController(PosDbContext db, ITenantProvider tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    // Users aren't query-filtered (login needs global email lookup), so scope by tenant here.
    private IQueryable<User> Scoped() => _db.Users.Where(u => u.TenantId == _tenant.TenantId);

    [HttpGet]
    public async Task<IEnumerable<UserDto>> Get([FromQuery] string? search)
    {
        var q = Scoped();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(u => u.Username.Contains(search) || u.Email.Contains(search) || u.UserGroup.Contains(search));
        return await q.OrderBy(u => u.Id)
            .Select(u => new UserDto(u.Id, u.Username, u.Email, u.UserGroup, u.AvatarUrl, u.TenantId, u.IsPlatformAdmin))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(RegisterRequest req)
    {
        if (_tenant.TenantId is null) return BadRequest(new { message = "Only store users can be created here." });
        if (await _db.Users.AnyAsync(u => u.Email == req.Email))
            return Conflict(new { message = "A user with that email already exists." });

        var user = new User
        {
            TenantId = _tenant.TenantId,
            Username = req.Username,
            Email = req.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(string.IsNullOrEmpty(req.Password) ? "changeme" : req.Password),
            UserGroup = string.IsNullOrWhiteSpace(req.UserGroup) ? "Cashier" : req.UserGroup
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return Ok(new UserDto(user.Id, user.Username, user.Email, user.UserGroup, user.AvatarUrl, user.TenantId, user.IsPlatformAdmin));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, RegisterRequest req)
    {
        var user = await Scoped().FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        user.Username = req.Username;
        user.Email = req.Email;
        user.UserGroup = req.UserGroup;
        if (!string.IsNullOrWhiteSpace(req.Password))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password);
        await _db.SaveChangesAsync();
        return Ok(new UserDto(user.Id, user.Username, user.Email, user.UserGroup, user.AvatarUrl, user.TenantId, user.IsPlatformAdmin));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await Scoped().FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        if (await Scoped().CountAsync() <= 1)
            return BadRequest(new { message = "Cannot delete the last remaining user of the store." });
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
