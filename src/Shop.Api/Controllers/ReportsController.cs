using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Core.Dtos;
using Shop.Core.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Admin")]
public class ReportsController(ShopDbContext db) : ControllerBase
{
    [HttpGet("sales")]
    public async Task<IActionResult> Sales(DateTime? from, DateTime? to)
    {
        var start = from ?? DateTime.UtcNow.AddDays(-30);
        var end = to ?? DateTime.UtcNow;
        var orders = await db.Orders.Include(o => o.Items)
            .Where(o => o.CreatedAt >= start && o.CreatedAt <= end &&
                        o.Status != OrderStatus.Cancelled).ToListAsync();
        var top = orders.SelectMany(o => o.Items)
            .GroupBy(i => i.ProductName)
            .Select(g => new TopProduct(g.Key, g.Sum(i => i.Quantity),
                g.Sum(i => i.UnitPrice * i.Quantity)))
            .OrderByDescending(t => t.Revenue).Take(10).ToList();
        var days = Enumerable.Range(0, 7).Select(d =>
        {
            var date = DateTime.UtcNow.Date.AddDays(-6 + d);
            var dayOrders = orders.Where(o => o.CreatedAt.Date == date).ToList();
            return new DaySales(date.ToString("yyyy-MM-dd"),
                dayOrders.Sum(o => o.Total), dayOrders.Count);
        }).ToList();
        var low = await db.Products.Where(p => p.IsActive && p.Stock <= 5)
            .Select(p => new LowStock(p.Name, p.Sku, p.Stock)).ToListAsync();
        return Ok(new SalesReport(
            orders.Sum(o => o.Total), orders.Count,
            orders.Count == 0 ? 0 : Math.Round(orders.Average(o => o.Total), 2),
            orders.Count(o => o.Status == OrderStatus.Pending),
            orders.Count(o => o.Status == OrderStatus.Delivered),
            top, days, low));
    }

    [HttpGet("orders.csv")]
    public async Task<IActionResult> OrdersCsv()
    {
        var orders = await db.Orders.OrderByDescending(o => o.CreatedAt).Take(1000).ToListAsync();
        var sb = new StringBuilder("OrderNumber,Date,Customer,Phone,City,Status,Payment,Total\n");
        foreach (var o in orders)
            sb.AppendLine($"{o.OrderNumber},{o.CreatedAt:yyyy-MM-dd},{o.CustomerName},{o.Phone},{o.City},{o.Status},{o.PaymentMethod},{o.Total}");
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "orders-report.csv");
    }

    [HttpGet("customers")]
    public async Task<IActionResult> Customers() => Ok(await db.Users
        .Where(u => u.Role == UserRole.Customer)
        .Select(u => new { u.Id, u.Name, u.Email, u.Phone, u.CreatedAt,
            Orders = db.Orders.Count(o => o.UserId == u.Id) })
        .ToListAsync());
}
