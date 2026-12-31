# ADR 002: Port İzolasyonu ve Yerel Gözlemlenebilirlik

## Durum
Kabul Edildi (Faz 1)

## Karar
- Geliştiricinin yerel `localhost:3000` ve varsayılan `5432`/`6379` servisleriyle çakışmaması için proje portları `4100` (Frontend), `5100` (API), `5435` (PostgreSQL), `6385` (Redis) olarak izole edildi.
- E-posta akışları için **Mailpit**, yapısal log izleme için **Serilog + Seq** konteynerleri eklendi.
