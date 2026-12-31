using SinirliCarsi.Domain.Enums;

namespace SinirliCarsi.Domain.Entities;

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OrderNumber { get; set; } = $"SC-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
    public Guid CustomerId { get; set; }
    public User? Customer { get; set; }
    public decimal TotalAmount { get; set; }
    public string ShippingAddress { get; set; } = "Belirtilmedi";
    public string PaymentMethod { get; set; } = "Kredi Kartı";
    public string PaymentStatus { get; set; } = "Ödendi";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<VendorOrder> VendorOrders { get; set; } = new List<VendorOrder>();
}

public class VendorOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }

    public Guid StoreId { get; set; }
    public Store? Store { get; set; }

    public decimal SubTotal { get; set; }
    public decimal PlatformCommission { get; set; }
    public decimal SellerPayout { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Paid;
    public string Carrier { get; set; } = "Yurtiçi Kargo";
    public string TrackingCode { get; set; } = $"SC-TRK-{Random.Shared.Next(100000, 999999)}";
    public string? ReturnReason { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VendorOrderId { get; set; }
    public VendorOrder? VendorOrder { get; set; }

    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}
