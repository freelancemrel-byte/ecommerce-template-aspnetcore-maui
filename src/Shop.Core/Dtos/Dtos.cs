namespace Shop.Core.Dtos;

public record SetupRequest(string StoreName, string Tagline, string PrimaryColor, string Theme,
    string Currency, string CurrencySymbol, decimal TaxPercent, decimal ShippingFee,
    decimal FreeShippingAbove, string Email, string Phone, string Address,
    string AdminName, string AdminEmail, string AdminPassword, bool SeedDemoData);

public record RegisterRequest(string Name, string Email, string Password, string Phone);
public record LoginRequest(string Email, string Password);
public record AuthResponse(string Token, string Name, string Email, string Role);

public record ProductRequest(string Name, string Description, string Sku, decimal Price,
    decimal? CompareAtPrice, int Stock, string ImageUrl, bool IsFeatured, int CategoryId);
public record CategoryRequest(string Name, string ImageUrl, int SortOrder);
public record CouponRequest(string Code, decimal DiscountPercent, decimal MinOrderAmount, DateTime? ExpiresAt);
public record BannerRequest(string Title, string ImageUrl, string LinkUrl, int SortOrder);
public record ReviewRequest(int ProductId, int Rating, string Comment);

public record CartItemRequest(int ProductId, int Quantity);
public record CheckoutRequest(string CustomerName, string Phone, string Address, string City,
    string Pincode, string PaymentMethod, string? CouponCode, List<CartItemRequest> Items);
public record OrderStatusRequest(string Status, string Note, string? TrackingId, string? CourierName);

public record SalesReport(decimal TotalSales, int TotalOrders, decimal AverageOrderValue,
    int PendingOrders, int DeliveredOrders, List<TopProduct> TopProducts,
    List<DaySales> Last7Days, List<LowStock> LowStockProducts);
public record TopProduct(string Name, int QuantitySold, decimal Revenue);
public record DaySales(string Date, decimal Sales, int Orders);
public record LowStock(string Name, string Sku, int Stock);
