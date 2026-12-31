using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Application.DTOs;
using SinirliCarsi.Application.Interfaces;
using SinirliCarsi.Application.Services;
using SinirliCarsi.Domain.Enums;

namespace SinirliCarsi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly OrderService _orderService;
    private readonly IApplicationDbContext _db;
    private readonly IEmailService _email;

    public OrdersController(OrderService orderService, IApplicationDbContext db, IEmailService email)
    {
        _orderService = orderService;
        _db = db;
        _email = email;
    }

    [HttpPost]
    public async Task<ActionResult<OrderResponseDto>> Create(CreateOrderRequest req, CancellationToken ct)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? "musteri@sinirlicarsi.com";
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        var result = await _orderService.CreateOrderAsync(userId, email, req, ct);
        return Ok(result);
    }

    [HttpGet("my")]
    public async Task<ActionResult<List<OrderResponseDto>>> GetMyOrders()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        var orders = await _db.Orders
            .Include(o => o.VendorOrders).ThenInclude(vo => vo.Store)
            .Include(o => o.VendorOrders).ThenInclude(vo => vo.Items)
            .Where(o => o.CustomerId == userId)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync();

        return Ok(orders.Select(OrderService.MapOrder).ToList());
    }

    [HttpGet("seller")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult<List<SellerVendorOrderDto>>> GetSellerOrders()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        var isAdmin = role.Equals("Admin", StringComparison.OrdinalIgnoreCase);

        var orders = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.VendorOrders).ThenInclude(vo => vo.Store).ThenInclude(s => s!.Owner)
            .Include(o => o.VendorOrders).ThenInclude(vo => vo.Items)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync();

        var list = orders
            .SelectMany(o => o.VendorOrders.Select(vo => new { Order = o, Vo = vo }))
            .Where(x => isAdmin || x.Vo.Store?.Owner?.Id == userId)
            .Select(x => new SellerVendorOrderDto(
                x.Vo.Id,
                x.Order.OrderNumber,
                x.Order.Customer?.FullName ?? "Müşteri",
                x.Order.ShippingAddress,
                x.Vo.Store?.Name ?? "Mağaza",
                x.Vo.SubTotal,
                x.Vo.SellerPayout,
                x.Vo.Status.ToString(),
                x.Vo.Carrier,
                x.Vo.TrackingCode,
                x.Order.CreatedAtUtc,
                x.Vo.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity)).ToList(),
                x.Vo.ReturnReason
            ))
            .ToList();

        return Ok(list);
    }

    [HttpPatch("vendor/{vendorOrderId:guid}/status")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<IActionResult> UpdateVendorOrderStatus(Guid vendorOrderId, UpdateVendorOrderStatusRequest req, CancellationToken ct)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        if (!Enum.TryParse<OrderStatus>(req.Status, true, out var parsedStatus) || !Enum.IsDefined(parsedStatus))
            return BadRequest(new { message = "Geçersiz sipariş durumu." });

        var order = await _db.Orders
            .Include(o => o.VendorOrders).ThenInclude(vo => vo.Store).ThenInclude(s => s!.Owner)
            .FirstOrDefaultAsync(o => o.VendorOrders.Any(vo => vo.Id == vendorOrderId), ct);

        if (order is null) return NotFound(new { message = "Sipariş paketi bulunamadı." });

        var vo = order.VendorOrders.First(v => v.Id == vendorOrderId);
        var isAdmin = role.Equals("Admin", StringComparison.OrdinalIgnoreCase);

        if (!isAdmin && vo.Store?.Owner?.Id != userId)
            return Forbid();

        vo.Status = parsedStatus;
        if (!string.IsNullOrWhiteSpace(req.Carrier)) vo.Carrier = req.Carrier.Trim();
        if (!string.IsNullOrWhiteSpace(req.TrackingCode)) vo.TrackingCode = req.TrackingCode.Trim();

        await _db.SaveChangesAsync(ct);
        return Ok(new { vo.Id, Status = vo.Status.ToString(), vo.Carrier, vo.TrackingCode });
    }

    [HttpPost("vendor/{vendorOrderId:guid}/return")]
    public async Task<IActionResult> RequestReturn(Guid vendorOrderId, ReturnRequestDto req, CancellationToken ct)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(req.Reason))
            return BadRequest(new { message = "Lütfen iade sebebinizi yazın." });

        var order = await _db.Orders
            .Include(o => o.VendorOrders)
            .FirstOrDefaultAsync(o => o.CustomerId == userId && o.VendorOrders.Any(vo => vo.Id == vendorOrderId), ct);

        if (order is null) return NotFound(new { message = "Sipariş paketi bulunamadı." });

        var vo = order.VendorOrders.First(v => v.Id == vendorOrderId);
        if (vo.Status != OrderStatus.Delivered)
            return BadRequest(new { message = "Yalnızca teslim edilen siparişler için iade talebi açılabilir." });

        vo.Status = OrderStatus.ReturnRequested;
        vo.ReturnReason = req.Reason.Trim();
        await _db.SaveChangesAsync(ct);

        return Ok(new { message = "İade talebiniz satıcıya iletildi.", Status = vo.Status.ToString() });
    }

    [HttpPatch("vendor/{vendorOrderId:guid}/return-decision")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<IActionResult> DecideReturn(Guid vendorOrderId, ReturnDecisionRequest req, CancellationToken ct)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        var order = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.VendorOrders).ThenInclude(vo => vo.Store).ThenInclude(s => s!.Owner)
            .Include(o => o.VendorOrders).ThenInclude(vo => vo.Items)
            .FirstOrDefaultAsync(o => o.VendorOrders.Any(vo => vo.Id == vendorOrderId), ct);

        if (order is null) return NotFound(new { message = "Sipariş paketi bulunamadı." });

        var vo = order.VendorOrders.First(v => v.Id == vendorOrderId);
        var isAdmin = role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
        if (!isAdmin && vo.Store?.Owner?.Id != userId) return Forbid();

        if (vo.Status != OrderStatus.ReturnRequested)
            return BadRequest(new { message = "Bu paket için bekleyen iade talebi yok." });

        if (req.Approve)
        {
            vo.Status = OrderStatus.Refunded;
            var productIds = vo.Items.Select(i => i.ProductId).ToList();
            var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync(ct);
            foreach (var item in vo.Items)
            {
                var prod = products.FirstOrDefault(p => p.Id == item.ProductId);
                if (prod is not null) prod.Stock += item.Quantity;
            }
        }
        else
        {
            vo.Status = OrderStatus.Delivered;
            vo.ReturnReason = null;
        }

        await _db.SaveChangesAsync(ct);

        var customerEmail = order.Customer?.Email ?? "musteri@sinirlicarsi.com";
        var subject = req.Approve ? $"İade Onaylandı: {order.OrderNumber}" : $"İade Talebi Reddedildi: {order.OrderNumber}";
        var body = req.Approve
            ? $"{vo.Store?.Name} paketiniz için {vo.SubTotal:N2} TL tutarındaki iade onaylandı ve stok güncellendi."
            : $"{vo.Store?.Name} paketiniz için açtığınız iade talebi satıcı tarafından reddedildi.";
        _ = Task.Run(() => _email.SendAsync(customerEmail, subject, body));

        return Ok(new { Status = vo.Status.ToString() });
    }
}
