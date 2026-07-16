using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Dtos;
using POSModern.Api.Models;

namespace POSModern.Api.Controllers;

/// <summary>Platform-admin only: onboard and manage stores (tenants).</summary>
[ApiController]
[Authorize(Policy = "PlatformAdmin")]
[Route("api/[controller]")]
public class TenantsController : ControllerBase
{
    private readonly PosDbContext _db;
    public TenantsController(PosDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<TenantDto>> Get()
    {
        var tenants = await _db.Tenants.OrderByDescending(t => t.Id).ToListAsync();
        var users = await _db.Users.Where(u => u.TenantId != null).ToListAsync();
        return tenants.Select(t =>
        {
            var tUsers = users.Where(u => u.TenantId == t.Id).ToList();
            var admin = tUsers.FirstOrDefault(u => u.UserGroup == "Admin") ?? tUsers.FirstOrDefault();
            return new TenantDto(t.Id, t.Name, t.Slug, t.IsActive, t.CreatedAt, tUsers.Count, admin?.Email);
        });
    }

    /// <summary>Creates a store: the tenant, its branding row, and the store's first admin login — all automatic.</summary>
    [HttpPost]
    public async Task<ActionResult<TenantDto>> Create(CreateTenantRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name)) return BadRequest(new { message = "Store name is required." });
        if (string.IsNullOrWhiteSpace(req.AdminEmail)) return BadRequest(new { message = "Admin email is required." });

        var slug = string.IsNullOrWhiteSpace(req.Slug) ? Slugify(req.Name) : Slugify(req.Slug);
        if (await _db.Tenants.AnyAsync(t => t.Slug == slug))
            return Conflict(new { message = $"A store with slug '{slug}' already exists." });
        if (await _db.Users.AnyAsync(u => u.Email == req.AdminEmail))
            return Conflict(new { message = "A user with that email already exists." });

        var tenant = new Tenant { Name = req.Name, Slug = slug };
        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync();   // assigns tenant.Id

        _db.StoreSettings.Add(new StoreSetting
        {
            TenantId = tenant.Id,
            StoreName = req.Name,
            Tagline = "Point of Sale",
        });
        _db.Users.Add(new User
        {
            TenantId = tenant.Id,
            Username = string.IsNullOrWhiteSpace(req.AdminUsername) ? "admin" : req.AdminUsername,
            Email = req.AdminEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                string.IsNullOrWhiteSpace(req.AdminPassword) ? "changeme123" : req.AdminPassword),
            UserGroup = "Admin",
        });
        await _db.SaveChangesAsync();

        return Ok(new TenantDto(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive, tenant.CreatedAt, 1, req.AdminEmail));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TenantDto>> Update(int id, UpdateTenantRequest req)
    {
        var t = await _db.Tenants.FindAsync(id);
        if (t is null) return NotFound();
        if (string.IsNullOrWhiteSpace(req.Name)) return BadRequest(new { message = "Store name is required." });

        var slug = string.IsNullOrWhiteSpace(req.Slug) ? Slugify(req.Name) : Slugify(req.Slug);
        if (await _db.Tenants.AnyAsync(x => x.Slug == slug && x.Id != id))
            return Conflict(new { message = $"Another store already uses slug '{slug}'." });

        t.Name = req.Name;
        t.Slug = slug;
        t.IsActive = req.IsActive;

        // Keep the store's displayed name in sync (bypass tenant filter — we're the platform admin).
        var setting = await _db.StoreSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == id);
        if (setting is not null) setting.StoreName = req.Name;

        await _db.SaveChangesAsync();

        var users = await _db.Users.Where(u => u.TenantId == id).ToListAsync();
        var admin = users.FirstOrDefault(u => u.UserGroup == "Admin") ?? users.FirstOrDefault();
        return Ok(new TenantDto(t.Id, t.Name, t.Slug, t.IsActive, t.CreatedAt, users.Count, admin?.Email));
    }

    [HttpPost("{id:int}/toggle")]
    public async Task<IActionResult> Toggle(int id)
    {
        var t = await _db.Tenants.FindAsync(id);
        if (t is null) return NotFound();
        t.IsActive = !t.IsActive;
        await _db.SaveChangesAsync();
        return Ok(new { t.Id, t.IsActive });
    }

    private static string Slugify(string s) =>
        Regex.Replace(s.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
}
