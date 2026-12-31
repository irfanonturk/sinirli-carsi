using SinirliCarsi.Domain.Exceptions;

namespace SinirliCarsi.Domain.Entities;

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public bool IsLimitedDrop { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid StoreId { get; set; }
    public Store? Store { get; set; }

    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Sipariş adedi 0'dan büyük olmalıdır.");

        if (Stock < quantity)
            throw new InsufficientStockException(Name, Stock, quantity);

        Stock -= quantity;
    }
}
