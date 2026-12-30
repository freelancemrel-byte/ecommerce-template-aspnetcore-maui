using Shop.App.Views;

namespace Shop.App;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("product", typeof(ProductDetailPage));
        Routing.RegisterRoute("checkout", typeof(CheckoutPage));
        Routing.RegisterRoute("order", typeof(OrderDetailPage));
        Routing.RegisterRoute("setup", typeof(SetupPage));
        Routing.RegisterRoute("admin", typeof(AdminPage));
    }
}
