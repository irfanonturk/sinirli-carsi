using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Infrastructure.Persistence;
using SinirliCarsi.Infrastructure.Services;
using Testcontainers.PostgreSql;
using Xunit;

namespace SinirliCarsi.IntegrationTests;

public class StockConcurrencyTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
    public Task InitializeAsync() => _postgres.StartAsync();
    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task ConcurrentStockWrite_CannotOverwriteCommittedStock()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_postgres.GetConnectionString()).Options;
        await using var first = new AppDbContext(options);
        await DataSeeder.SeedAsync(first, new PasswordHasher());
        await using var second = new AppDbContext(options);
        var firstProduct = await first.Products.FirstAsync();
        var secondProduct = await second.Products.SingleAsync(p => p.Id == firstProduct.Id);
        firstProduct.DecreaseStock(1);
        secondProduct.DecreaseStock(1);
        await first.SaveChangesAsync();
        Func<Task> save = async () => await second.SaveChangesAsync();
        await save.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }
}
