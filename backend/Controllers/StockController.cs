using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Models;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class StockController : ControllerBase
{
    private readonly PosDbContext _db;
    public StockController(PosDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<StockItem>> Get([FromQuery] string? search)
    {
        var q = _db.StockItems.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(s => s.ItemName.Contains(search) || (s.Category ?? "").Contains(search)
                          || (s.UrduName ?? "").Contains(search));
        return await q.OrderByDescending(s => s.Id).ToListAsync();
    }

    [HttpGet("categories")]
    public async Task<IEnumerable<string>> Categories()
        => await _db.StockItems.Where(s => s.Category != null && s.Category != "")
                    .Select(s => s.Category!).Distinct().OrderBy(c => c).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StockItem>> Get(int id)
        => await _db.StockItems.FindAsync(id) is { } s ? Ok(s) : NotFound();

    [HttpPost]
    public async Task<ActionResult<StockItem>> Create(StockItem s)
    {
        s.Id = 0;
        _db.StockItems.Add(s);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = s.Id }, s);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, StockItem input)
    {
        var s = await _db.StockItems.FindAsync(id);
        if (s is null) return NotFound();
        s.ItemName = input.ItemName;
        s.UrduName = input.UrduName;
        s.Category = input.Category;
        s.Packing = input.Packing;
        s.BuyPrice = input.BuyPrice;
        s.SalePrice = input.SalePrice;
        s.Quantity = input.Quantity;
        s.AlertQuantity = input.AlertQuantity;
        s.Remarks = input.Remarks;
        s.ImageUrl = input.ImageUrl;
        await _db.SaveChangesAsync();
        return Ok(s);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var s = await _db.StockItems.FindAsync(id);
        if (s is null) return NotFound();
        _db.StockItems.Remove(s);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
