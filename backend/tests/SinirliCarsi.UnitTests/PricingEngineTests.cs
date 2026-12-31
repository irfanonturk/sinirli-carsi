using FluentAssertions;
using SinirliCarsi.Application.Services;
using Xunit;

namespace SinirliCarsi.UnitTests;

public class PricingEngineTests
{
    private readonly PricingEngine _engine = new(new ICustomizationPricingStrategy[]
    {
        new EngravingPricingStrategy(),
        new MaterialPricingStrategy(),
        new GiftWrapPricingStrategy()
    });

    [Fact]
    public void Calculate_WithAllCustomizations_ShouldSumAllStrategyCosts()
    {
        var (extra, summary) = _engine.Calculate(new CustomizationOptions("İrfan", "Premium", true));

        extra.Should().Be(75m + 120m + 45m);
        summary.Should().Contain("İrfan").And.Contain("Premium").And.Contain("Hediye Paketi");
    }

    [Fact]
    public void Calculate_WithNoCustomization_ShouldReturnZero()
    {
        var (extra, summary) = _engine.Calculate(new CustomizationOptions());

        extra.Should().Be(0m);
        summary.Should().BeEmpty();
    }
}
