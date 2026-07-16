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
public class OrdersController : ControllerBase
{
    private readonly PosDbContext _db;
    private readonly NotificationService _notify;
    public OrdersController(PosDbContext db, NotificationService notify)
    {
        _db = db;
        _notify = notify;
    }

    [HttpGet]
    public async Task<IEnumerable<Order>> Get([FromQuery] string? search)
    {
        var q = _db.Orders.Include(o => o.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search) && int.TryParse(search, out var num))
            q = q.Where(o => o.OrderNumber == num);
        else if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(o => (o.CustomerName ?? "").Contains(search));
        return await q.OrderByDescending(o => o.Id).Take(200).ToListAsync();
    }

    [HttpGet("recent")]
    public async Task<IEnumerable<Order>> Recent()
        => await _db.Orders.OrderByDescending(o => o.Id).Take(10).ToListAsync();

    [HttpGet("next-number")]
    public async Task<object> NextNumber()
    {
        var max = await _db.Orders.AnyAsync() ? await _db.Orders.MaxAsync(o => o.OrderNumber) : 999;
        return new { orderNumber = max + 1 };
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Order>> Get(int id)
        => await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id) is { } o ? Ok(o) : NotFound();

    [HttpPost]
    public async Task<ActionResult<Order>> Create(CreateOrderRequest req)
    {
        if (req.Items is null || req.Items.Count == 0)
            return BadRequest(new { message = "Add at least one item to the bill." });

        // Idempotent: a synced offline order carries its client Uid — don't create it twice.
        var uid = req.Uid is Guid u && u != Guid.Empty ? u : Guid.NewGuid();
        var existing = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Uid == uid);
        if (existing is not null)
            return Ok(existing);

        var max = await _db.Orders.AnyAsync() ? await _db.Orders.MaxAsync(o => o.OrderNumber) : 999;
        var order = new Order
        {
            Uid = uid,
            OrderNumber = max + 1,
            CustomerId = req.CustomerId,
            CustomerName = req.CustomerName,
            PaymentType = req.PaymentType,
            AmountPaid = req.AmountPaid
        };

        foreach (var i in req.Items)
        {
            order.Items.Add(new OrderItem
            {
                StockItemId = i.StockItemId,
                ItemName = i.ItemName,
                Quantity = i.Quantity,
                Price = i.Price,
                Discount = i.Discount,
                TotalPrice = i.TotalPrice,
                ImageUrl = i.ImageUrl
            });

            if (i.StockItemId is int sid)
            {
                var stock = await _db.StockItems.FindAsync(sid);
                if (stock is not null)
                {
                    stock.Quantity -= i.Quantity;
                    if (stock.Quantity <= stock.AlertQuantity)
                        await _notify.NotifyAsync("Low stock alert",
                            $"{stock.ItemName} is running low ({stock.Quantity} left).", "warning");
                }
            }
        }

        order.TotalPrice = order.Items.Sum(x => x.Price * x.Quantity);
        order.TotalDiscount = order.Items.Sum(x => x.Discount * x.Quantity);
        order.GrandTotal = order.Items.Sum(x => x.TotalPrice);

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        await _notify.NotifyAsync("New sale recorded",
            $"Order #{order.OrderNumber} for {order.CustomerName ?? "Walk-in"} — total {order.GrandTotal:N2}.", "success");

        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }
}
