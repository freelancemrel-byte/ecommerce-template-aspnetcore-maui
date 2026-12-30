using Shop.App.ViewModels;

namespace Shop.App.Views;

public partial class OrdersPage : ContentPage
{
    private readonly OrdersViewModel _vm;
    public OrdersPage(OrdersViewModel vm) { InitializeComponent(); _vm = vm; BindingContext = vm; }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_vm.LoadCommand.CanExecute(null)) _vm.LoadCommand.Execute(null);
    }
}
