using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Core.Entities;

namespace Shop.Api.Controllers;

/// <summary>
/// Payment gateways: Razorpay (India/UPI) + Stripe (international cards).
/// Keys appsettings.json ke "Payments" section mein daalein — code badalne ki zaroorat nahi.
/// Flow: checkout se order banao (Unpaid) → gateway order/session banao →
/// customer pay kare → signature/webhook verify → order Paid.
/// </summary>
[ApiController]
[Route("api/payments")]
public class PaymentsController(ShopDbContext db, IConfiguration config,
    IHttpClientFactory httpFactory) : ControllerBase
{
    private string RazorpayKey => config["Payments:Razorpay:KeyId"] ?? "";
    private string RazorpaySecret => config["Payments:Razorpay:KeySecret"] ?? "";
    private string StripeSecret => config["Payments:Stripe:SecretKey"] ?? "";
    private string StripeWebhookSecret => config["Payments:Stripe:WebhookSecret"] ?? "";

    // ---------- Razorpay ----------
    [HttpPost("razorpay/order/{orderId:int}"), Authorize]
    public async Task<IActionResult> RazorpayOrder(int orderId)
    {
        if (string.IsNullOrEmpty(RazorpayKey)) return BadRequest("Razorpay keys set nahi hain.");
        var order = await db.Orders.FindAsync(orderId);
        if (order is null) return NotFound();
        if (order.IsPaid) return BadRequest("Order pehle se paid hai.");

        var http = httpFactory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{RazorpayKey}:{RazorpaySecret}")));
        var payload = JsonSerializer.Serialize(new
        {
            amount = (int)(order.Total * 100), // paise
            currency = "INR",
            receipt = order.OrderNumber
        });
        var res = await http.PostAsync("https://api.razorpay.com/v1/orders",
            new StringContent(payload, Encoding.UTF8, "application/json"));
        var json = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode) return BadRequest("Razorpay order fail: " + json);
        using var doc = JsonDocument.Parse(json);
        var razorpayOrderId = doc.RootElement.GetProperty("id").GetString();
        order.PaymentId = razorpayOrderId ?? "";
        await db.SaveChangesAsync();
        return Ok(new { keyId = RazorpayKey, razorpayOrderId, amount = order.Total,
            currency = "INR", orderNumber = order.OrderNumber });
    }

    public record RazorpayVerify(int OrderId, string RazorpayOrderId,
        string RazorpayPaymentId, string RazorpaySignature);

    [HttpPost("razorpay/verify"), Authorize]
    public async Task<IActionResult> RazorpayVerifyPayment(RazorpayVerify req)
    {
        var expected = HmacSha256Hex(RazorpaySecret,
            $"{req.RazorpayOrderId}|{req.RazorpayPaymentId}");
        if (!FixedEquals(expected, req.RazorpaySignature))
            return BadRequest("Payment signature galat hai.");
        var order = await db.Orders.FindAsync(req.OrderId);
        if (order is null || order.PaymentId != req.RazorpayOrderId) return NotFound();
        order.IsPaid = true;
        order.PaymentMethod = "Razorpay";
        order.Tracking.Add(new OrderTracking { Status = order.Status,
            Note = $"Payment mil gaya (Razorpay {req.RazorpayPaymentId})" });
        await db.SaveChangesAsync();
        return Ok(new { paid = true, order.OrderNumber });
    }

    /// <summary>MAUI app ke liye Razorpay checkout page (browser/WebView mein khulta hai).</summary>
    [HttpGet("razorpay/checkout/{orderId:int}")]
    public async Task<IActionResult> RazorpayCheckoutPage(int orderId)
    {
        var order = await db.Orders.FindAsync(orderId);
        if (order is null) return NotFound();
        var settings = await db.StoreSettings.FirstAsync();
        var html = $$"""
        <html><head><meta name="viewport" content="width=device-width,initial-scale=1">
        <title>Pay {{order.OrderNumber}}</title></head><body style="font-family:Arial;text-align:center;padding:40px">
        <h2>{{settings.StoreName}}</h2><p>Order {{order.OrderNumber}} · ₹{{order.Total:0.00}}</p>
        <button id="pay" style="background:#e5322d;color:#fff;border:0;padding:16px 32px;border-radius:12px;font-size:17px">Pay Now</button>
        <p id="msg"></p>
        <script src="https://checkout.razorpay.com/v1/checkout.js"></script>
        <script>
        document.getElementById('pay').onclick = async () => {
          const token = new URLSearchParams(location.search).get('token');
          const r = await fetch('/api/payments/razorpay/order/{{orderId}}',
            {method:'POST', headers:{Authorization:'Bearer '+token}});
          const d = await r.json();
          if(!r.ok){ document.getElementById('msg').textContent = JSON.stringify(d); return; }
          const rzp = new Razorpay({ key:d.keyId, amount:d.amount*100, currency:d.currency,
            order_id:d.razorpayOrderId, name:'{{settings.StoreName}}',
            handler: async (resp) => {
              const v = await fetch('/api/payments/razorpay/verify', {method:'POST',
                headers:{'Content-Type':'application/json',Authorization:'Bearer '+token},
                body: JSON.stringify({orderId:{{orderId}}, razorpayOrderId:resp.razorpay_order_id,
                  razorpayPaymentId:resp.razorpay_payment_id, razorpaySignature:resp.razorpay_signature})});
              document.getElementById('msg').textContent = v.ok
                ? '✅ Payment ho gaya! App par wapas jayein.' : 'Payment verify fail hua.';
            }});
          rzp.open();
        };
        </script></body></html>
        """;
        return Content(html, "text/html", Encoding.UTF8);
    }

    // ---------- Stripe ----------
    [HttpPost("stripe/session/{orderId:int}"), Authorize]
    public async Task<IActionResult> StripeSession(int orderId)
    {
        if (string.IsNullOrEmpty(StripeSecret)) return BadRequest("Stripe key set nahi hai.");
        var order = await db.Orders.FindAsync(orderId);
        if (order is null) return NotFound();
        if (order.IsPaid) return BadRequest("Order pehle se paid hai.");
        var settings = await db.StoreSettings.FirstAsync();
        var baseUrl = $"{Request.Scheme}://{Request.Host}";

        var http = httpFactory.CreateClient();
        http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", StripeSecret);
        var form = new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["success_url"] = baseUrl + "/api/payments/stripe/success?order=" + order.OrderNumber,
            ["cancel_url"] = baseUrl + "/api/payments/stripe/cancel",
            ["client_reference_id"] = order.Id.ToString(),
            ["line_items[0][quantity]"] = "1",
            ["line_items[0][price_data][currency]"] = settings.Currency.ToLowerInvariant(),
            ["line_items[0][price_data][unit_amount]"] = ((int)(order.Total * 100)).ToString(),
            ["line_items[0][price_data][product_data][name]"] = $"Order {order.OrderNumber} - {settings.StoreName}",
        };
        var res = await http.PostAsync("https://api.stripe.com/v1/checkout/sessions",
            new FormUrlEncodedContent(form));
        var json = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode) return BadRequest("Stripe session fail: " + json);
        using var doc = JsonDocument.Parse(json);
        order.PaymentId = doc.RootElement.GetProperty("id").GetString() ?? "";
        await db.SaveChangesAsync();
        return Ok(new { url = doc.RootElement.GetProperty("url").GetString() });
    }

    [HttpGet("stripe/success")]
    public IActionResult StripeSuccess() =>
        Content("<html><body style='font-family:Arial;text-align:center;padding:40px'>" +
                "<h2>✅ Payment ho gaya!</h2><p>App par wapas jayein.</p></body></html>", "text/html");

    [HttpGet("stripe/cancel")]
    public IActionResult StripeCancel() =>
        Content("<html><body style='font-family:Arial;text-align:center;padding:40px'>" +
                "<h2>Payment cancel ho gaya.</h2></body></html>", "text/html");

    /// <summary>Stripe webhook: dashboard mein ye URL daalein, secret appsettings mein.</summary>
    [HttpPost("stripe/webhook")]
    public async Task<IActionResult> StripeWebhook()
    {
        var payload = await new StreamReader(Request.Body).ReadToEndAsync();
        var signature = Request.Headers["Stripe-Signature"].ToString();
        if (!VerifyStripeSignature(payload, signature, StripeWebhookSecret))
            return BadRequest("Invalid signature");
        using var doc = JsonDocument.Parse(payload);
        if (doc.RootElement.GetProperty("type").GetString() == "checkout.session.completed")
        {
            var session = doc.RootElement.GetProperty("data").GetProperty("object");
            var orderId = int.Parse(session.GetProperty("client_reference_id").GetString()!);
            var order = await db.Orders.FindAsync(orderId);
            if (order is not null && !order.IsPaid)
            {
                order.IsPaid = true;
                order.PaymentMethod = "Stripe";
                order.Tracking.Add(new OrderTracking { Status = order.Status,
                    Note = "Payment mil gaya (Stripe)" });
                await db.SaveChangesAsync();
            }
        }
        return Ok();
    }

    private static string HmacSha256Hex(string secret, string data)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
    }

    private static bool FixedEquals(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));

    private static bool VerifyStripeSignature(string payload, string header, string secret)
    {
        // Header format: t=timestamp,v1=signature
        var parts = header.Split(',').Select(p => p.Split('=', 2))
            .Where(p => p.Length == 2).ToDictionary(p => p[0], p => p[1]);
        if (!parts.TryGetValue("t", out var t) || !parts.TryGetValue("v1", out var v1)) return false;
        var expected = HmacSha256Hex(secret, $"{t}.{payload}");
        return FixedEquals(expected, v1);
    }
}
