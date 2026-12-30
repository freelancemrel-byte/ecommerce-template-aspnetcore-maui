using Shop.App.ViewModels;

namespace Shop.App.Views;

public partial class CartPage : ContentPage
{
    private readonly CartViewModel _vm;
    public CartPage(CartViewModel vm) { InitializeComponent(); _vm = vm; BindingContext = vm; }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_vm.LoadCommand.CanExecute(null)) _vm.LoadCommand.Execute(null);
    }
}
