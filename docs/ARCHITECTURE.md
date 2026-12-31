# Architecture

The backend has four projects. Domain contains entities and business exceptions without EF Core, Redis, HTTP or UI references. Application references Domain and declares orchestration, DTOs, contracts and customization pricing. It currently references EF Core because `IApplicationDbContext` exposes `DbSet` and its services use LINQ async extensions: the persistence abstraction is deliberately small and is not ORM independent. Infrastructure implements persistence, authentication, mail, image handling and distributed locks. Api composes the implementations and owns HTTP validation, authentication, authorization and error mapping.

## Checkout

1. An authenticated customer submits product IDs, quantities and customization options. The API does not accept a client-supplied total.
2. Product IDs are sorted before acquiring Redis lock handles. A five-second lease coordinates normal concurrent traffic; it is not an indefinite lock or a consensus guarantee.
3. The server reads product prices and stock, applies domain stock checks, and calculates optional costs through engraving, material and gift-wrap strategies.
4. Items are grouped by store. Each group receives a separate vendor order, a platform commission and a seller payout.
5. EF Core saves the order graph and stock changes together. Product stock and vendor-order status are concurrency tokens; a stale write fails and is exposed as HTTP 409. Redis expiry alone is not treated as proof that inventory remains protected.
6. Confirmation mail is sent through local Mailpit. The current fire-and-forget call is not a durable outbox: an application shutdown or SMTP failure can lose a notification.

## SOLID examples

| Principle | Concrete example / limit |
| --- | --- |
| Single responsibility | Pricing, stock coordination, persistence and HTTP controllers have separate roles. `App.tsx` is still a large frontend component. |
| Open/closed | `PricingEngine` consumes `ICustomizationPricingStrategy`; new pricing options can be registered as implementations. |
| Liskov substitution | The strategy and service contracts permit alternative implementations; complete substitutability across all possible adapters is not formally proven. |
| Interface segregation | Password hashing, JWT generation, mail and stock locking have separate contracts. |
| Dependency inversion | Order orchestration consumes application contracts; Api selects infrastructure adapters. `IApplicationDbContext` remains coupled to EF Core. |

## Persistence and scope

The application uses PostgreSQL and schema creation for a fresh local database. It does not ship production database migrations. Returns and payment statuses are local state transitions; no external payment or carrier service is contacted. A seller must own a provisioned store before creating products. Public registration does not provision a store or create an administrator.

See the original focused [ADRs](adr/001-clean-architecture-and-order-splitting.md) and [pricing decision](adr/004-customization-strategy-pattern.md). The third ADR records the current lease and concurrency boundary.
