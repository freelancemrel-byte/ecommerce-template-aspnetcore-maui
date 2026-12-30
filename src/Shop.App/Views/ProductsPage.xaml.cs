using Shop.App.ViewModels;

namespace Shop.App.Views;

public partial class ProductsPage : ContentPage
{
    private readonly ProductsViewModel _vm;
    public ProductsPage(ProductsViewModel vm) { InitializeComponent(); _vm = vm; BindingContext = vm; }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_vm.LoadCommand.CanExecute(null)) _vm.LoadCommand.Execute(null);
    }
}
