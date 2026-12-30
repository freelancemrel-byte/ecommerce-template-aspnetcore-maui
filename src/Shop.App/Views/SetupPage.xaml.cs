using Shop.App.ViewModels;

namespace Shop.App.Views;

public partial class SetupPage : ContentPage
{
    public SetupPage(SetupViewModel vm) { InitializeComponent(); BindingContext = vm; }
}
