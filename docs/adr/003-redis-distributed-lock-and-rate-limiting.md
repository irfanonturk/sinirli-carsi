# ADR 003: Flash Sale için Redis Distributed Lock ve Rate Limiting

## Durum
Kabul Edildi (Faz 2)

## Bağlam
Sınırlı stoklu (Drop) ürünlere aynı anda çok sayıda sipariş isteği geldiğinde race condition nedeniyle stok eksiye düşebilir (overselling). Ayrıca giriş ekranı brute-force saldırılarına açık kalmamalıdır.

## Karar
- `IStockLockService` arayüzü ile Clean Architecture bozulmadan `RedisStockLockService` eklendi.
- Sipariş anında ürün ID'leri artan sırada kilitlenerek kilit sırası tutarlı tutulur; kilitler Lua script ile yalnızca sahibi tarafından serbest bırakılır. Redis kilidinin beş saniyelik süresi vardır; süre aşımı veya kesinti olasılığı ortadan kalkmış sayılmaz.
- Ürün stoku ve satıcı sipariş durumu EF Core concurrency token olarak işaretlidir. Aynı eski değer üzerinden gelen ikinci güncelleme sessizce üzerine yazılmaz; API 409 döndürür. Bu kontrol PostgreSQL üzerinde test edilir.
- `/api/auth/login` ve `/api/auth/register` için IP başına ortak FixedWindow sınırı dakikada 10 istektir. Reverse proxy kurulumu bu yerel demo dışında ayrıca tasarlanmalıdır.
