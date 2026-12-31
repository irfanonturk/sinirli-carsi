# Local demo security model

This repository is intended for portfolio review on a trusted local computer. It is not a production storefront or an internet deployment template.

## Controls

- No default JWT signing secret: startup requires at least 64 UTF-8 bytes from private configuration.
- Passwords use ASP.NET Core Identity PasswordHasher with per-password salts. The old prototype's fixed-prefix SHA-256 format is not accepted as the new storage format. Existing personal databases are not automatically migrated.
- Public registration validates input and restricts roles to Customer/Seller. Administrator identities come only from deliberately enabled local demo seeding or separately controlled provisioning.
- Seller product creation requires the caller's own store. Seller order/status/return access checks store ownership. Customers retrieve and return only their own orders.
- Login and registration share an IP-partitioned limit of ten requests per minute. This is a single-instance local policy, not a distributed defense against internet abuse.
- Demo seeding requires both Development and `SEED_DEMO_DATA=true`; it uses a private locally generated demo password.
- Published Docker ports bind to loopback. CORS allows configured frontend origins; it does not substitute for authorization.
- Product upload content must decode as a single-frame JPEG, PNG or WebP, with a 5 MB input/output bound and 16-megapixel bound. Accepted files are re-encoded to WebP under generated filenames. Responses use `nosniff`.
- Database concurrency tokens guard stock and vendor-order status against stale overwrites. Redis lock leases are finite; rejected concurrent operations must be retried by the user after reloading.
- Unhandled errors return generic ProblemDetails rather than stack traces.

## Boundaries still requiring work before real deployment

There is no HTTPS reverse-proxy deployment, real payment processing, password reset, verified email, store onboarding approval, account lockout service, token revocation list, malware scanning, durable notification queue or audit trail. JWTs remain in local storage and expire after twelve hours. Browser and OS access are trusted. EnsureCreated is not a database migration strategy.

The simulator's order payment/return status is not proof of an actual charge or refund. Use fictional information. Demo product comments and names are fixtures.

Mailpit captures messages locally. Optional Seq is off by default, requires the user to review its EULA, and has an unauthenticated console intended only for loopback access. Do not forward these ports or reuse demo credentials elsewhere.

Security tests and dependency audit results are evidence for the checked revision and environment, not a guarantee that no vulnerability exists. Keep runtime/container images and packages updated.
