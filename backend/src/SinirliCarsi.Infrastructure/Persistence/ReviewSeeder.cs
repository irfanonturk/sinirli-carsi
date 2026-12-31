using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Domain.Entities;

namespace SinirliCarsi.Infrastructure.Persistence;

public static class ReviewSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.ProductReviews.AnyAsync()) return;

        var users = await db.Users.OrderBy(u => u.Email).Take(4).ToListAsync();
        var products = await db.Products.OrderByDescending(p => p.IsLimitedDrop).Take(6).ToListAsync();
        if (users.Count == 0 || products.Count == 0) return;

        var sampleComments = new (int Rating, string Comment)[]
        {
            (5, "El işçiliği ve paketleme gerçekten çok özenliydi, beklediğimden daha kaliteli geldi."),
            (5, "Kişiselleştirme baskısı tam istediğim gibi olmuş, hediye olarak aldım çok beğenildi."),
            (4, "Malzeme kalitesi harika, kargo da hızlı ulaştı. Tekrar alışveriş yaparım."),
            (5, "Sınırlı üretim hissini gerçekten veriyor, detayları çok şık."),
            (4, "Görsellerdekiyle birebir aynı, atölyenin emeğine sağlık."),
            (5, "Özel kutusu ve notuyla birlikte çok zarif bir teslimat oldu.")
        };

        var reviews = new List<ProductReview>();
        for (int pIdx = 0; pIdx < products.Count; pIdx++)
        {
            int countForProduct = pIdx < 3 ? Math.Min(2, users.Count) : 1;
            for (int uIdx = 0; uIdx < countForProduct; uIdx++)
            {
                var user = users[(pIdx + uIdx) % users.Count];
                var sample = sampleComments[(pIdx + uIdx) % sampleComments.Length];
                reviews.Add(new ProductReview
                {
                    ProductId = products[pIdx].Id,
                    UserId = user.Id,
                    Rating = sample.Rating,
                    Comment = sample.Comment,
                    CreatedAtUtc = DateTime.UtcNow.AddDays(-(pIdx + uIdx + 1))
                });
            }
        }

        db.ProductReviews.AddRange(reviews);
        await db.SaveChangesAsync();
    }
}
