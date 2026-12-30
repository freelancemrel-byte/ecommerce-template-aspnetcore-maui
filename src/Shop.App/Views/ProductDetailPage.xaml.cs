using Shop.App.Models;
using Shop.App.Services;

namespace Shop.App.Views;

[QueryProperty(nameof(ProductId), "id")]
public partial class ProductDetailPage : ContentPage
{
    private readonly ApiService _api;
    private readonly CartService _cart;
    private Product? _product;
    public int ProductId { get; set; }

    public ProductDetailPage(ApiService api, CartService cart)
    {
        InitializeComponent(); _api = api; _cart = cart;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var list = await _api.GetProductsAsync();
        _product = list.Items.FirstOrDefault(p => p.Id == ProductId);
        if (_product is null) return;
        NameLabel.Text = _product.Name;
        PriceLabel.Text = _product.PriceText;
        DescLabel.Text = _product.Description;
    }

    private async void OnAddToCart(object sender, EventArgs e)
    {
        if (_product is null) return;
        _cart.Add(_product);
        await DisplayAlert("Cart", $"{_product.Name} add ho gaya.", "OK");
    }
}
