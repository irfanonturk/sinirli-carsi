using FluentAssertions;
using SinirliCarsi.Domain.Entities;
using SinirliCarsi.Domain.Exceptions;
using Xunit;

namespace SinirliCarsi.UnitTests;

public class ProductDomainTests
{
    [Fact]
    public void DecreaseStock_WhenSufficient_ShouldReduceStock()
    {
        var product = new Product { Name = "El Yapımı Defter", Stock = 10 };
        product.DecreaseStock(3);
        product.Stock.Should().Be(7);
    }

    [Fact]
    public void DecreaseStock_WhenInsufficient_ShouldThrowInsufficientStockException()
    {
        var product = new Product { Name = "Sınırlı Deri Kartlık", Stock = 2 };
        var act = () => product.DecreaseStock(5);
        act.Should().Throw<InsufficientStockException>();
    }

    [Fact]
    public void DecreaseStock_WhenZeroOrNegative_ShouldThrowDomainException()
    {
        var product = new Product { Name = "Seramik Fincan", Stock = 5 };
        var act = () => product.DecreaseStock(0);
        act.Should().Throw<DomainException>();
    }
}
