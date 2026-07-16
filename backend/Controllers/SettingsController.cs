using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Models;
using POSModern.Api.Services;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class SettingsController : ControllerBase
{
    private readonly PosDbContext _db;
    private readonly ITenantProvider _tenant;
    public SettingsController(PosDbContext db, ITenantProvider tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    /// <summary>Returns the current store's branding (auto query-filtered to the tenant).</summary>
    [HttpGet]
    public async Task<StoreSetting> Get() => await GetOrCreateAsync();

    [HttpPut]
    public async Task<ActionResult<StoreSetting>> Update(StoreSetting input)
    {
        var s = await GetOrCreateAsync();
        s.StoreName = input.StoreName;
        s.Tagline = input.Tagline;
        s.LogoUrl = input.LogoUrl;
        s.Address = input.Address;
        s.Phone = input.Phone;
        s.Email = input.Email;
        s.Currency = string.IsNullOrWhiteSpace(input.Currency) ? "Rs" : input.Currency;
        s.ReceiptFooter = input.ReceiptFooter;
        await _db.SaveChangesAsync();
        return Ok(s);
    }

    private async Task<StoreSetting> GetOrCreateAsync()
    {
        // Platform admin (no tenant) just gets defaults — they don't own a store.
        if (_tenant.TenantId is null) return new StoreSetting();

        var s = await _db.StoreSettings.OrderBy(x => x.Id).FirstOrDefaultAsync();
        if (s is null)
        {
            s = new StoreSetting { TenantId = _tenant.TenantId.Value };
            _db.StoreSettings.Add(s);
            await _db.SaveChangesAsync();
        }
        return s;
    }
}
