using Microsoft.EntityFrameworkCore;
using POSModern.Api.Models;

namespace POSModern.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(PosDbContext db)
    {
        await db.Database.MigrateAsync();

        // Platform (vendor) super-admin — belongs to no tenant, onboards stores.
        if (!await db.Users.AnyAsync(u => u.IsPlatformAdmin))
        {
            db.Users.Add(new User
            {
                Username = "owner",
                Email = "owner@posmodern.app",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("owner123"),
                UserGroup = "Platform",
                IsPlatformAdmin = true,
                TenantId = null,
            });
            await db.SaveChangesAsync();
        }

        // A ready-to-use demo store so login works out of the box.
        if (!await db.Tenants.AnyAsync())
        {
            var tenant = new Tenant { Name = "Demo Electronics", Slug = "demo" };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();
            var tid = tenant.Id;

            db.StoreSettings.Add(new StoreSetting { TenantId = tid, StoreName = "Demo Electronics", Tagline = "Point of Sale" });
            db.Users.Add(new User
            {
                TenantId = tid,
                Username = "admin",
                Email = "admin@demo.pos",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                UserGroup = "Admin",
            });

            db.Customers.AddRange(
                new Customer { TenantId = tid, FirstName = "Ahmad", FullName = "Ahmad", ContactNo = "+92326659262", Address = "Lahore", Email = "ahmad@example.com" },
                new Customer { TenantId = tid, FirstName = "Bilal", FullName = "Bilal", Address = "Lahore" },
                new Customer { TenantId = tid, FirstName = "Test", LastName = "Customer", FullName = "Test Customer", ContactNo = "2323232", Address = "Lahore" }
            );
            db.Suppliers.AddRange(
                new Supplier { TenantId = tid, FirstName = "Bilal", FullName = "Bilal", ContactNo = "+923656595959", Address = "Lahore" },
                new Supplier { TenantId = tid, FirstName = "Test", LastName = "Supplier", FullName = "Test Supplier", ContactNo = "565656", Address = "Lahore" }
            );
            db.StockItems.AddRange(
                new StockItem { TenantId = tid, ItemName = "Laptop - Core i5", Category = "Laptops", Packing = 1, BuyPrice = 55000, SalePrice = 68000, Quantity = 12, AlertQuantity = 3, Remarks = "13-inch, 8GB RAM" },
                new StockItem { TenantId = tid, ItemName = "Wireless Mouse", Category = "Accessories", Packing = 1, BuyPrice = 800, SalePrice = 1500, Quantity = 60, AlertQuantity = 10 },
                new StockItem { TenantId = tid, ItemName = "USB-C Charger 65W", Category = "Chargers", Packing = 1, BuyPrice = 1200, SalePrice = 2200, Quantity = 40, AlertQuantity = 8 },
                new StockItem { TenantId = tid, ItemName = "Mechanical Keyboard", Category = "Accessories", Packing = 1, BuyPrice = 3500, SalePrice = 5500, Quantity = 25, AlertQuantity = 5 },
                new StockItem { TenantId = tid, ItemName = "27\" LED Monitor", Category = "Monitors", Packing = 1, BuyPrice = 22000, SalePrice = 28500, Quantity = 8, AlertQuantity = 2 },
                new StockItem { TenantId = tid, ItemName = "1TB SSD", Category = "Storage", Packing = 1, BuyPrice = 9000, SalePrice = 12500, Quantity = 30, AlertQuantity = 6 }
            );
            await db.SaveChangesAsync();

            db.Notifications.Add(new Notification
            {
                TenantId = tid,
                Title = "Welcome to POSModern",
                Message = "Your store is ready. Explore the dashboard to get started.",
                Type = "success"
            });
            await db.SaveChangesAsync();
        }
    }
}
