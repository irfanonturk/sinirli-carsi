# Third-party material and dependencies

This portfolio package contains original application source, configuration, tests and documentation. It does not bundle installed npm/NuGet dependencies, container layers or an external photo dataset. The notices below do not grant a reuse license for the original application code.

## Product imagery

The original sample catalogue references external `images.unsplash.com` URLs. Browsers fetch those photos at runtime; the repository keeps the references and screenshots of the demo interface. They are illustrative photos, not photographs of goods actually sold by this prototype. No ownership of these photos is claimed.

[Unsplash license](https://unsplash.com/license) · [Unsplash terms](https://unsplash.com/terms)

Verify the source image and any additional person, trademark or property rights before a real commercial deployment. This inventory records the supplied URLs; it is not a guarantee about every image. No full external photo collection is included.

- https://images.unsplash.com/photo-1455390582262-044cdead277a?w=600&q=80
- https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=600&q=80
- https://images.unsplash.com/photo-1507473885765-e6ed057f782c?w=600&q=80
- https://images.unsplash.com/photo-1512820790803-83ca734da794?w=600&q=80
- https://images.unsplash.com/photo-1513519245088-0e12902e5a38?w=600&q=80
- https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?w=600&q=80
- https://images.unsplash.com/photo-1523275335684-37898b6baf30?w=600&q=80
- https://images.unsplash.com/photo-1527864550417-7fd91fc51a46?w=600&q=80
- https://images.unsplash.com/photo-1548036328-c9fa89d128fa?w=600&q=80
- https://images.unsplash.com/photo-1565193566173-7a0ee3dbe261?w=600&q=80
- https://images.unsplash.com/photo-1578749556568-bc2c40e68b61?w=600&q=80
- https://images.unsplash.com/photo-1584589167171-541ce45f1eea?w=600&q=80
- https://images.unsplash.com/photo-1605100804763-247f67b3557e?w=600&q=80
- https://images.unsplash.com/photo-1610701596007-11502861dcfa?w=600&q=80
- https://images.unsplash.com/photo-1611591437281-460bfbe1220a?w=600&q=80
- https://images.unsplash.com/photo-1627123424574-724758594e93?w=600&q=80

## Direct JavaScript dependencies

| Area | Package | Resolved version | Upstream license metadata |
| --- | --- | --- | --- |
| frontend | react | 18.3.1 | MIT |
| frontend | react-dom | 18.3.1 | MIT |
| frontend | @types/react | 18.3.33 | MIT |
| frontend | @types/react-dom | 18.3.7 | MIT |
| frontend | @vitejs/plugin-react | 6.4.0 | MIT |
| frontend | typescript | 5.9.3 | Apache-2.0 |
| frontend | vite | 8.4.6 | MIT |
| tests/e2e | @playwright/test | 1.66.1 | Apache-2.0 |

## Direct .NET dependencies

| Package | Resolved version | Upstream license metadata |
| --- | --- | --- |
| FluentAssertions | 6.12.1 | Apache-2.0 |
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.16 | MIT |
| Microsoft.EntityFrameworkCore | 10.0.16 | MIT |
| Microsoft.Extensions.Configuration.Abstractions | 10.0.16 | MIT |
| Microsoft.Extensions.Identity.Core | 10.0.16 | MIT |
| Microsoft.NET.Test.Sdk | 17.11.1 | MIT |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | PostgreSQL |
| Serilog.AspNetCore | 8.0.3 | Apache-2.0 |
| Serilog.Sinks.Seq | 8.0.0 | Apache-2.0 |
| SkiaSharp | 4.159.0 | MIT |
| SkiaSharp.NativeAssets.Linux.NoDependencies | 4.159.0 | MIT |
| StackExchange.Redis | 2.8.16 | MIT |
| Swashbuckle.AspNetCore | 6.8.1 | MIT |
| System.IdentityModel.Tokens.Jwt | 8.26.0 | MIT |
| Testcontainers.PostgreSql | 4.17.0 | MIT |
| xunit | 2.9.2 | Apache-2.0 |
| xunit.runner.visualstudio | 2.8.2 | Apache-2.0 |

SkiaSharp is used through its NuGet packages under its upstream MIT terms; it includes native third-party components whose own notices apply. ASP.NET Core/.NET, React, EF Core, PostgreSQL, Redis, nginx, Docker tooling, Mailpit and optional Seq retain their respective terms. A dependency's MIT license does not license this repository's original code.

## Local containers

Compose references PostgreSQL, Redis, Mailpit, optional Seq, nginx, Node and .NET images. These are downloaded separately and are not redistributed in the source archive. Seq is disabled by default and requires the operator to review and choose its EULA acceptance before enabling the profile.

## Inventory scope

The preparation resolved 85 distinct NuGet package/version entries. The complete machine-readable resolved inventory is retained in the private review report. License names above come from upstream package metadata and should be checked against the chosen distribution model. No legal compatibility certification is implied.
