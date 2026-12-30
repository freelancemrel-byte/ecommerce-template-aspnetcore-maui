using Shop.App.Services;

namespace Shop.App.Views;

public partial class CheckoutPage : ContentPage
{
    private readonly ApiService _api;
    private readonly CartService _cart;

    public CheckoutPage(ApiService api, CartService cart)
    {
        InitializeComponent(); _api = api; _cart = cart;
        PaymentPicker.SelectedIndex = 0;
    }

    private async void OnPlaceOrder(object sender, EventArgs e)
    {
        try
        {
            var order = await _api.CheckoutAsync(new
            {
                customerName = NameEntry.Text, phone = PhoneEntry.Text,
                address = AddressEntry.Text, city = CityEntry.Text,
                pincode = PincodeEntry.Text,
                paymentMethod = (PaymentPicker.SelectedItem?.ToString() ?? "COD").StartsWith("COD") ? "COD" : "Online",
                couponCode = string.IsNullOrWhiteSpace(CouponEntry.Text) ? null : CouponEntry.Text,
                items = _cart.Items.Select(i => new { productId = i.Product.Id, quantity = i.Quantity }).ToList()
            });
            _cart.Clear();
            var method = PaymentPicker.SelectedItem?.ToString() ?? "COD";
            if (method.StartsWith("Razorpay"))
            {
                await DisplayAlert("Payment", "Razorpay checkout khul raha hai…", "OK");
                await Browser.OpenAsync(_api.RazorpayCheckoutUrl(order.Id),
                    BrowserLaunchMode.SystemPreferred);
            }
            else if (method.StartsWith("Stripe"))
            {
                var url = await _api.CreateStripeSessionUrlAsync(order.Id);
                await Browser.OpenAsync(url, BrowserLaunchMode.SystemPreferred);
            }
            else
            {
                await DisplayAlert("🎉 Order ho gaya!",
                    $"Order number: {order.OrderNumber}\nTotal: ₹{order.Total:0} (COD)", "OK");
            }
            await Shell.Current.GoToAsync("//orders");
        }
        catch (Exception ex) { await DisplayAlert("Order fail", ex.Message, "OK"); }
    }
}
