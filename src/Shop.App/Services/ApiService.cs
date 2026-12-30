using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Shop.App.Models;

namespace Shop.App.Services;

/// <summary>API client. Base URL apne server se badlein.</summary>
public class ApiService
{
    // Android emulator ke liye 10.0.2.2, asli phone/server ke liye apna domain/IP.
    public string BaseUrl { get; set; } =
        Preferences.Get("api_base", "http://10.0.2.2:5000");
    private readonly HttpClient _http = new();
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    public string? Token { get; private set; }
    public string? UserName { get; private set; }
    public string? Role { get; private set; }
    public bool IsLoggedIn => Token is not null;
    public bool IsAdmin => Role == "Admin";

    public async Task RestoreSessionAsync()
    {
        Token = await SecureStorage.GetAsync("jwt");
        UserName = await SecureStorage.GetAsync("name");
        Role = await SecureStorage.GetAsync("role");
    }

    private HttpRequestMessage Req(HttpMethod method, string path, object? body = null)
    {
        var req = new HttpRequestMessage(method, BaseUrl.TrimEnd('/') + path);
        if (Token is not null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        if (body is not null) req.Content = JsonContent.Create(body);
        return req;
    }

    private async Task<T> Send<T>(HttpMethod method, string path, object? body = null)
    {
        var res = await _http.SendAsync(Req(method, path, body));
        if (!res.IsSuccessStatusCode)
            throw new Exception(await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public Task<StoreStatus> GetStoreStatusAsync() => Send<StoreStatus>(HttpMethod.Get, "/api/store/status");
    public Task<object> SetupStoreAsync(object payload) => Send<object>(HttpMethod.Post, "/api/store/setup", payload);
    public Task<List<Banner>> GetBannersAsync() => Send<List<Banner>>(HttpMethod.Get, "/api/store/banners");
    public Task<List<Category>> GetCategoriesAsync() => Send<List<Category>>(HttpMethod.Get, "/api/products/categories");
    public Task<ProductList> GetProductsAsync(string? search = null, int? categoryId = null, bool featured = false) =>
        Send<ProductList>(HttpMethod.Get,
            $"/api/products?pageSize=50&featured={featured}" +
            (search is null ? "" : $"&search={Uri.EscapeDataString(search)}") +
            (categoryId is null ? "" : $"&categoryId={categoryId}"));
    public Task<List<Order>> GetMyOrdersAsync() => Send<List<Order>>(HttpMethod.Get, "/api/orders/my");
    public Task<List<Order>> GetAllOrdersAsync() => Send<List<Order>>(HttpMethod.Get, "/api/orders");
    public Task<Order> CheckoutAsync(object payload) => Send<Order>(HttpMethod.Post, "/api/orders/checkout", payload);
    public Task<Order> UpdateOrderStatusAsync(int id, string status, string note) =>
        Send<Order>(HttpMethod.Patch, $"/api/orders/{id}/status", new { status, note });
    public Task<object> GetSalesReportAsync() => Send<object>(HttpMethod.Get, "/api/reports/sales");
    public Task<Product> CreateProductAsync(object payload) => Send<Product>(HttpMethod.Post, "/api/products", payload);
    public string RazorpayCheckoutUrl(int orderId) =>
        $"{BaseUrl.TrimEnd('/')}/api/payments/razorpay/checkout/{orderId}?token={Token}";
    public async Task<string> CreateStripeSessionUrlAsync(int orderId)
    {
        var r = await Send<Dictionary<string, string>>(HttpMethod.Post,
            $"/api/payments/stripe/session/{orderId}");
        return r["url"];
    }
    public string InvoiceUrl(int orderId) => $"{BaseUrl.TrimEnd('/')}/api/orders/{orderId}/invoice";

    public async Task LoginAsync(string email, string password)
    {
        var r = await Send<AuthResult>(HttpMethod.Post, "/api/auth/login", new { email, password });
        await SaveSession(r);
    }
    public async Task RegisterAsync(string name, string email, string password, string phone)
    {
        var r = await Send<AuthResult>(HttpMethod.Post, "/api/auth/register",
            new { name, email, password, phone });
        await SaveSession(r);
    }
    private async Task SaveSession(AuthResult r)
    {
        Token = r.Token; UserName = r.Name; Role = r.Role;
        await SecureStorage.SetAsync("jwt", r.Token);
        await SecureStorage.SetAsync("name", r.Name);
        await SecureStorage.SetAsync("role", r.Role);
    }
    public void Logout()
    {
        Token = UserName = Role = null;
        SecureStorage.RemoveAll();
    }
}

public class CartService
{
    public List<CartItem> Items { get; } = new();
    public decimal Total => Items.Sum(i => i.Total);
    public int Count => Items.Sum(i => i.Quantity);
    public void Add(Product p)
    {
        var existing = Items.FirstOrDefault(i => i.Product.Id == p.Id);
        if (existing is null) Items.Add(new CartItem { Product = p, Quantity = 1 });
        else existing.Quantity++;
    }
    public void Remove(CartItem item) => Items.Remove(item);
    public void Clear() => Items.Clear();
}
