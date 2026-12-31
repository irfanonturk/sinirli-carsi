namespace SinirliCarsi.Application.Services;

public record CustomizationOptions(string? CustomText = null, string? Material = null, bool GiftWrap = false);

public interface ICustomizationPricingStrategy
{
    string Name { get; }
    decimal CalculateExtraCost(CustomizationOptions options);
    string? Describe(CustomizationOptions options);
}

public class EngravingPricingStrategy : ICustomizationPricingStrategy
{
    public string Name => "İsme Özel Baskı";
    public decimal CalculateExtraCost(CustomizationOptions o) => string.IsNullOrWhiteSpace(o.CustomText) ? 0m : 75m;
    public string? Describe(CustomizationOptions o) => string.IsNullOrWhiteSpace(o.CustomText) ? null : $"Yazı: \"{o.CustomText.Trim()}\" (+75₺)";
}

public class MaterialPricingStrategy : ICustomizationPricingStrategy
{
    public string Name => "Materyal Seçimi";
    public decimal CalculateExtraCost(CustomizationOptions o) => o.Material switch
    {
        "Premium" => 120m,
        "Özel Doku" => 60m,
        _ => 0m
    };
    public string? Describe(CustomizationOptions o) => o.Material is "Premium" or "Özel Doku" ? $"Materyal: {o.Material}" : null;
}

public class GiftWrapPricingStrategy : ICustomizationPricingStrategy
{
    public string Name => "Hediye Paketi";
    public decimal CalculateExtraCost(CustomizationOptions o) => o.GiftWrap ? 45m : 0m;
    public string? Describe(CustomizationOptions o) => o.GiftWrap ? "Hediye Paketi (+45₺)" : null;
}

public class PricingEngine
{
    private readonly IEnumerable<ICustomizationPricingStrategy> _strategies;
    public PricingEngine(IEnumerable<ICustomizationPricingStrategy> strategies) => _strategies = strategies;

    public (decimal ExtraCost, string Summary) Calculate(CustomizationOptions? options)
    {
        if (options is null) return (0m, string.Empty);
        var extra = _strategies.Sum(s => s.CalculateExtraCost(options));
        var parts = _strategies.Select(s => s.Describe(options)).Where(d => !string.IsNullOrWhiteSpace(d));
        return (extra, string.Join(" | ", parts));
    }
}
