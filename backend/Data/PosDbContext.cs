using Microsoft.EntityFrameworkCore;
using POSModern.Api.Models;
using POSModern.Api.Services;

namespace POSModern.Api.Data;

public class PosDbContext : DbContext
{
    private readonly int? _tenantId;

    public PosDbContext(DbContextOptions<PosDbContext> options, ITenantProvider? tenant = null) : base(options)
    {
        _tenantId = tenant?.TenantId;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<CashBookEntry> CashBookEntries => Set<CashBookEntry>();
    public DbSet<CashBook2Entry> CashBook2Entries => Set<CashBook2Entry>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<StoreSetting> StoreSettings => Set<StoreSetting>();
    public DbSet<SyncLog> SyncLogs => Set<SyncLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        foreach (var entity in b.Model.GetEntityTypes())
        {
            foreach (var prop in entity.GetProperties()
                         .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                prop.SetPrecision(18);
                prop.SetScale(2);
            }
        }

        b.Entity<Order>().HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PurchaseOrder>().HasMany(o => o.Items).WithOne().HasForeignKey(i => i.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Tenant>().HasIndex(t => t.Slug).IsUnique();
        b.Entity<Order>().HasIndex(o => o.Uid).IsUnique();
        b.Entity<Order>().Property(o => o.Uid).HasDefaultValueSql("NEWID()");

        // Row-level tenant isolation: every ITenantEntity is filtered to the current tenant.
        b.Entity<Customer>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<Supplier>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<StockItem>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<Order>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<OrderItem>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<PurchaseOrder>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<PurchaseOrderItem>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<CashBookEntry>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<CashBook2Entry>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<Notification>().HasQueryFilter(e => e.TenantId == _tenantId);
        b.Entity<StoreSetting>().HasQueryFilter(e => e.TenantId == _tenantId);
    }

    public override int SaveChanges()
    {
        StampTenant();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTenant();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Stamps the current tenant on newly added rows that don't already carry one.</summary>
    private void StampTenant()
    {
        if (_tenantId is not int tid) return;
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
            if (entry.State == EntityState.Added && entry.Entity.TenantId == 0)
                entry.Entity.TenantId = tid;
    }
}
