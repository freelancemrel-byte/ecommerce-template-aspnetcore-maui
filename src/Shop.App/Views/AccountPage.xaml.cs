using Shop.App.ViewModels;

namespace Shop.App.Views;

public partial class AccountPage : ContentPage
{
    private readonly AccountViewModel _vm;
    public AccountPage(AccountViewModel vm) { InitializeComponent(); _vm = vm; BindingContext = vm; }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_vm.LoadCommand.CanExecute(null)) _vm.LoadCommand.Execute(null);
    }
}
