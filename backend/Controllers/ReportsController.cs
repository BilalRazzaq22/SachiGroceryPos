using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly PosDbContext _db;
    public ReportsController(PosDbContext db) => _db = db;

    // Customer report — all customers or a single one, with their orders total
    [HttpGet("customers")]
    public async Task<object> Customers([FromQuery] int? customerId)
    {
        var customers = await _db.Customers
            .Where(c => customerId == null || c.Id == customerId)
            .ToListAsync();

        var rows = new List<object>();
        foreach (var c in customers)
        {
            var orders = await _db.Orders.Where(o => o.CustomerId == c.Id).ToListAsync();
            rows.Add(new
            {
                c.Id, c.FullName, c.ContactNo, c.Address,
                orderCount = orders.Count,
                totalBusiness = orders.Sum(o => o.GrandTotal),
                totalPaid = orders.Sum(o => o.AmountPaid),
                balance = orders.Sum(o => o.GrandTotal - o.AmountPaid)
            });
        }
        return new { title = "Customer Report", rows };
    }

    [HttpGet("suppliers")]
    public async Task<object> Suppliers([FromQuery] int? supplierId)
    {
        var suppliers = await _db.Suppliers
            .Where(s => supplierId == null || s.Id == supplierId).ToListAsync();

        var rows = new List<object>();
        foreach (var s in suppliers)
        {
            var pos = await _db.PurchaseOrders.Where(o => o.SupplierId == s.Id).ToListAsync();
            rows.Add(new
            {
                s.Id, s.FullName, s.ContactNo, s.Address,
                purchaseCount = pos.Count,
                totalPurchases = pos.Sum(o => o.GrandTotal),
                totalPaid = pos.Sum(o => o.AmountPaid),
                balance = pos.Sum(o => o.GrandTotal - o.AmountPaid)
            });
        }
        return new { title = "Supplier Report", rows };
    }

    // Daily sale report
    [HttpGet("daily-sale")]
    public async Task<object> DailySale([FromQuery] DateTime from, [FromQuery] DateTime to,
        [FromQuery] int? customerId, [FromQuery] bool creditOnly = false)
    {
        var toEnd = to.Date.AddDays(1);
        var q = _db.Orders.Where(o => o.CreatedAt >= from.Date && o.CreatedAt < toEnd);
        if (customerId is not null) q = q.Where(o => o.CustomerId == customerId);
        if (creditOnly) q = q.Where(o => o.GrandTotal > o.AmountPaid);

        var orders = await q.OrderBy(o => o.CreatedAt).ToListAsync();
        return new
        {
            title = "Daily Sale Report",
            from = from.Date, to = to.Date,
            rows = orders.Select(o => new
            {
                o.OrderNumber, o.CustomerName, o.PaymentType,
                o.GrandTotal, o.AmountPaid, balance = o.GrandTotal - o.AmountPaid,
                date = o.CreatedAt
            }),
            grandTotal = orders.Sum(o => o.GrandTotal),
            totalPaid = orders.Sum(o => o.AmountPaid)
        };
    }

    // Items list report
    [HttpGet("items")]
    public async Task<object> Items([FromQuery] string mode = "all", [FromQuery] string? category = null)
    {
        var q = _db.StockItems.AsQueryable();
        if (mode == "alert") q = q.Where(s => s.Quantity <= s.AlertQuantity);
        else if (mode == "category" && !string.IsNullOrWhiteSpace(category)) q = q.Where(s => s.Category == category);

        var items = await q.OrderBy(s => s.ItemName).ToListAsync();
        return new
        {
            title = "Items Report",
            rows = items.Select(s => new
            {
                s.ItemName, s.Category, s.Quantity, s.Packing,
                s.BuyPrice, s.SalePrice, s.AlertQuantity,
                stockValue = s.BuyPrice * s.Quantity
            }),
            totalStockValue = items.Sum(s => s.BuyPrice * s.Quantity)
        };
    }

    // Ledger report — combined cash book + orders + purchases within range
    [HttpGet("ledger")]
    public async Task<object> Ledger([FromQuery] DateTime from, [FromQuery] DateTime to,
        [FromQuery] string? type, [FromQuery] bool cashOnly = false)
    {
        var toEnd = to.Date.AddDays(1);
        var entries = new List<object>();

        var sales = await _db.Orders.Where(o => o.CreatedAt >= from.Date && o.CreatedAt < toEnd).ToListAsync();
        foreach (var o in sales)
            entries.Add(new { date = o.CreatedAt, kind = "Sale", description = $"Order #{o.OrderNumber} {o.CustomerName}", debit = 0m, credit = o.GrandTotal });

        var cash = await _db.CashBookEntries.Where(c => c.Dated >= from.Date && c.Dated < toEnd).ToListAsync();
        if (cashOnly) cash = cash.Where(c => c.AmountType == "Cash").ToList();
        foreach (var c in cash)
        {
            var isIncome = string.Equals(c.Type, "Income", StringComparison.OrdinalIgnoreCase);
            entries.Add(new { date = c.Dated, kind = c.Type, description = c.Description ?? "", debit = isIncome ? 0m : c.Amount, credit = isIncome ? c.Amount : 0m });
        }

        var ordered = entries.OrderBy(e => ((dynamic)e).date).ToList();
        return new
        {
            title = "Ledger Report",
            from = from.Date, to = to.Date,
            rows = ordered,
            totalDebit = ordered.Sum(e => (decimal)((dynamic)e).debit),
            totalCredit = ordered.Sum(e => (decimal)((dynamic)e).credit)
        };
    }

    // Balance sheet snapshot
    [HttpGet("balance-sheet")]
    public async Task<object> BalanceSheet()
    {
        var receivable = await _db.Orders.SumAsync(o => (decimal?)(o.GrandTotal - o.AmountPaid)) ?? 0m;
        var payable = await _db.PurchaseOrders.SumAsync(o => (decimal?)(o.GrandTotal - o.AmountPaid)) ?? 0m;
        var income = await _db.CashBookEntries.Where(c => c.Type == "Income").SumAsync(c => (decimal?)c.Amount) ?? 0m;
        var expense = await _db.CashBookEntries.Where(c => c.Type == "Expense").SumAsync(c => (decimal?)c.Amount) ?? 0m;
        var salesCash = await _db.Orders.SumAsync(o => (decimal?)o.AmountPaid) ?? 0m;
        var stockValue = await _db.StockItems.SumAsync(s => (decimal?)(s.BuyPrice * s.Quantity)) ?? 0m;

        var cash = salesCash + income - expense;
        return new
        {
            title = "Balance Sheet",
            accountReceivable = receivable,
            accountPayable = payable,
            cash,
            stocks = stockValue,
            otherExpense = expense,
            totalAssets = receivable + cash + stockValue,
            totalLiabilities = payable
        };
    }
}
