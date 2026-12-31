using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Application.DTOs;
using SinirliCarsi.Application.Interfaces;
using SinirliCarsi.Domain.Entities;
using SinirliCarsi.Domain.Enums;
using SinirliCarsi.Domain.Exceptions;
using SinirliCarsi.Infrastructure.Services;

namespace SinirliCarsi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ProductsController(IApplicationDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll([FromQuery] string? search, [FromQuery] Guid? categoryId)
    {
        var query = _db.Products.Include(p => p.Store).Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.ToLower().Contains(search.ToLower()) || p.Description.ToLower().Contains(search.ToLower()));

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        var products = await query
            .OrderByDescending(p => p.IsLimitedDrop)
            .ThenByDescending(p => p.CreatedAtUtc)
            .ToListAsync();

        var reviewStats = await _db.ProductReviews
            .GroupBy(r => r.ProductId)
            .Select(g => new { ProductId = g.Key, Avg = g.Average(x => x.Rating), Count = g.Count() })
            .ToDictionaryAsync(x => x.ProductId);

        var list = products.Select(p =>
        {
            reviewStats.TryGetValue(p.Id, out var stat);
            return new ProductDto(
                p.Id, p.Name, p.Description, p.Price, p.Stock, p.IsLimitedDrop, p.ImageUrl,
                p.StoreId, p.Store!.Name, p.CategoryId, p.Category!.Name,
                stat is not null ? Math.Round(stat.Avg, 1) : 0,
                stat?.Count ?? 0
            );
        }).ToList();

        return Ok(list);
    }

    [HttpGet("categories")]
    public async Task<ActionResult> GetCategories()
    {
        var cats = await _db.Categories.Select(c => new { c.Id, c.Name, c.Slug }).ToListAsync();
        return Ok(cats);
    }

    [HttpGet("{id:guid}/reviews")]
    public async Task<ActionResult<List<ProductReviewDto>>> GetReviews(Guid id)
    {
        var reviews = await _db.ProductReviews
            .Include(r => r.User)
            .Where(r => r.ProductId == id)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new ProductReviewDto(r.Id, r.User!.FullName, r.Rating, r.Comment, r.CreatedAtUtc))
            .ToListAsync();

        return Ok(reviews);
    }

    [Authorize]
    [HttpPost("{id:guid}/reviews")]
    public async Task<ActionResult<ProductReviewDto>> CreateReview(Guid id, CreateReviewRequest req, CancellationToken ct)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        if (req.Rating < 1 || req.Rating > 5)
            return BadRequest(new { message = "Puan 1 ile 5 arasında olmalıdır." });

        if (string.IsNullOrWhiteSpace(req.Comment))
            return BadRequest(new { message = "Lütfen kısa bir yorum yazın." });

        var hasDelivered = await _db.Orders
            .Where(o => o.CustomerId == userId)
            .SelectMany(o => o.VendorOrders)
            .Where(vo => vo.Status == OrderStatus.Delivered || vo.Status == OrderStatus.ReturnRequested || vo.Status == OrderStatus.Refunded)
            .SelectMany(vo => vo.Items)
            .AnyAsync(i => i.ProductId == id, ct);

        if (!hasDelivered)
            return BadRequest(new { message = "Yalnızca teslim aldığınız ürünleri değerlendirebilirsiniz." });

        var existing = await _db.ProductReviews.FirstOrDefaultAsync(r => r.ProductId == id && r.UserId == userId, ct);
        if (existing is not null)
        {
            existing.Rating = req.Rating;
            existing.Comment = req.Comment.Trim();
            existing.CreatedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            var user = await _db.Users.FindAsync(new object[] { userId }, ct);
            return Ok(new ProductReviewDto(existing.Id, user?.FullName ?? "Müşteri", existing.Rating, existing.Comment, existing.CreatedAtUtc));
        }

        var review = new ProductReview
        {
            ProductId = id,
            UserId = userId,
            Rating = req.Rating,
            Comment = req.Comment.Trim()
        };

        _db.ProductReviews.Add(review);
        await _db.SaveChangesAsync(ct);

        var reviewer = await _db.Users.FindAsync(new object[] { userId }, ct);
        return Ok(new ProductReviewDto(review.Id, reviewer?.FullName ?? "Müşteri", review.Rating, review.Comment, review.CreatedAtUtc));
    }

    [Authorize(Roles = "Seller,Admin")]
    [HttpPost("upload-image")]
    [RequestSizeLimit(5_000_000)]
    public async Task<ActionResult> UploadImage(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Görsel dosyası seçilmedi." });

        var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")
            : _env.WebRootPath;
        var uploadDir = Path.Combine(webRoot, "uploads", "products");
        Directory.CreateDirectory(uploadDir);
        string fileName;
        try
        {
            await using var input = file.OpenReadStream();
            var normalized = ProductImageValidator.Normalize(input, file.Length);
            fileName = $"{Guid.NewGuid():N}.webp";
            await System.IO.File.WriteAllBytesAsync(Path.Combine(uploadDir, fileName), normalized, ct);
        }
        catch (DomainException ex) { return BadRequest(new { message = ex.Message }); }

        return Ok(new { url = $"/uploads/products/{fileName}" });
    }

    [Authorize(Roles = "Seller,Admin")]
    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(CreateProductRequest req)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        var store = await _db.Stores.FirstOrDefaultAsync(s => s.OwnerId == userId);
        if (store is null) return Forbid();
        if (!string.IsNullOrWhiteSpace(req.ImageUrl)
            && !req.ImageUrl.StartsWith("/uploads/products/", StringComparison.Ordinal)
            && (!Uri.TryCreate(req.ImageUrl, UriKind.Absolute, out var imageUri) || imageUri.Scheme != "https"))
            return BadRequest(new { message = "Görsel adresi yerel yükleme yolu veya HTTPS adresi olmalıdır." });

        var category = await _db.Categories.FindAsync(req.CategoryId)
            ?? throw new DomainException("Geçersiz kategori.");

        var product = new Product
        {
            Name = req.Name,
            Description = req.Description,
            Price = req.Price,
            Stock = req.Stock,
            IsLimitedDrop = req.IsLimitedDrop,
            ImageUrl = string.IsNullOrWhiteSpace(req.ImageUrl)
                ? "https://images.unsplash.com/photo-1523275335684-37898b6baf30?w=600&q=80"
                : req.ImageUrl,
            StoreId = store.Id,
            CategoryId = category.Id
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return Ok(new ProductDto(
            product.Id, product.Name, product.Description, product.Price, product.Stock, product.IsLimitedDrop,
            product.ImageUrl, store.Id, store.Name, category.Id, category.Name));
    }
}
