using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Application.DTOs;
using SinirliCarsi.Application.Interfaces;
using SinirliCarsi.Domain.Entities;
using SinirliCarsi.Domain.Enums;
using SinirliCarsi.Domain.Exceptions;

namespace SinirliCarsi.Application.Services;

public class OrderService
{
    private readonly IApplicationDbContext _db;
    private readonly IEmailService _email;
    private readonly IStockLockService? _lockService;
    private readonly PricingEngine _pricing;

    public OrderService(IApplicationDbContext db, IEmailService email, IStockLockService? lockService = null, PricingEngine? pricing = null)
    {
        _db = db;
        _email = email;
        _lockService = lockService;
        _pricing = pricing ?? new PricingEngine(new ICustomizationPricingStrategy[] { new EngravingPricingStrategy(), new MaterialPricingStrategy(), new GiftWrapPricingStrategy() });
    }

    public async Task<OrderResponseDto> CreateOrderAsync(Guid customerId, string customerEmail, CreateOrderRequest request, CancellationToken ct = default)
    {
        if (request.Items == null || request.Items.Count == 0)
            throw new DomainException("Sepetiniz boş. Sipariş oluşturmak için ürün ekleyin.");

        if (request.Items.Count > 100 || request.Items.Any(i => i is null || i.Quantity is < 1 or > 1000))
            throw new DomainException("Sepet en fazla 100 satır ve satır başına 1-1000 adet içerebilir.");

        var productIds = request.Items.Select(i => i.ProductId).Distinct().OrderBy(id => id).ToList();
        var acquiredLocks = new List<IAsyncDisposable>();

        try
        {
            if (_lockService is not null)
            {
                foreach (var pid in productIds)
                {
                    var handle = await _lockService.AcquireLockAsync($"product-stock:{pid}", TimeSpan.FromSeconds(5), ct);
                    if (handle is null)
                        throw new DomainException("Yoğun talep nedeniyle stok şu an kilitli. Lütfen tekrar deneyin.");
                    acquiredLocks.Add(handle);
                }
            }

            var products = await _db.Products
                .Include(p => p.Store)
                .Where(p => productIds.Contains(p.Id))
                .ToListAsync(ct);

            var paymentDisplay = !string.IsNullOrWhiteSpace(request.CardLast4)
                ? $"Kredi Kartı (**** {request.CardLast4})"
                : (string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Kredi Kartı (Simüle)" : request.PaymentMethod.Trim());

            var order = new Order
            {
                CustomerId = customerId,
                ShippingAddress = string.IsNullOrWhiteSpace(request.ShippingAddress) ? "Standart Teslimat Adresi" : request.ShippingAddress.Trim(),
                PaymentMethod = paymentDisplay,
                PaymentStatus = "Ödendi"
            };

            var groupedByStore = new Dictionary<Guid, VendorOrder>();

            foreach (var reqItem in request.Items)
            {
                var product = products.FirstOrDefault(p => p.Id == reqItem.ProductId)
                    ?? throw new DomainException($"Ürün bulunamadı: {reqItem.ProductId}");

                product.DecreaseStock(reqItem.Quantity);

                if (!groupedByStore.TryGetValue(product.StoreId, out var vendorOrder))
                {
                    vendorOrder = new VendorOrder
                    {
                        Order = order,
                        StoreId = product.StoreId,
                        Store = product.Store,
                        Status = OrderStatus.Paid,
                        Carrier = "Yurtiçi Kargo",
                        TrackingCode = $"SC-TRK-{Random.Shared.Next(100000, 999999)}"
                    };
                    groupedByStore[product.StoreId] = vendorOrder;
                    order.VendorOrders.Add(vendorOrder);
                }

                var (extraCost, customSummary) = _pricing.Calculate(new CustomizationOptions(reqItem.CustomText, reqItem.Material, reqItem.GiftWrap));
                var finalUnitPrice = product.Price + extraCost;
                var lineTotal = finalUnitPrice * reqItem.Quantity;
                var displayName = string.IsNullOrWhiteSpace(customSummary) ? product.Name : $"{product.Name} [{customSummary}]";
                vendorOrder.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = displayName,
                    UnitPrice = finalUnitPrice,
                    Quantity = reqItem.Quantity
                });
                vendorOrder.SubTotal += lineTotal;
            }

            foreach (var vo in order.VendorOrders)
            {
                var rate = vo.Store?.CommissionRate ?? 0.10m;
                vo.PlatformCommission = Math.Round(vo.SubTotal * rate, 2);
                vo.SellerPayout = vo.SubTotal - vo.PlatformCommission;
                order.TotalAmount += vo.SubTotal;
            }

            _db.Orders.Add(order);
            await _db.SaveChangesAsync(ct);

            var response = MapOrder(order);
            var orderNo = order.OrderNumber;
            var total = order.TotalAmount;
            var vendorCount = order.VendorOrders.Count;
            var address = order.ShippingAddress;

            _ = Task.Run(() => _email.SendAsync(
                customerEmail,
                $"SınırlıÇarşı Sipariş Onayı: {orderNo}",
                $"Ödemeniz onaylandı! Toplam: {total:N2} TL. Siparişiniz {vendorCount} farklı atölye paketine bölündü. Teslimat Adresi: {address}"));

            return response;
        }
        finally
        {
            foreach (var l in acquiredLocks)
                await l.DisposeAsync();
        }
    }

    public static OrderResponseDto MapOrder(Order order) => new(
        order.Id,
        order.OrderNumber,
        order.TotalAmount,
        order.ShippingAddress,
        order.PaymentMethod,
        order.PaymentStatus,
        order.CreatedAtUtc,
        order.VendorOrders.Select(vo => new VendorOrderDto(
            vo.Id,
            vo.Store?.Name ?? "Mağaza",
            vo.SubTotal,
            vo.PlatformCommission,
            vo.SellerPayout,
            vo.Status.ToString(),
            vo.Carrier,
            vo.TrackingCode,
            vo.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity)).ToList(),
            vo.ReturnReason
        )).ToList()
    );
}

