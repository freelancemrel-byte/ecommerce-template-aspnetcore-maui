using Microsoft.EntityFrameworkCore;
using Shop.Core.Entities;

namespace Shop.Api.Data;

public class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<StoreSettings> StoreSettings => Set<StoreSettings>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderTracking> OrderTracking => Set<OrderTracking>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Banner> Banners => Set<Banner>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Product>().HasIndex(p => p.Slug).IsUnique();
        b.Entity<Order>().HasIndex(o => o.OrderNumber).IsUnique();
        b.Entity<Coupon>().HasIndex(c => c.Code).IsUnique();
        foreach (var e in b.Model.GetEntityTypes())
            foreach (var p in e.GetProperties())
                if (p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?))
                    p.SetColumnType("decimal(18,2)");
    }
}
