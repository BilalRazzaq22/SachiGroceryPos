using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly PosDbContext _db;
    public NotificationsController(PosDbContext db) => _db = db;

    [HttpGet]
    public async Task<object> Get()
    {
        var items = await _db.Notifications.OrderByDescending(n => n.CreatedAt).Take(50).ToListAsync();
        var unread = items.Count(n => !n.IsRead);
        return new { items, unread };
    }

    [HttpGet("unread-count")]
    public async Task<object> UnreadCount()
        => new { count = await _db.Notifications.CountAsync(n => !n.IsRead) };

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id)
    {
        var n = await _db.Notifications.FindAsync(id);
        if (n is null) return NotFound();
        n.IsRead = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await _db.Notifications.Where(n => !n.IsRead).ForEachAsync(n => n.IsRead = true);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
