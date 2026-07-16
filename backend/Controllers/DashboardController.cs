using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly PosDbContext _db;
    public DashboardController(PosDbContext db) => _db = db;

    [HttpGet("summary")]
    public async Task<object> Summary()
    {
        var totalOrders = await _db.Orders.CountAsync();
        var totalStock = await _db.StockItems.CountAsync();
        var totalCustomers = await _db.Customers.CountAsync();
        var totalSuppliers = await _db.Suppliers.CountAsync();
        var totalSales = await _db.Orders.SumAsync(o => (decimal?)o.GrandTotal) ?? 0m;
        var lowStock = await _db.StockItems.CountAsync(s => s.Quantity <= s.AlertQuantity);

        // Last 7 days sales trend
        var since = DateTime.UtcNow.Date.AddDays(-6);
        var recent = await _db.Orders.Where(o => o.CreatedAt >= since)
            .Select(o => new { o.CreatedAt, o.GrandTotal }).ToListAsync();
        var salesTrend = Enumerable.Range(0, 7).Select(i =>
        {
            var day = since.AddDays(i);
            return new
            {
                date = day.ToString("MM/dd"),
                total = recent.Where(r => r.CreatedAt.Date == day).Sum(r => r.GrandTotal)
            };
        }).ToList();

        // Top selling items by quantity
        var topItems = await _db.OrderItems
            .GroupBy(i => i.ItemName)
            .Select(g => new { name = g.Key, quantity = g.Sum(x => x.Quantity), revenue = g.Sum(x => x.TotalPrice) })
            .OrderByDescending(x => x.quantity)
            .Take(6)
            .ToListAsync();

        // Stock by category
        var stockByCategory = await _db.StockItems
            .GroupBy(s => s.Category ?? "Uncategorized")
            .Select(g => new { category = g.Key, quantity = g.Sum(x => x.Quantity) })
            .ToListAsync();

        return new
        {
            totalOrders, totalStock, totalCustomers, totalSuppliers, totalSales, lowStock,
            salesTrend, topItems, stockByCategory
        };
    }
}
