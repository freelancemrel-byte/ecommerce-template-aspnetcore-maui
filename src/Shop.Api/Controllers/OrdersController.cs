using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Core.Dtos;
using Shop.Core.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(ShopDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    private bool IsAdmin => User.IsInRole("Admin");

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(CheckoutRequest req)
    {
        if (req.Items.Count == 0) return BadRequest("Cart khaali hai.");
        var settings = await db.StoreSettings.FirstAsync();
        await using var tx = await db.Database.BeginTransactionAsync();

        var order = new Order
        {
            OrderNumber = "ORD-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" +
                          Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(),
            UserId = UserId, CustomerName = req.CustomerName, Phone = req.Phone,
            Address = req.Address, City = req.City, Pincode = req.Pincode,
            PaymentMethod = req.PaymentMethod, CouponCode = req.CouponCode ?? ""
        };
        foreach (var item in req.Items)
        {
            var p = await db.Products.FirstOrDefaultAsync(x => x.Id == item.ProductId && x.IsActive);
            if (p is null) return BadRequest($"Product {item.ProductId} nahi mila.");
            if (p.Stock < item.Quantity) return BadRequest($"{p.Name} ka stock kam hai (sirf {p.Stock}).");
            p.Stock -= item.Quantity;
            order.Items.Add(new OrderItem { ProductId = p.Id, ProductName = p.Name,
                UnitPrice = p.Price, Quantity = item.Quantity });
            order.Subtotal += p.Price * item.Quantity;
        }
        if (!string.IsNullOrWhiteSpace(req.CouponCode))
        {
            var coupon = await db.Coupons.FirstOrDefaultAsync(c =>
                c.Code == req.CouponCode.ToUpperInvariant() && c.IsActive);
            if (coupon is not null && order.Subtotal >= coupon.MinOrderAmount &&
                (coupon.ExpiresAt is null || coupon.ExpiresAt > DateTime.UtcNow))
                order.Discount = Math.Round(order.Subtotal * coupon.DiscountPercent / 100, 2);
        }
        order.TaxAmount = Math.Round((order.Subtotal - order.Discount) * settings.TaxPercent / 100, 2);
        order.ShippingFee = settings.FreeShippingAbove > 0 &&
            order.Subtotal - order.Discount >= settings.FreeShippingAbove ? 0 : settings.ShippingFee;
        order.Total = order.Subtotal - order.Discount + order.TaxAmount + order.ShippingFee;
        order.Tracking.Add(new OrderTracking { Status = OrderStatus.Pending, Note = "Order place ho gaya." });
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(order);
    }

    [HttpGet("my")]
    public async Task<IActionResult> MyOrders() => Ok(await db.Orders
        .Include(o => o.Items).Include(o => o.Tracking)
        .Where(o => o.UserId == UserId).OrderByDescending(o => o.CreatedAt).ToListAsync());

    [HttpGet, Authorize(Roles = "Admin")]
    public async Task<IActionResult> All(string? status, string? search)
    {
        var q = db.Orders.Include(o => o.Items).AsQueryable();
        if (Enum.TryParse<OrderStatus>(status, true, out var st)) q = q.Where(o => o.Status == st);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(o => o.OrderNumber.Contains(search) || o.CustomerName.Contains(search) || o.Phone.Contains(search));
        return Ok(await q.OrderByDescending(o => o.CreatedAt).Take(200).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var o = await db.Orders.Include(x => x.Items).Include(x => x.Tracking)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (o is null) return NotFound();
        if (!IsAdmin && o.UserId != UserId) return Forbid();
        return Ok(o);
    }

    /// <summary>Order handling: status badlo, tracking timeline automatic banti hai.</summary>
    [HttpPatch("{id:int}/status"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatusRequest req)
    {
        var o = await db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (o is null) return NotFound();
        if (!Enum.TryParse<OrderStatus>(req.Status, true, out var status))
            return BadRequest("Galat status.");
        if (status == OrderStatus.Cancelled && o.Status != OrderStatus.Cancelled)
            foreach (var item in o.Items)   // stock wapas
            {
                var p = await db.Products.FindAsync(item.ProductId);
                if (p is not null) p.Stock += item.Quantity;
            }
        o.Status = status;
        if (!string.IsNullOrWhiteSpace(req.TrackingId)) o.TrackingId = req.TrackingId;
        if (!string.IsNullOrWhiteSpace(req.CourierName)) o.CourierName = req.CourierName;
        if (status == OrderStatus.Delivered && o.PaymentMethod == "COD") o.IsPaid = true;
        o.Tracking.Add(new OrderTracking { Status = status, Note = req.Note });
        await db.SaveChangesAsync();
        return Ok(o);
    }

    [HttpPost("coupons"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> AddCoupon(CouponRequest req)
    {
        var c = new Coupon { Code = req.Code.ToUpperInvariant(), DiscountPercent = req.DiscountPercent,
            MinOrderAmount = req.MinOrderAmount, ExpiresAt = req.ExpiresAt };
        db.Coupons.Add(c); await db.SaveChangesAsync(); return Ok(c);
    }

    /// <summary>Printing: invoice ka print-ready HTML (browser se PDF/print).</summary>
    [HttpGet("{id:int}/invoice")]
    public async Task<IActionResult> Invoice(int id)
    {
        var o = await db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (o is null) return NotFound();
        if (!IsAdmin && o.UserId != UserId) return Forbid();
        var s = await db.StoreSettings.FirstAsync();
        var rows = string.Join("", o.Items.Select(i =>
            $"<tr><td>{i.ProductName}</td><td>{i.Quantity}</td><td>{s.CurrencySymbol}{i.UnitPrice:0.00}</td><td>{s.CurrencySymbol}{i.UnitPrice * i.Quantity:0.00}</td></tr>"));
        var html = $"""
        <html><head><title>Invoice {o.OrderNumber}</title>
        <style>body{{font-family:Arial;padding:32px}}table{{width:100%;border-collapse:collapse}}
        td,th{{border:1px solid #ccc;padding:8px;text-align:left}}.total{{text-align:right;font-size:18px}}
        @media print{{button{{display:none}}}}</style></head><body>
        <h1 style="color:{s.PrimaryColor}">{s.StoreName}</h1><p>{s.Address}<br>{s.Phone} · {s.Email}</p>
        <h2>Invoice {o.OrderNumber}</h2><p>Date: {o.CreatedAt:dd MMM yyyy}<br>
        Customer: {o.CustomerName}, {o.Address}, {o.City} - {o.Pincode}<br>Phone: {o.Phone}</p>
        <table><tr><th>Product</th><th>Qty</th><th>Price</th><th>Total</th></tr>{rows}</table>
        <p class="total">Subtotal: {s.CurrencySymbol}{o.Subtotal:0.00}<br>
        Discount: -{s.CurrencySymbol}{o.Discount:0.00}<br>Tax: {s.CurrencySymbol}{o.TaxAmount:0.00}<br>
        Shipping: {s.CurrencySymbol}{o.ShippingFee:0.00}<br>
        <b>Grand Total: {s.CurrencySymbol}{o.Total:0.00}</b><br>
        Payment: {o.PaymentMethod} ({(o.IsPaid ? "Paid" : "Unpaid")})</p>
        <button onclick="window.print()">🖨️ Print / Save PDF</button></body></html>
        """;
        return Content(html, "text/html", Encoding.UTF8);
    }

    /// <summary>Printing: shipping label.</summary>
    [HttpGet("{id:int}/label"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Label(int id)
    {
        var o = await db.Orders.FirstOrDefaultAsync(x => x.Id == id);
        if (o is null) return NotFound();
        var s = await db.StoreSettings.FirstAsync();
        var html = $"""
        <html><head><title>Label {o.OrderNumber}</title>
        <style>body{{font-family:Arial}}.label{{border:2px solid #000;padding:20px;width:380px}}
        @media print{{button{{display:none}}}}</style></head><body><div class="label">
        <b>From:</b> {s.StoreName}, {s.Address}<hr>
        <b>To:</b> {o.CustomerName}<br>{o.Address}<br>{o.City} - {o.Pincode}<br>Phone: {o.Phone}<hr>
        <b>Order:</b> {o.OrderNumber}<br><b>Courier:</b> {o.CourierName} · <b>Tracking:</b> {o.TrackingId}<br>
        <b>{(o.PaymentMethod == "COD" && !o.IsPaid ? $"COD Collect: {s.CurrencySymbol}{o.Total:0.00}" : "PREPAID")}</b>
        </div><button onclick="window.print()">🖨️ Print Label</button></body></html>
        """;
        return Content(html, "text/html", Encoding.UTF8);
    }
}
