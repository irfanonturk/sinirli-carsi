# Running checks

Use an isolated local demo database. Browser/load checks create fictional orders and change sample stock; they are not read-only checks against a real store.

## Backend

Install .NET 10 and start Docker for Linux containers:

```sh
dotnet test backend/SinirliCarsi.sln --configuration Release
```

The original unit tests cover stock validation and pricing strategies. PostgreSQL integration tests cover order splitting, login behavior, role restrictions and a real competing stock write. Image/password checks verify round-trip behavior, independent salts, invalid image rejection and PNG-to-WebP normalization. Testcontainers creates its own temporary PostgreSQL containers; it does not use the local Compose demo database.

## Browser

Start the local stack first with demo seeding enabled. The checks read the demo password from the ignored root `.env`, or from `DEMO_PASSWORD` in the process environment. They never hardcode a production credential or print an authentication token.

```sh
cd tests/e2e
npm ci
npx playwright install chromium
npm test
```

Alternatively set `CHROME_PATH` to an already installed Chrome executable. `FRONTEND_URL` and `API_URL` override the default loopback addresses. The checks exercise a real API: customized checkout from two stores, the seller order workspace, and a 390×844 mobile catalogue overflow check. They do not mock API responses.

Set `CAPTURE_PORTFOLIO=1` only when intentionally replacing `docs/assets/*.png` with fresh 1280×720 captures from fictional fixtures. Normal checks do not modify documentation media.

## Optional k6 scenario

The load-test script is an optional local stress scenario, not a published benchmark. It creates orders until stock is exhausted. Set `DEMO_PASSWORD`, keep `API_URL` on loopback, and run it against a disposable database:

```sh
k6 run tests/load/flash-sale-load-test.js
```

Its expected conflict/stock responses do not prove fairness, throughput or exactly-once payment behavior. No production-scale performance number is claimed in this repository.

## Dependency checks

```sh
dotnet list backend/SinirliCarsi.sln package --vulnerable --include-transitive
cd frontend
npm audit
```

Run `npm audit` inside `tests/e2e` as well. These commands depend on advisory services and cover the packages they resolve. They do not scan container operating-system layers or certify code ownership.
