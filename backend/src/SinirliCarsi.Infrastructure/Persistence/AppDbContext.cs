using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Application.Interfaces;
using SinirliCarsi.Domain.Entities;

namespace SinirliCarsi.Infrastructure.Persistence;

public class AppDbContext : DbContext, IApplicationDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<VendorOrder> VendorOrders => Set<VendorOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Store>()
            .HasOne(s => s.Owner)
            .WithOne(u => u.Store)
            .HasForeignKey<Store>(s => s.OwnerId);

        modelBuilder.Entity<ProductReview>()
            .HasIndex(r => new { r.ProductId, r.UserId })
            .IsUnique();

        modelBuilder.Entity<Product>().Property(p => p.Stock).IsConcurrencyToken();
        modelBuilder.Entity<VendorOrder>().Property(v => v.Status).IsConcurrencyToken();
        modelBuilder.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);
        modelBuilder.Entity<Store>().Property(s => s.CommissionRate).HasPrecision(5, 4);
        modelBuilder.Entity<Order>().Property(o => o.TotalAmount).HasPrecision(18, 2);
        modelBuilder.Entity<VendorOrder>().Property(v => v.SubTotal).HasPrecision(18, 2);
        modelBuilder.Entity<VendorOrder>().Property(v => v.PlatformCommission).HasPrecision(18, 2);
        modelBuilder.Entity<VendorOrder>().Property(v => v.SellerPayout).HasPrecision(18, 2);
        modelBuilder.Entity<OrderItem>().Property(i => i.UnitPrice).HasPrecision(18, 2);
    }
}
