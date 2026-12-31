using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Application.DTOs;
using SinirliCarsi.Application.Interfaces;
using SinirliCarsi.Application.Services;
using SinirliCarsi.Infrastructure.Persistence;
using SinirliCarsi.Infrastructure.Services;
using Testcontainers.PostgreSql;
using Xunit;

namespace SinirliCarsi.IntegrationTests;

public class DummyEmailService : IEmailService
{
    public Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default) => Task.CompletedTask;
}

public class OrderSplittingIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();
    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task CreateOrder_WithProductsFromTwoStores_ShouldSplitIntoTwoVendorOrders()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using var db = new AppDbContext(options);
        await DataSeeder.SeedAsync(db, new PasswordHasher());

        var customer = await db.Users.FirstAsync(u => u.Email == "musteri@sinirlicarsi.com");
        var products = await db.Products.Include(p => p.Store).ToListAsync();
        var store1Product = products.First(p => p.Store!.Slug == "anadolu-atolye");
        var store2Product = products.First(p => p.Store!.Slug == "zanaat-han");

        var service = new OrderService(db, new DummyEmailService());
        var result = await service.CreateOrderAsync(customer.Id, customer.Email, new CreateOrderRequest(new()
        {
            new(store1Product.Id, 1),
            new(store2Product.Id, 1)
        }));

        result.VendorOrders.Should().HaveCount(2);
        result.TotalAmount.Should().Be(store1Product.Price + store2Product.Price);
        result.VendorOrders.Sum(v => v.PlatformCommission).Should().BeGreaterThan(0);
    }
}
