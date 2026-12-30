using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Core.Dtos;
using Shop.Core.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(ShopDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(string? search, int? categoryId, bool? featured,
        string sort = "new", int page = 1, int pageSize = 20)
    {
        var q = db.Products.Include(p => p.Category).Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => p.Name.Contains(search) || p.Description.Contains(search) || p.Sku.Contains(search));
        if (categoryId.HasValue) q = q.Where(p => p.CategoryId == categoryId);
        if (featured == true) q = q.Where(p => p.IsFeatured);
        q = sort switch
        {
            "price-low" => q.OrderBy(p => p.Price),
            "price-high" => q.OrderByDescending(p => p.Price),
            "name" => q.OrderBy(p => p.Name),
            _ => q.OrderByDescending(p => p.CreatedAt)
        };
        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var p = await db.Products.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        var reviews = await db.Reviews.Where(r => r.ProductId == id)
            .OrderByDescending(r => r.CreatedAt).Take(20).ToListAsync();
        return Ok(new { product = p, reviews,
            averageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating) });
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(ProductRequest req)
    {
        var p = new Product
        {
            Name = req.Name, Description = req.Description, Sku = req.Sku, Price = req.Price,
            CompareAtPrice = req.CompareAtPrice, Stock = req.Stock, ImageUrl = req.ImageUrl,
            IsFeatured = req.IsFeatured, CategoryId = req.CategoryId,
            Slug = Slugify(req.Name) + "-" + Guid.NewGuid().ToString("N")[..6]
        };
        db.Products.Add(p); await db.SaveChangesAsync(); return Ok(p);
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, ProductRequest req)
    {
        var p = await db.Products.FindAsync(id);
        if (p is null) return NotFound();
        p.Name = req.Name; p.Description = req.Description; p.Sku = req.Sku; p.Price = req.Price;
        p.CompareAtPrice = req.CompareAtPrice; p.Stock = req.Stock; p.ImageUrl = req.ImageUrl;
        p.IsFeatured = req.IsFeatured; p.CategoryId = req.CategoryId;
        await db.SaveChangesAsync(); return Ok(p);
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await db.Products.FindAsync(id);
        if (p is null) return NotFound();
        p.IsActive = false; await db.SaveChangesAsync(); return Ok();
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories() =>
        Ok(await db.Categories.OrderBy(c => c.SortOrder).ToListAsync());

    [HttpPost("categories"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> AddCategory(CategoryRequest req)
    {
        var c = new Category { Name = req.Name, ImageUrl = req.ImageUrl,
            SortOrder = req.SortOrder, Slug = Slugify(req.Name) };
        db.Categories.Add(c); await db.SaveChangesAsync(); return Ok(c);
    }

    [HttpPost("reviews"), Authorize]
    public async Task<IActionResult> AddReview(ReviewRequest req)
    {
        var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        var r = new Review { ProductId = req.ProductId, UserId = userId,
            Rating = Math.Clamp(req.Rating, 1, 5), Comment = req.Comment };
        db.Reviews.Add(r); await db.SaveChangesAsync(); return Ok(r);
    }

    private static string Slugify(string s) =>
        string.Join("-", s.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
