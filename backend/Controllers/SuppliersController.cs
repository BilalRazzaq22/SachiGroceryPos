using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Models;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class SuppliersController : ControllerBase
{
    private readonly PosDbContext _db;
    public SuppliersController(PosDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<Supplier>> Get([FromQuery] string? search)
    {
        var q = _db.Suppliers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(s => s.FirstName.Contains(search) || (s.LastName ?? "").Contains(search)
                          || (s.ContactNo ?? "").Contains(search) || (s.Address ?? "").Contains(search));
        return await q.OrderByDescending(s => s.Id).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Supplier>> Get(int id)
        => await _db.Suppliers.FindAsync(id) is { } s ? Ok(s) : NotFound();

    [HttpPost]
    public async Task<ActionResult<Supplier>> Create(Supplier s)
    {
        s.Id = 0;
        s.FullName = $"{s.FirstName} {s.LastName}".Trim();
        _db.Suppliers.Add(s);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = s.Id }, s);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Supplier input)
    {
        var s = await _db.Suppliers.FindAsync(id);
        if (s is null) return NotFound();
        s.FirstName = input.FirstName;
        s.LastName = input.LastName;
        s.FullName = $"{input.FirstName} {input.LastName}".Trim();
        s.ContactNo = input.ContactNo;
        s.Address = input.Address;
        s.Email = input.Email;
        await _db.SaveChangesAsync();
        return Ok(s);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var s = await _db.Suppliers.FindAsync(id);
        if (s is null) return NotFound();
        _db.Suppliers.Remove(s);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
