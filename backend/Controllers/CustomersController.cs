using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Models;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    private readonly PosDbContext _db;
    public CustomersController(PosDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<Customer>> Get([FromQuery] string? search)
    {
        var q = _db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(c => c.FirstName.Contains(search) || (c.LastName ?? "").Contains(search)
                          || (c.ContactNo ?? "").Contains(search) || (c.Address ?? "").Contains(search));
        return await q.OrderByDescending(c => c.Id).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Customer>> Get(int id)
        => await _db.Customers.FindAsync(id) is { } c ? Ok(c) : NotFound();

    [HttpPost]
    public async Task<ActionResult<Customer>> Create(Customer c)
    {
        c.Id = 0;
        c.FullName = $"{c.FirstName} {c.LastName}".Trim();
        _db.Customers.Add(c);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = c.Id }, c);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Customer input)
    {
        var c = await _db.Customers.FindAsync(id);
        if (c is null) return NotFound();
        c.FirstName = input.FirstName;
        c.LastName = input.LastName;
        c.FullName = $"{input.FirstName} {input.LastName}".Trim();
        c.ContactNo = input.ContactNo;
        c.Address = input.Address;
        c.Email = input.Email;
        await _db.SaveChangesAsync();
        return Ok(c);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _db.Customers.FindAsync(id);
        if (c is null) return NotFound();
        _db.Customers.Remove(c);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
