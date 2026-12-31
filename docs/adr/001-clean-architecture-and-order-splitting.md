# ADR 001: Clean Architecture ve Çok Satıcılı Sipariş Bölme (Order Splitting)

## Durum
Kabul Edildi (Faz 1)

## Bağlam
Çok satıcılı bir pazar yerinde müşteri tek sepette farklı mağazalara ait ürünleri satın alabilir. Her satıcının kendi siparişini bağımsız yönetebilmesi ve platform komisyonunun (%10) şeffaf hesaplanması gerekir.

## Karar
- Backend 4 katmanlı Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`) ile yapılandırıldı.
- Sepet onaylandığında tek bir üst `Order` kaydı oluşturulur ve ürünler `StoreId` bazında gruplanarak her satıcı için ayrı bir `VendorOrder` kaydına bölünür.
- Stok düşümü `Product.DecreaseStock()` domain metodu ile korunur.
