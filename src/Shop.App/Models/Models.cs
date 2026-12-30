namespace Shop.App.Models;

public class StoreStatus
{
    public bool IsSetupComplete { get; set; }
    public StoreInfo? Settings { get; set; }
}
public class StoreInfo
{
    public string StoreName { get; set; } = "";
    public string Tagline { get; set; } = "";
    public string PrimaryColor { get; set; } = "#e5322d";
    public string CurrencySymbol { get; set; } = "₹";
    public string Phone { get; set; } = "";
    public string SupportWhatsApp { get; set; } = "";
}
public class Category { public int Id { get; set; } public string Name { get; set; } = ""; }
public class Product
{
    public int Id { get; set; } public string Name { get; set; } = "";
    public string Description { get; set; } = ""; public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; } public int Stock { get; set; }
    public string ImageUrl { get; set; } = ""; public int CategoryId { get; set; }
    public string PriceText => $"₹{Price:0}";
}
public class ProductList { public int Total { get; set; } public List<Product> Items { get; set; } = new(); }
public class Banner { public int Id { get; set; } public string Title { get; set; } = ""; public string ImageUrl { get; set; } = ""; }
public class CartItem { public Product Product { get; set; } = new(); public int Quantity { get; set; }
    public decimal Total => Product.Price * Quantity; }
public class Order
{
    public int Id { get; set; } public string OrderNumber { get; set; } = "";
    public decimal Total { get; set; } public int Status { get; set; }
    public string PaymentMethod { get; set; } = ""; public DateTime CreatedAt { get; set; }
    public string TrackingId { get; set; } = ""; public string CourierName { get; set; } = "";
    public List<OrderItem> Items { get; set; } = new();
    public List<Tracking> Tracking { get; set; } = new();
    public string StatusText => ((Shop.Core.Entities.OrderStatus)Status).ToString();
}
public class OrderItem { public string ProductName { get; set; } = ""; public decimal UnitPrice { get; set; } public int Quantity { get; set; } }
public class Tracking { public int Status { get; set; } public string Note { get; set; } = ""; public DateTime CreatedAt { get; set; }
    public string StatusText => ((Shop.Core.Entities.OrderStatus)Status).ToString(); }
public class AuthResult { public string Token { get; set; } = ""; public string Name { get; set; } = ""; public string Role { get; set; } = ""; }
