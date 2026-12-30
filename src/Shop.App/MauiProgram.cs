using Microsoft.Extensions.Logging;
using Shop.App.Services;
using Shop.App.ViewModels;
using Shop.App.Views;

namespace Shop.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
#if DEBUG
        builder.Logging.AddDebug();
#endif
        builder.Services.AddSingleton<ApiService>();
        builder.Services.AddSingleton<CartService>();
        builder.Services.AddTransient<HomeViewModel>();
        builder.Services.AddTransient<ProductsViewModel>();
        builder.Services.AddTransient<CartViewModel>();
        builder.Services.AddTransient<OrdersViewModel>();
        builder.Services.AddTransient<AccountViewModel>();
        builder.Services.AddTransient<SetupViewModel>();
        builder.Services.AddTransient<AdminViewModel>();
        builder.Services.AddTransient<HomePage>();
        builder.Services.AddTransient<ProductsPage>();
        builder.Services.AddTransient<ProductDetailPage>();
        builder.Services.AddTransient<CartPage>();
        builder.Services.AddTransient<CheckoutPage>();
        builder.Services.AddTransient<OrdersPage>();
        builder.Services.AddTransient<OrderDetailPage>();
        builder.Services.AddTransient<AccountPage>();
        builder.Services.AddTransient<SetupPage>();
        builder.Services.AddTransient<AdminPage>();
        return builder.Build();
    }
}
