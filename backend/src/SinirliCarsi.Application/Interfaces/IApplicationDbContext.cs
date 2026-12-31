using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Domain.Entities;

namespace SinirliCarsi.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Store> Stores { get; }
    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<Order> Orders { get; }
    DbSet<VendorOrder> VendorOrders { get; }
    DbSet<OrderItem> OrderItems { get; }
    DbSet<ProductReview> ProductReviews { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
