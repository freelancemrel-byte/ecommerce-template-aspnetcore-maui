using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Api.Services;
using Shop.Core.Dtos;
using Shop.Core.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/store")]
public class StoreController(ShopDbContext db, AuthService auth) : ControllerBase
{
    /// <summary>WordPress-style 5-minute setup: pehli baar store + admin banta hai.</summary>
    [HttpGet("status")]
    public async Task<IActionResult> Status()
    {
        var s = await db.StoreSettings.FirstOrDefaultAsync();
        return Ok(new { isSetupComplete = s?.IsSetupComplete ?? false, settings = s });
    }

    [HttpPost("setup")]
    public async Task<IActionResult> Setup(SetupRequest req)
    {
        if (await db.StoreSettings.AnyAsync(s => s.IsSetupComplete))
            return BadRequest("Store pehle se setup hai. Settings se badlein.");
        if (req.AdminPassword.Length < 8) return BadRequest("Admin password kam se kam 8 characters.");

        var settings = new StoreSettings
        {
            StoreName = req.StoreName, Tagline = req.Tagline, PrimaryColor = req.PrimaryColor,
            Theme = req.Theme, Currency = req.Currency, CurrencySymbol = req.CurrencySymbol,
            TaxPercent = req.TaxPercent, ShippingFee = req.ShippingFee,
            FreeShippingAbove = req.FreeShippingAbove, Email = req.Email, Phone = req.Phone,
            Address = req.Address, IsSetupComplete = true
        };
        db.StoreSettings.Add(settings);
        db.Users.Add(new User
        {
            Name = req.AdminName, Email = req.AdminEmail.ToLowerInvariant(),
            PasswordHash = auth.HashPassword(req.AdminPassword), Role = UserRole.Admin
        });
        if (req.SeedDemoData) SeedDemo();
        await db.SaveChangesAsync();
        return Ok(new { message = "Store ready hai! Admin se login karein.", settings });
    }

    [HttpPut("settings"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateSettings(StoreSettings incoming)
    {
        var s = await db.StoreSettings.FirstAsync();
        s.StoreName = incoming.StoreName; s.Tagline = incoming.Tagline; s.LogoUrl = incoming.LogoUrl;
        s.PrimaryColor = incoming.PrimaryColor; s.Theme = incoming.Theme; s.Currency = incoming.Currency;
        s.CurrencySymbol = incoming.CurrencySymbol; s.TaxPercent = incoming.TaxPercent;
        s.ShippingFee = incoming.ShippingFee; s.FreeShippingAbove = incoming.FreeShippingAbove;
        s.Email = incoming.Email; s.Phone = incoming.Phone; s.Address = incoming.Address;
        s.SupportWhatsApp = incoming.SupportWhatsApp; s.CodEnabled = incoming.CodEnabled;
        s.OnlinePaymentEnabled = incoming.OnlinePaymentEnabled;
        await db.SaveChangesAsync();
        return Ok(s);
    }

    [HttpGet("banners")]
    public async Task<IActionResult> Banners() =>
        Ok(await db.Banners.Where(b => b.IsActive).OrderBy(b => b.SortOrder).ToListAsync());

    [HttpPost("banners"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> AddBanner(BannerRequest req)
    {
        var b = new Banner { Title = req.Title, ImageUrl = req.ImageUrl, LinkUrl = req.LinkUrl, SortOrder = req.SortOrder };
        db.Banners.Add(b); await db.SaveChangesAsync(); return Ok(b);
    }

    private void SeedDemo()
    {
        var electronics = new Category { Name = "Electronics", Slug = "electronics", SortOrder = 1 };
        var fashion = new Category { Name = "Fashion", Slug = "fashion", SortOrder = 2 };
        var grocery = new Category { Name = "Grocery", Slug = "grocery", SortOrder = 3 };
        db.Categories.AddRange(electronics, fashion, grocery);
        db.Products.AddRange(
            new Product { Name = "Wireless Earbuds", Slug = "wireless-earbuds", Sku = "EL-001", Price = 1299, CompareAtPrice = 2499, Stock = 50, IsFeatured = true, Category = electronics, Description = "Bluetooth 5.3, 30 ghante battery." },
            new Product { Name = "Smart Watch", Slug = "smart-watch", Sku = "EL-002", Price = 2499, CompareAtPrice = 3999, Stock = 30, IsFeatured = true, Category = electronics, Description = "Heart-rate, SpO2, calling feature." },
            new Product { Name = "Cotton T-Shirt", Slug = "cotton-t-shirt", Sku = "FA-001", Price = 499, CompareAtPrice = 999, Stock = 120, Category = fashion, Description = "100% cotton, sab sizes." },
            new Product { Name = "Basmati Rice 5kg", Slug = "basmati-rice-5kg", Sku = "GR-001", Price = 649, Stock = 80, Category = grocery, Description = "Premium long-grain basmati." });
        db.Coupons.Add(new Coupon { Code = "WELCOME10", DiscountPercent = 10, MinOrderAmount = 499 });
        db.Banners.Add(new Banner { Title = "Grand Opening Sale — WELCOME10 se 10% off!", SortOrder = 1 });
    }
}
