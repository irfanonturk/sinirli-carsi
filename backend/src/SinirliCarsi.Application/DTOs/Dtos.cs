using System.ComponentModel.DataAnnotations;

namespace SinirliCarsi.Application.DTOs;

public record LoginRequest([Required, EmailAddress, StringLength(254)] string Email, [Required, StringLength(128)] string Password);
public record RegisterRequest(
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 12)] string Password,
    [Required, RegularExpression("(?i)^(Customer|Seller)$")] string Role = "Customer");
public record AuthResponse(string Token, Guid UserId, string FullName, string Email, string Role, Guid? StoreId);

public record ProductDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    int Stock,
    bool IsLimitedDrop,
    string ImageUrl,
    Guid StoreId,
    string StoreName,
    Guid CategoryId,
    string CategoryName,
    double AverageRating = 0,
    int ReviewCount = 0
);

public record CreateProductRequest(
    [Required, StringLength(160)] string Name,
    [Required, StringLength(4000)] string Description,
    [Range(typeof(decimal), "0.01", "10000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal Price,
    [Range(0, 1000000)] int Stock,
    bool IsLimitedDrop,
    [StringLength(2048)] string? ImageUrl,
    Guid CategoryId
);

public record ProductReviewDto(
    Guid Id,
    string UserName,
    int Rating,
    string Comment,
    DateTime CreatedAtUtc
);

public record CreateReviewRequest([Range(1, 5)] int Rating, [Required, StringLength(2000)] string Comment);

public record OrderItemRequest(Guid ProductId, [Range(1, 1000)] int Quantity, [StringLength(160)] string? CustomText = null, [StringLength(40)] string? Material = null, bool GiftWrap = false);

public record CreateOrderRequest(
    [Required, MinLength(1), MaxLength(100)] List<OrderItemRequest> Items,
    [StringLength(1000)] string? ShippingAddress = null,
    [StringLength(80)] string? PaymentMethod = null,
    [RegularExpression("^[0-9]{4}$")] string? CardLast4 = null
);

public record UpdateVendorOrderStatusRequest(
    string Status,
    string? Carrier = null,
    string? TrackingCode = null
);

public record ReturnRequestDto([Required, StringLength(2000)] string Reason);
public record ReturnDecisionRequest(bool Approve);

public record VendorOrderDto(
    Guid VendorOrderId,
    string StoreName,
    decimal SubTotal,
    decimal PlatformCommission,
    decimal SellerPayout,
    string Status,
    string Carrier,
    string TrackingCode,
    List<OrderItemDto> Items,
    string? ReturnReason = null
);

public record OrderItemDto(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity);

public record OrderResponseDto(
    Guid OrderId,
    string OrderNumber,
    decimal TotalAmount,
    string ShippingAddress,
    string PaymentMethod,
    string PaymentStatus,
    DateTime CreatedAtUtc,
    List<VendorOrderDto> VendorOrders
);

public record SellerVendorOrderDto(
    Guid VendorOrderId,
    string OrderNumber,
    string CustomerName,
    string ShippingAddress,
    string StoreName,
    decimal SubTotal,
    decimal SellerPayout,
    string Status,
    string Carrier,
    string TrackingCode,
    DateTime CreatedAtUtc,
    List<OrderItemDto> Items,
    string? ReturnReason = null
);
