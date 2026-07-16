using System.ComponentModel.DataAnnotations;

namespace POSModern.Api.Models;

/// <summary>Every store-scoped entity carries the owning tenant's id.</summary>
public interface ITenantEntity
{
    int TenantId { get; set; }
}

/// <summary>A store/customer of the platform.</summary>
public class Tenant
{
    public int Id { get; set; }
    [MaxLength(200)] public string Name { get; set; } = string.Empty;
    [MaxLength(100)] public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class User
{
    public int Id { get; set; }
    public int? TenantId { get; set; }              // null for the platform (vendor) super-admin
    public bool IsPlatformAdmin { get; set; }
    [MaxLength(100)] public string Username { get; set; } = string.Empty;
    [MaxLength(200)] public string Email { get; set; } = string.Empty;   // globally unique — used to log in
    [MaxLength(300)] public string PasswordHash { get; set; } = string.Empty;
    [MaxLength(50)] public string UserGroup { get; set; } = "Admin";
    [MaxLength(500)] public string? AvatarUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Customer : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    [MaxLength(100)] public string FirstName { get; set; } = string.Empty;
    [MaxLength(100)] public string? LastName { get; set; }
    [MaxLength(200)] public string? FullName { get; set; }
    [MaxLength(50)] public string? ContactNo { get; set; }
    [MaxLength(500)] public string? Address { get; set; }
    [MaxLength(200)] public string? Email { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Supplier : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    [MaxLength(100)] public string FirstName { get; set; } = string.Empty;
    [MaxLength(100)] public string? LastName { get; set; }
    [MaxLength(200)] public string? FullName { get; set; }
    [MaxLength(50)] public string? ContactNo { get; set; }
    [MaxLength(500)] public string? Address { get; set; }
    [MaxLength(200)] public string? Email { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class StockItem : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    [MaxLength(200)] public string ItemName { get; set; } = string.Empty;
    [MaxLength(200)] public string? UrduName { get; set; }
    [MaxLength(100)] public string? Category { get; set; }
    public int Packing { get; set; } = 1;
    public decimal BuyPrice { get; set; }
    public decimal SalePrice { get; set; }
    public int Quantity { get; set; }
    public int AlertQuantity { get; set; } = 5;
    [MaxLength(1000)] public string? Remarks { get; set; }
    [MaxLength(500)] public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Order : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public Guid Uid { get; set; }   // client-generated id; makes offline sync idempotent
    public int OrderNumber { get; set; }
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    [MaxLength(200)] public string? CustomerName { get; set; }
    [MaxLength(50)] public string PaymentType { get; set; } = "Cash";
    public decimal TotalPrice { get; set; }
    public decimal TotalDiscount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal AmountPaid { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public int OrderId { get; set; }
    public int? StockItemId { get; set; }
    [MaxLength(200)] public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Discount { get; set; }
    public decimal TotalPrice { get; set; }
    [MaxLength(500)] public string? ImageUrl { get; set; }
}

public class PurchaseOrder : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public int OrderNumber { get; set; }
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    [MaxLength(200)] public string? SupplierName { get; set; }
    [MaxLength(50)] public string PaymentType { get; set; } = "Cash";
    public DateTime Dated { get; set; } = DateTime.UtcNow;
    public decimal TotalPrice { get; set; }
    public decimal TotalDiscount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal AmountPaid { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<PurchaseOrderItem> Items { get; set; } = new();
}

public class PurchaseOrderItem : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public int PurchaseOrderId { get; set; }
    public int? StockItemId { get; set; }
    [MaxLength(200)] public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public int Packing { get; set; } = 1;
    public decimal TotalPrice { get; set; }
    public DateTime Dated { get; set; } = DateTime.UtcNow;
}

public class CashBookEntry : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public DateTime Dated { get; set; } = DateTime.UtcNow;
    [MaxLength(50)] public string Type { get; set; } = string.Empty;   // Income / Expense
    public decimal Amount { get; set; }
    [MaxLength(50)] public string AmountType { get; set; } = "Cash";   // Cash / Bank
    [MaxLength(1000)] public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class CashBook2Entry : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    [MaxLength(50)] public string? DebitorType { get; set; }
    [MaxLength(200)] public string? DebitorName { get; set; }
    [MaxLength(1000)] public string? DebitorDescription { get; set; }
    public decimal DebitorAmount { get; set; }
    [MaxLength(50)] public string? CreditorType { get; set; }
    [MaxLength(200)] public string? CreditorName { get; set; }
    [MaxLength(1000)] public string? CreditorDescription { get; set; }
    public decimal CreditorAmount { get; set; }
    public DateTime Dated { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class StoreSetting : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    [MaxLength(200)] public string StoreName { get; set; } = "POSModern Electronics";
    [MaxLength(200)] public string? Tagline { get; set; } = "Point of Sale";
    [MaxLength(500)] public string? LogoUrl { get; set; }
    [MaxLength(500)] public string? Address { get; set; } = "Lahore, Pakistan";
    [MaxLength(50)] public string? Phone { get; set; } = "+92 300 0000000";
    [MaxLength(200)] public string? Email { get; set; } = "support@posmodern.local";
    [MaxLength(10)] public string Currency { get; set; } = "Rs";
    [MaxLength(500)] public string? ReceiptFooter { get; set; } = "Thank you for your business!";
}

public class Notification : ITenantEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public int? UserId { get; set; }
    [MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(1000)] public string Message { get; set; } = string.Empty;
    [MaxLength(50)] public string Type { get; set; } = "info";  // info / success / warning / error
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SyncLog
{
    public int Id { get; set; }
    public DateTime SyncedAt { get; set; } = DateTime.UtcNow;
    public int RecordsPushed { get; set; }
    public bool Success { get; set; }
    [MaxLength(1000)] public string? Message { get; set; }
}
