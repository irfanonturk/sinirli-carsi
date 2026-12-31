using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Application.Interfaces;
using SinirliCarsi.Domain.Entities;
using SinirliCarsi.Domain.Enums;

namespace SinirliCarsi.Infrastructure.Persistence;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, string demoPassword = "Demo123!")
    {
        await db.Database.EnsureCreatedAsync();

        if (await db.Users.AnyAsync()) return;

        var admin = new User
        {
            FullName = "Sistem Yöneticisi",
            Email = "admin@sinirlicarsi.com",
            PasswordHash = hasher.Hash(demoPassword),
            Role = UserRole.Admin
        };

        var customer = new User
        {
            FullName = "Demo Müşteri",
            Email = "musteri@sinirlicarsi.com",
            PasswordHash = hasher.Hash(demoPassword),
            Role = UserRole.Customer
        };

        var seller1 = new User
        {
            FullName = "Elif Kaya",
            Email = "satici1@sinirlicarsi.com",
            PasswordHash = hasher.Hash(demoPassword),
            Role = UserRole.Seller
        };

        var seller2 = new User
        {
            FullName = "Mert Demir",
            Email = "satici2@sinirlicarsi.com",
            PasswordHash = hasher.Hash(demoPassword),
            Role = UserRole.Seller
        };

        var seller3 = new User
        {
            FullName = "Zeynep Arslan",
            Email = "satici3@sinirlicarsi.com",
            PasswordHash = hasher.Hash(demoPassword),
            Role = UserRole.Seller
        };

        var seller4 = new User
        {
            FullName = "Kerem Yılmaz",
            Email = "satici4@sinirlicarsi.com",
            PasswordHash = hasher.Hash(demoPassword),
            Role = UserRole.Seller
        };

        db.Users.AddRange(admin, customer, seller1, seller2, seller3, seller4);

        var store1 = new Store
        {
            Name = "Anadolu Atölye",
            Slug = "anadolu-atolye",
            Description = "El yapımı sınırlı üretim seramik ve kırtasiye ürünleri.",
            Owner = seller1
        };

        var store2 = new Store
        {
            Name = "Zanaat Han",
            Slug = "zanaat-han",
            Description = "Özel seri deri aksesuarlar ve koleksiyon objeleri.",
            Owner = seller2
        };

        var store3 = new Store
        {
            Name = "Kuzey Ahşap",
            Slug = "kuzey-ahsap",
            Description = "Masif ceviz ve meşe el oyması ev dekorasyon tasarımları.",
            Owner = seller3
        };

        var store4 = new Store
        {
            Name = "Mühür Takı",
            Slug = "muhur-taki",
            Description = "925 ayar gümüş ve doğal taşlı numaralı seri takılar.",
            Owner = seller4
        };

        db.Stores.AddRange(store1, store2, store3, store4);

        var cat1 = new Category { Name = "Özel Kırtasiye", Slug = "ozel-kirtasiye" };
        var cat2 = new Category { Name = "El Yapımı Seramik", Slug = "el-yapimi-seramik" };
        var cat3 = new Category { Name = "Deri & Aksesuar", Slug = "deri-aksesuar" };
        var cat4 = new Category { Name = "Ahşap & Ev Dekor", Slug = "ahsap-ev-dekor" };
        var cat5 = new Category { Name = "Takı & Koleksiyon", Slug = "taki-koleksiyon" };

        db.Categories.AddRange(cat1, cat2, cat3, cat4, cat5);

        db.Products.AddRange(
            // Özel Kırtasiye
            new Product
            {
                Name = "Sınırlı Seri Ketenden El Yapımı Defter",
                Description = "250gr dokulu kapak, dikişli sırt ve numaralı 50 adetlik özel üretim.",
                Price = 420m,
                Stock = 12,
                IsLimitedDrop = true,
                ImageUrl = "https://images.unsplash.com/photo-1455390582262-044cdead277a?w=600&q=80",
                Store = store1,
                Category = cat1
            },
            new Product
            {
                Name = "İsme Özel Pirinç Kitap Ayracı",
                Description = "Lazer işlemeli el kesimi pirinç ayraç, kadife kesesiyle gönderilir.",
                Price = 240m,
                Stock = 25,
                IsLimitedDrop = false,
                ImageUrl = "https://images.unsplash.com/photo-1512820790803-83ca734da794?w=600&q=80",
                Store = store1,
                Category = cat1
            },
            new Product
            {
                Name = "Mühür Mumu & Pirinç Damga Seti",
                Description = "Özel davetiyeler ve mektuplar için 3 renk mum ve ceviz saplı mühür.",
                Price = 680m,
                Stock = 9,
                IsLimitedDrop = true,
                ImageUrl = "https://images.unsplash.com/photo-1455390582262-044cdead277a?w=600&q=80",
                Store = store1,
                Category = cat1
            },

            // El Yapımı Seramik
            new Product
            {
                Name = "Mat Siyah Seramik Kahve Fincanı",
                Description = "Çömlekçi çarkında tek tek şekillendirilmiş sınırlı seri espresso fincanı.",
                Price = 590m,
                Stock = 8,
                IsLimitedDrop = true,
                ImageUrl = "https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?w=600&q=80",
                Store = store1,
                Category = cat2
            },
            new Product
            {
                Name = "Koleksiyonluk Seramik Tütsülük",
                Description = "Doğal kil dokulu, el sırlı numaralı atölye serisi.",
                Price = 380m,
                Stock = 6,
                IsLimitedDrop = true,
                ImageUrl = "https://images.unsplash.com/photo-1610701596007-11502861dcfa?w=600&q=80",
                Store = store1,
                Category = cat2
            },
            new Product
            {
                Name = "Krem Benekli Seramik Vazo",
                Description = "Kuru çiçekler için yüksek ısıda pişirilmiş minimalist vazo.",
                Price = 890m,
                Stock = 14,
                IsLimitedDrop = false,
                ImageUrl = "https://images.unsplash.com/photo-1578749556568-bc2c40e68b61?w=600&q=80",
                Store = store1,
                Category = cat2
            },
            new Product
            {
                Name = "El Boyaması Matcha Kasesi",
                Description = "Geleneksel formda, ergonomik tutuşlu seramik çay kasesi.",
                Price = 740m,
                Stock = 7,
                IsLimitedDrop = false,
                ImageUrl = "https://images.unsplash.com/photo-1565193566173-7a0ee3dbe261?w=600&q=80",
                Store = store1,
                Category = cat2
            },

            // Deri & Aksesuar
            new Product
            {
                Name = "El Dikişi Hakiki Deri Kartlık",
                Description = "Bitkisel tabaklanmış deri, mumlu ip el dikişi, sadece 15 adet üretildi.",
                Price = 750m,
                Stock = 5,
                IsLimitedDrop = true,
                ImageUrl = "https://images.unsplash.com/photo-1627123424574-724758594e93?w=600&q=80",
                Store = store2,
                Category = cat3
            },
            new Product
            {
                Name = "Minimalist Deri Masa Matı",
                Description = "Yazılımcı ve tasarımcı masaları için su geçirmez özel kesim deri mat.",
                Price = 1150m,
                Stock = 11,
                IsLimitedDrop = false,
                ImageUrl = "https://images.unsplash.com/photo-1527864550417-7fd91fc51a46?w=600&q=80",
                Store = store2,
                Category = cat3
            },
            new Product
            {
                Name = "Vintage Deri Pasaport Kılıfı",
                Description = "Seyahatler için 2 kart bölmeli, eskitme taba rengi el yapımı kılıf.",
                Price = 820m,
                Stock = 16,
                IsLimitedDrop = false,
                ImageUrl = "https://images.unsplash.com/photo-1548036328-c9fa89d128fa?w=600&q=80",
                Store = store2,
                Category = cat3
            },

            // Ahşap & Ev Dekor
            new Product
            {
                Name = "Masif Ceviz Kulaklık Standı",
                Description = "Doğal yağ ile korunan tek parça ceviz ağacı masaüstü stand.",
                Price = 960m,
                Stock = 6,
                IsLimitedDrop = true,
                ImageUrl = "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=600&q=80",
                Store = store3,
                Category = cat4
            },
            new Product
            {
                Name = "El Oyması Meşe Sunum Tahtası",
                Description = "Kahve ve peynir sunumları için gıda uyumlu doğal ahşap tepsi.",
                Price = 640m,
                Stock = 18,
                IsLimitedDrop = false,
                ImageUrl = "https://images.unsplash.com/photo-1584589167171-541ce45f1eea?w=600&q=80",
                Store = store3,
                Category = cat4
            },
            new Product
            {
                Name = "Geometrik Ahşap Masa Lambası",
                Description = "Sıcak gün ışığı LED'li, ceviz gövdeli sınırlı üretim gece lambası.",
                Price = 1490m,
                Stock = 4,
                IsLimitedDrop = true,
                ImageUrl = "https://images.unsplash.com/photo-1507473885765-e6ed057f782c?w=600&q=80",
                Store = store3,
                Category = cat4
            },

            // Takı & Koleksiyon
            new Product
            {
                Name = "925 Gümüş Mühür Yüzük",
                Description = "El işçiliği oksitli gümüş, iç yüzeye özel tarih kazıma seçenekli.",
                Price = 1650m,
                Stock = 5,
                IsLimitedDrop = true,
                ImageUrl = "https://images.unsplash.com/photo-1605100804763-247f67b3557e?w=600&q=80",
                Store = store4,
                Category = cat5
            },
            new Product
            {
                Name = "Doğal Oniks Taşlı Bileklik",
                Description = "Mat siyah oniks taşları ve el dövmesi gümüş ara aparat.",
                Price = 540m,
                Stock = 20,
                IsLimitedDrop = false,
                ImageUrl = "https://images.unsplash.com/photo-1611591437281-460bfbe1220a?w=600&q=80",
                Store = store4,
                Category = cat5
            },
            new Product
            {
                Name = "Minimalist Pirinç Masa Heykeli",
                Description = "Modern çalışma alanları için döküm pirinç koleksiyon objesi.",
                Price = 1280m,
                Stock = 8,
                IsLimitedDrop = false,
                ImageUrl = "https://images.unsplash.com/photo-1513519245088-0e12902e5a38?w=600&q=80",
                Store = store4,
                Category = cat5
            }
        );

        await db.SaveChangesAsync();
    }
}
