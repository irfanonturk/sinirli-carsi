# Sınırlı Çarşı

A local multi-vendor marketplace prototype for limited-stock products. A customer checks out once; the backend groups the cart into separate seller orders, calculates each seller's commission and payout, and updates inventory.

![Marketplace walkthrough](docs/assets/demo.gif)

Built as an individual portfolio project by **İrfan Öntürk**. The interface is in Turkish; the code and documentation describe the implementation and its limits.

## What it does

- Browse and search products, filter categories, and compare limited-stock items.
- Customize a product with an engraving, material option or gift wrapping. The server calculates additional costs through pricing strategies.
- Split one customer order into vendor packages, each with its own subtotal, platform commission and seller payout.
- Let sellers manage their own packages and tracking details. Customers can request returns after delivery and review delivered products.
- Store data in PostgreSQL and coordinate stock updates with Redis locks plus database concurrency checks.
- Preview the checkout flow with a **simulated payment**. There is no payment gateway, charge or refund integration.

<details>
<summary>More screenshots</summary>

### Product catalogue

![Product catalogue](docs/assets/catalogue.png)

### Customization studio

![Product customization](docs/assets/customization.png)

### Order split by seller

![Vendor packages](docs/assets/order-split.png)

### Seller workspace

![Seller order management](docs/assets/seller-orders.png)

</details>

## Stack and structure

| Part | Implementation |
| --- | --- |
| Frontend | React 18, TypeScript, Vite 8, CSS |
| API | ASP.NET Core / .NET 10, JWT bearer authentication, request validation |
| Persistence | EF Core 10, PostgreSQL 16 |
| Coordination | Redis 7 / StackExchange.Redis |
| Images | Browser WebP optimization; server-side decoding and re-encoding with SkiaSharp |
| Local tools | Docker Compose, Mailpit; optional Seq |
| Checks | xUnit, FluentAssertions 6, PostgreSQL Testcontainers, Playwright |

The backend separates **Domain**, **Application**, **Infrastructure** and **Api** projects. Domain entities protect stock rules. `OrderService` orchestrates order splitting; persistence, mail, authentication and stock coordination sit behind application contracts. The API composes their implementations using dependency injection.

SOLID is reflected in focused responsibilities, application interfaces, replaceable infrastructure adapters and the `ICustomizationPricingStrategy` implementations. This is a small practical implementation, with the remaining tradeoffs recorded in [architecture decisions](docs/ARCHITECTURE.md).

### Architecture at a glance

```mermaid
flowchart LR
    UI["React / TypeScript"] -->|HTTP / JWT| API["ASP.NET Core API"]
    API --> APP["Application services<br/>Orders and pricing"]
    APP --> DOMAIN["Domain entities<br/>Stock rules"]
    APP --> CONTRACTS["Application contracts"]
    INFRA["Infrastructure adapters"] -.->|implement| CONTRACTS
    INFRA --> DB[("PostgreSQL / EF Core")]
    INFRA --> LOCK[("Redis stock locks")]
    INFRA --> MAIL["Local Mailpit / SMTP"]
```

Solid arrows show the main calls and adapter connections; the dotted arrow shows interface implementation. The API composition root registers the adapters. `IApplicationDbContext` exposes EF Core types, so the Application layer is not ORM independent.

<details>
<summary>Checkout and seller-order flow</summary>

```mermaid
flowchart TD
    CART["Authenticated customer submits cart<br/>Product IDs, quantities and options"] --> VALIDATE{"Cart limits valid?"}
    VALIDATE -->|No| REJECT["Reject request"]
    VALIDATE -->|Yes| ACQUIRE["Sort product IDs<br/>Acquire Redis lock handles"]
    ACQUIRE --> LOCKED{"All locks acquired?"}
    LOCKED -->|No| BUSY["Reject busy checkout"]
    LOCKED -->|Yes| LOAD["Load products and stores"]
    LOAD --> STOCK{"Products exist and<br/>stock is sufficient?"}
    STOCK -->|No| REJECT
    STOCK -->|Yes| GROUP["Decrease tracked stock<br/>Group items by store<br/>Calculate customization prices"]
    GROUP --> TOTAL["Calculate vendor subtotals<br/>Commission and seller payout"]
    TOTAL --> SAVE["EF Core saves order graph<br/>and stock changes together"]
    SAVE --> WRITE{"Concurrency check passes?"}
    WRITE -->|No| CONFLICT["Return HTTP 409"]
    WRITE -->|Yes| EMAIL["Start confirmation email<br/>Best-effort background task"]
    EMAIL --> RESPONSE["Return order and vendor packages"]
```

Acquired lock handles are released in `finally` on success or failure. Redis uses a five-second lease; database concurrency checks remain necessary. Payment is simulated, and confirmation email has no durable queue. See [architecture notes](docs/ARCHITECTURE.md) for the implementation limits.

</details>

```text
backend/src/
  SinirliCarsi.Domain/          Entities, enums and domain exceptions
  SinirliCarsi.Application/     Contracts, DTOs, order orchestration and pricing
  SinirliCarsi.Infrastructure/  EF Core, seeding, JWT, password/image handling and Redis
  SinirliCarsi.Api/             Controllers, composition and HTTP policies
backend/tests/                 Unit and PostgreSQL integration tests
frontend/src/                  React interface and styles
tests/e2e/                     Browser checkout regression checks
tests/load/                    Optional k6 scenario
scripts/                       Private local environment setup
launcher/                      Optional Windows launch helpers
docs/                          Architecture, security and portfolio media
```

## Run locally

Install Docker Desktop with Linux containers and PowerShell. Keep the stack local and use only fictional account, address and payment details.

From the repository root:

```powershell
./scripts/setup-local.ps1
docker compose up -d --build
```

The setup creates a private, ignored `.env` with newly generated database, JWT and demo passwords. It preserves an existing `.env`. `.env.example` lists the available setting names without secret values. On other operating systems, create `.env` with the same names, choose your own database password and demo password (at least 12 characters), and generate a JWT secret containing at least 64 bytes of text. Set `SEED_DEMO_DATA=true` only for this local demo.

| Service | Default URL / port |
| --- | --- |
| Marketplace | http://localhost:4100 |
| API / Swagger | http://localhost:5100/swagger |
| Health | http://localhost:5100/health |
| Mailpit | http://localhost:8025 |
| PostgreSQL | `127.0.0.1:5435` |
| Redis | `127.0.0.1:6385` |

Compose binds published ports to `127.0.0.1`. Product uploads and PostgreSQL data use named Docker volumes. Normal `docker compose down` stops the stack without removing those volumes. Do not run volume-removal commands on data you want to keep.

With demo seeding enabled, use the password stored under `DEMO_PASSWORD` in your local `.env`:

| Account | Email |
| --- | --- |
| Customer | `musteri@sinirlicarsi.com` |
| Seller: Anadolu Atölye | `satici1@sinirlicarsi.com` |
| Seller: Zanaat Han | `satici2@sinirlicarsi.com` |
| Seller: Kuzey Ahşap | `satici3@sinirlicarsi.com` |
| Seller: Mühür Takı | `satici4@sinirlicarsi.com` |
| Administrator | `admin@sinirlicarsi.com` |

These are fictional fixtures. Never reuse a real password. Public registration accepts Customer/Seller accounts; it cannot create administrators. A newly registered seller needs a store provisioned before adding products; the demo provides four existing seller stores. Administrator status does not grant ownership of another seller's store for product creation.

Use **Test Bilgilerini Doldur** in the checkout dialogue. Full card details are not sent to the backend; the local sample stores the displayed last four digits and a simulated payment status. Do not enter real card data.

### Frontend development

With the backend running:

```sh
cd frontend
npm ci
npm run dev
```

Use Node.js 24 LTS. `VITE_API_URL` overrides the API address for a frontend build; its default is `http://localhost:5100`. This frontend requires the API and does not silently replace it with mock product/order responses.

### Checks

Install the .NET 10 SDK. Docker must be running for the PostgreSQL integration tests.

```sh
dotnet test backend/SinirliCarsi.sln --configuration Release
cd frontend
npm ci
npm run build
npm audit
```

Browser and optional load-test instructions are in [testing notes](docs/TESTING.md). CI builds the frontend and runs the backend checks with read-only repository permissions; it never creates commits or publishes source.

## Scope and security

This is a local portfolio prototype. It has no real payment processor, verified seller onboarding, password reset/email verification, durable mail queue or production deployment configuration. Its schema uses `EnsureCreated` for fresh local databases rather than versioned migration deployment. Old databases from the original prototype require a deliberate migration; changing an `.env` password does not update an existing database volume.

JWT settings must be provided explicitly. Passwords use ASP.NET Core Identity hashing. Registration roles are restricted, product creation requires the seller's own store, authentication requests are rate limited, and CORS accepts only configured origins. Uploads are decoded as JPEG/PNG/WebP, bounded to 5 MB and 16 megapixels, and re-encoded before storage. Stale stock/order updates are rejected instead of silently overwriting a concurrent change.

Read [security notes](docs/SECURITY.md) for the trust boundary and remaining limitations. Frontend JWTs remain in browser local storage; use only this trusted local interface. HTTP, demo accounts and optional unauthenticated local tooling are unsuitable for an internet-facing shop.

Seq is disabled by default. Enabling its `observability` profile requires a separate choice to accept the vendor EULA (`SEQ_ACCEPT_EULA=Y`) and set `SEQ_SERVER_URL=http://seq:80`. Review the vendor's terms yourself; the setup script does not accept them. The optional local Seq console has no authentication and must remain bound to loopback.

## Third-party material

Product photos are external sample URLs from Unsplash, loaded by the browser. They are not bundled as a photo dataset. Their source URLs, relevant terms, and dependency license metadata are documented in [third-party notes](docs/THIRD_PARTY.md). Third-party components keep their own terms. No reuse license for the original application code is added by this repository.

## Author

Developed by **İrfan Öntürk** · [irfanonturk](https://github.com/irfanonturk)
