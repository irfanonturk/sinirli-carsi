namespace SinirliCarsi.Domain.Entities;

public class Store
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal CommissionRate { get; set; } = 0.10m; // %10 varsayılan platform komisyonu
    public Guid OwnerId { get; set; }
    public User? Owner { get; set; }
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
