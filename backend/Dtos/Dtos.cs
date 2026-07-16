namespace POSModern.Api.Dtos;

// ---- Auth ----
public record LoginRequest(string Email, string Password);
public record RegisterRequest(string Username, string Email, string Password, string UserGroup);
public record AuthResponse(string Token, UserDto User);
public record UserDto(int Id, string Username, string Email, string UserGroup, string? AvatarUrl, int? TenantId, bool IsPlatformAdmin);

// ---- Tenants (platform admin) ----
public record CreateTenantRequest(string Name, string Slug, string AdminUsername, string AdminEmail, string AdminPassword);
public record UpdateTenantRequest(string Name, string Slug, bool IsActive);
public record TenantDto(int Id, string Name, string Slug, bool IsActive, DateTime CreatedAt, int UserCount, string? AdminEmail);

// ---- Orders ----
public record OrderItemDto(int? StockItemId, string ItemName, int Quantity, decimal Price, decimal Discount, decimal TotalPrice, string? ImageUrl);
public record CreateOrderRequest(int? CustomerId, string? CustomerName, string PaymentType, decimal AmountPaid, List<OrderItemDto> Items, Guid? Uid = null);

public record PurchaseItemDto(int? StockItemId, string ItemName, int Quantity, decimal UnitPrice, decimal Discount, int Packing, decimal TotalPrice);
public record CreatePurchaseOrderRequest(int? SupplierId, string? SupplierName, string PaymentType, DateTime Dated, decimal AmountPaid, List<PurchaseItemDto> Items);

// ---- Quote ----
public record QuoteRequest(string? CustomerName, string ToEmail, string PaymentType, List<OrderItemDto> Items, string? Notes);

// ---- Reports ----
public record DateRangeRequest(DateTime From, DateTime To);
