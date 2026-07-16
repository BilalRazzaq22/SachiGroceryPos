using POSModern.Api.Data;
using POSModern.Api.Models;

namespace POSModern.Api.Services;

public class NotificationService
{
    private readonly PosDbContext _db;
    public NotificationService(PosDbContext db) => _db = db;

    public async Task NotifyAsync(string title, string message, string type = "info", int? userId = null)
    {
        _db.Notifications.Add(new Notification
        {
            Title = title,
            Message = message,
            Type = type,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
