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
public class PurchaseOrdersController : ControllerBase
{
    private readonly PosDbContext _db;
    private readonly NotificationService _notify;
    public PurchaseOrdersController(PosDbContext db, NotificationService notify)
    {
        _db = db;
        _notify = notify;
    }

    [HttpGet]
    public async Task<IEnumerable<PurchaseOrder>> Get([FromQuery] string? search)
    {
        var q = _db.PurchaseOrders.Include(o => o.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search) && int.TryParse(search, out var num))
            q = q.Where(o => o.OrderNumber == num);
        else if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(o => (o.SupplierName ?? "").Contains(search));
        return await q.OrderByDescending(o => o.Id).Take(200).ToListAsync();
    }

    [HttpGet("next-number")]
    public async Task<object> NextNumber()
    {
        var max = await _db.PurchaseOrders.AnyAsync() ? await _db.PurchaseOrders.MaxAsync(o => o.OrderNumber) : 999;
        return new { orderNumber = max + 1 };
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PurchaseOrder>> Get(int id)
        => await _db.PurchaseOrders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id) is { } o ? Ok(o) : NotFound();

    [HttpPost]
    public async Task<ActionResult<PurchaseOrder>> Create(CreatePurchaseOrderRequest req)
    {
        if (req.Items is null || req.Items.Count == 0)
            return BadRequest(new { message = "Add at least one item to the purchase." });

        var max = await _db.PurchaseOrders.AnyAsync() ? await _db.PurchaseOrders.MaxAsync(o => o.OrderNumber) : 999;
        var po = new PurchaseOrder
        {
            OrderNumber = max + 1,
            SupplierId = req.SupplierId,
            SupplierName = req.SupplierName,
            PaymentType = req.PaymentType,
            Dated = req.Dated == default ? DateTime.UtcNow : req.Dated,
            AmountPaid = req.AmountPaid
        };

        foreach (var i in req.Items)
        {
            po.Items.Add(new PurchaseOrderItem
            {
                StockItemId = i.StockItemId,
                ItemName = i.ItemName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Discount = i.Discount,
                Packing = i.Packing,
                TotalPrice = i.TotalPrice,
                Dated = po.Dated
            });

            if (i.StockItemId is int sid)
            {
                var stock = await _db.StockItems.FindAsync(sid);
                if (stock is not null) stock.Quantity += i.Quantity;
            }
        }

        po.TotalPrice = po.Items.Sum(x => x.UnitPrice * x.Quantity);
        po.TotalDiscount = po.Items.Sum(x => x.Discount * x.Quantity);
        po.GrandTotal = po.Items.Sum(x => x.TotalPrice);

        _db.PurchaseOrders.Add(po);
        await _db.SaveChangesAsync();

        await _notify.NotifyAsync("Purchase recorded",
            $"Purchase #{po.OrderNumber} from {po.SupplierName ?? "supplier"} — total {po.GrandTotal:N2}.", "info");

        return CreatedAtAction(nameof(Get), new { id = po.Id }, po);
    }
}
