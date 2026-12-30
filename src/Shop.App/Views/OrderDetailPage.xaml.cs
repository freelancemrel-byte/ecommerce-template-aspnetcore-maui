using Shop.App.Services;

namespace Shop.App.Views;

[QueryProperty(nameof(OrderId), "id")]
public partial class OrderDetailPage : ContentPage
{
    private readonly ApiService _api;
    public int OrderId { get; set; }

    public OrderDetailPage(ApiService api) { InitializeComponent(); _api = api; }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var orders = _api.IsAdmin ? await _api.GetAllOrdersAsync() : await _api.GetMyOrdersAsync();
        var o = orders.FirstOrDefault(x => x.Id == OrderId);
        if (o is null) return;
        TitleLabel.Text = o.OrderNumber;
        StatusLabel.Text = o.StatusText +
            (string.IsNullOrEmpty(o.TrackingId) ? "" : $" · {o.CourierName} {o.TrackingId}");
        ItemsLabel.Text = string.Join("\n", o.Items.Select(i =>
            $"• {i.ProductName} × {i.Quantity} = ₹{i.UnitPrice * i.Quantity:0}")) +
            $"\nTotal: ₹{o.Total:0} ({o.PaymentMethod})";
        TrackingLabel.Text = string.Join("\n", o.Tracking.Select(t =>
            $"✓ {t.StatusText} — {t.Note} ({t.CreatedAt:dd MMM, hh:mm tt})"));
    }

    private async void OnInvoice(object sender, EventArgs e) =>
        await Browser.OpenAsync(_api.InvoiceUrl(OrderId), BrowserLaunchMode.SystemPreferred);
}
