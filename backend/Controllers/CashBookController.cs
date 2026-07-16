using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Models;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/cashbook")]
public class CashBookController : ControllerBase
{
    private readonly PosDbContext _db;
    public CashBookController(PosDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<CashBookEntry>> Get([FromQuery] string? search)
    {
        var q = _db.CashBookEntries.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(e => e.Type.Contains(search) || (e.Description ?? "").Contains(search));
        return await q.OrderByDescending(e => e.Dated).ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<CashBookEntry>> Create(CashBookEntry e)
    {
        e.Id = 0;
        _db.CashBookEntries.Add(e);
        await _db.SaveChangesAsync();
        return Ok(e);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.CashBookEntries.FindAsync(id);
        if (e is null) return NotFound();
        _db.CashBookEntries.Remove(e);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/cashbook2")]
public class CashBook2Controller : ControllerBase
{
    private readonly PosDbContext _db;
    public CashBook2Controller(PosDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<CashBook2Entry>> Get([FromQuery] string? search)
    {
        var q = _db.CashBook2Entries.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(e => (e.DebitorName ?? "").Contains(search) || (e.CreditorName ?? "").Contains(search)
                          || (e.DebitorType ?? "").Contains(search) || (e.CreditorType ?? "").Contains(search));
        return await q.OrderByDescending(e => e.Dated).ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<CashBook2Entry>> Create(CashBook2Entry e)
    {
        e.Id = 0;
        _db.CashBook2Entries.Add(e);
        await _db.SaveChangesAsync();
        return Ok(e);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.CashBook2Entries.FindAsync(id);
        if (e is null) return NotFound();
        _db.CashBook2Entries.Remove(e);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
