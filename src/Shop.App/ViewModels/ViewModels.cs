using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Shop.App.Models;
using Shop.App.Services;

namespace Shop.App.ViewModels;

public partial class HomeViewModel(ApiService api) : ObservableObject
{
    [ObservableProperty] private string _storeName = "My Store";
    [ObservableProperty] private string _tagline = "";
    [ObservableProperty] private bool _isBusy;
    public ObservableCollection<Banner> Banners { get; } = new();
    public ObservableCollection<Category> Categories { get; } = new();
    public ObservableCollection<Product> Featured { get; } = new();

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            await api.RestoreSessionAsync();
            var status = await api.GetStoreStatusAsync();
            if (!status.IsSetupComplete)
            {
                await Shell.Current.GoToAsync("setup");
                return;
            }
            StoreName = status.Settings?.StoreName ?? "My Store";
            Tagline = status.Settings?.Tagline ?? "";
            Banners.Clear(); foreach (var b in await api.GetBannersAsync()) Banners.Add(b);
            Categories.Clear(); foreach (var c in await api.GetCategoriesAsync()) Categories.Add(c);
            Featured.Clear();
            foreach (var p in (await api.GetProductsAsync(featured: true)).Items) Featured.Add(p);
        }
        catch (Exception ex) { await Shell.Current.DisplayAlert("Error", ex.Message, "OK"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private Task OpenProduct(Product p) => Shell.Current.GoToAsync($"product?id={p.Id}");
}

public partial class ProductsViewModel(ApiService api, CartService cart) : ObservableObject
{
    [ObservableProperty] private string _search = "";
    [ObservableProperty] private bool _isBusy;
    public ObservableCollection<Product> Products { get; } = new();

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            Products.Clear();
            var list = await api.GetProductsAsync(string.IsNullOrWhiteSpace(Search) ? null : Search);
            foreach (var p in list.Items) Products.Add(p);
        }
        catch (Exception ex) { await Shell.Current.DisplayAlert("Error", ex.Message, "OK"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task AddToCart(Product p)
    {
        cart.Add(p);
        await Shell.Current.DisplayAlert("Cart", $"{p.Name} cart mein add ho gaya.", "OK");
    }

    [RelayCommand]
    private Task OpenProduct(Product p) => Shell.Current.GoToAsync($"product?id={p.Id}");
}

public partial class CartViewModel(CartService cart) : ObservableObject
{
    public ObservableCollection<CartItem> Items { get; } = new();
    [ObservableProperty] private decimal _total;

    [RelayCommand]
    public void Load()
    {
        Items.Clear(); foreach (var i in cart.Items) Items.Add(i);
        Total = cart.Total;
    }

    [RelayCommand]
    private void Remove(CartItem item) { cart.Remove(item); Load(); }

    [RelayCommand]
    private Task Checkout() => Shell.Current.GoToAsync("checkout");
}

public partial class OrdersViewModel(ApiService api) : ObservableObject
{
    public ObservableCollection<Order> Orders { get; } = new();
    [ObservableProperty] private bool _isBusy;

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            Orders.Clear();
            foreach (var o in await api.GetMyOrdersAsync()) Orders.Add(o);
        }
        catch { /* login nahi hai toh khaali */ }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private Task OpenOrder(Order o) => Shell.Current.GoToAsync($"order?id={o.Id}");
}

public partial class AccountViewModel(ApiService api) : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _email = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _phone = "";
    [ObservableProperty] private string _status = "";

    [RelayCommand]
    public async Task LoadAsync()
    {
        await api.RestoreSessionAsync();
        Status = api.IsLoggedIn ? $"Logged in: {api.UserName} ({api.Role})" : "Login karein";
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        try { await api.LoginAsync(Email, Password); await LoadAsync(); }
        catch (Exception ex) { await Shell.Current.DisplayAlert("Login fail", ex.Message, "OK"); }
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        try { await api.RegisterAsync(Name, Email, Password, Phone); await LoadAsync(); }
        catch (Exception ex) { await Shell.Current.DisplayAlert("Register fail", ex.Message, "OK"); }
    }

    [RelayCommand]
    private async Task LogoutAsync() { api.Logout(); await LoadAsync(); }

    [RelayCommand]
    private Task OpenAdmin() => Shell.Current.GoToAsync("admin");
}

/// <summary>WordPress-style setup wizard: store ki jaankari + admin account.</summary>
public partial class SetupViewModel(ApiService api) : ObservableObject
{
    [ObservableProperty] private string _storeName = "";
    [ObservableProperty] private string _tagline = "";
    [ObservableProperty] private string _primaryColor = "#e5322d";
    [ObservableProperty] private string _theme = "Classic";
    [ObservableProperty] private string _phone = "";
    [ObservableProperty] private string _address = "";
    [ObservableProperty] private string _adminName = "";
    [ObservableProperty] private string _adminEmail = "";
    [ObservableProperty] private string _adminPassword = "";
    [ObservableProperty] private bool _seedDemoData = true;
    [ObservableProperty] private decimal _shippingFee = 49;
    [ObservableProperty] private decimal _freeShippingAbove = 999;

    [RelayCommand]
    private async Task CreateStoreAsync()
    {
        try
        {
            await api.SetupStoreAsync(new
            {
                storeName = StoreName, tagline = Tagline, primaryColor = PrimaryColor,
                theme = Theme, currency = "INR", currencySymbol = "₹", taxPercent = 0,
                shippingFee = ShippingFee, freeShippingAbove = FreeShippingAbove,
                email = AdminEmail, phone = Phone, address = Address,
                adminName = AdminName, adminEmail = AdminEmail,
                adminPassword = AdminPassword, seedDemoData = SeedDemoData
            });
            await api.LoginAsync(AdminEmail, AdminPassword);
            await Shell.Current.DisplayAlert("🎉 Store ready!",
                "Aapka store ban gaya hai. Admin panel se products add karein.", "OK");
            await Shell.Current.GoToAsync("//home");
        }
        catch (Exception ex) { await Shell.Current.DisplayAlert("Setup fail", ex.Message, "OK"); }
    }
}

public partial class AdminViewModel(ApiService api) : ObservableObject
{
    public ObservableCollection<Order> Orders { get; } = new();
    [ObservableProperty] private string _reportText = "";
    [ObservableProperty] private string _newProductName = "";
    [ObservableProperty] private string _newProductPrice = "";
    [ObservableProperty] private string _newProductStock = "";

    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            Orders.Clear();
            foreach (var o in await api.GetAllOrdersAsync()) Orders.Add(o);
            ReportText = (await api.GetSalesReportAsync()).ToString() ?? "";
        }
        catch (Exception ex) { await Shell.Current.DisplayAlert("Admin", ex.Message, "OK"); }
    }

    [RelayCommand]
    private async Task AdvanceStatus(Order o)
    {
        var next = o.Status switch
        {
            0 => "Confirmed", 1 => "Packed", 2 => "Shipped",
            3 => "OutForDelivery", 4 => "Delivered", _ => null
        };
        if (next is null) return;
        await api.UpdateOrderStatusAsync(o.Id, next, $"Status: {next}");
        await LoadAsync();
    }

    [RelayCommand]
    private async Task AddProductAsync()
    {
        var categories = await api.GetCategoriesAsync();
        await api.CreateProductAsync(new
        {
            name = NewProductName, description = "", sku = Guid.NewGuid().ToString("N")[..8],
            price = decimal.Parse(NewProductPrice), compareAtPrice = (decimal?)null,
            stock = int.Parse(NewProductStock), imageUrl = "", isFeatured = false,
            categoryId = categories.FirstOrDefault()?.Id ?? 1
        });
        await Shell.Current.DisplayAlert("Done", "Product add ho gaya.", "OK");
    }
}
