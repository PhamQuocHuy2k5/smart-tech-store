# SMART TECH STORE V0.8 – Checkout Idempotency Hardening

## Scope

Continues **V0.7** without recreating its codebase. This iteration addresses a high-priority checkout risk: duplicate requests can create multiple orders if a customer retries after losing the HTTP response.

### Changed code

- `backend/SmartTech.Api/Models.cs`: optional `Order.ClientRequestId` for preserving pre-V0.8 rows.
- `backend/SmartTech.Api/StoreDb.cs`: unique filtered index on `(UserId, ClientRequestId)`.
- `backend/SmartTech.Api/Program.cs`: `POST /api/orders` requires a UUID `Idempotency-Key` header, checks prior results and saves the key with the order.
- `frontend/src/main.tsx`: generates a checkout UUID and stores it in `sessionStorage`; retries send the **same** key, clearing it only upon successful server response.
- `database/UPGRADE_V0_8.sql`: additive schema upgrade for existing databases.

### API behavior

1. First successful request: `201 Created` with order data.
2. Retry with an already committed key by the same user: `200 OK` with the original order and `replayed: true`, regardless of whether the cart is now empty.
3. No or invalid key: `400 Bad Request`.
4. Unique DB index protects against two **committed** orders sharing the key. Test parallel retries before claiming complete concurrency correctness; deadlock/unique-violation retry logic is not yet verified.

### Migration warning

Existing SQL Server databases created using `EnsureCreated` do not automatically upgrade when C# models change. Back up the database, then run `database/UPGRADE_V0_8.sql` once using SSMS before starting V0.8. On a newly created database, EF's schema creation includes the new field and index. A full migration strategy is still outstanding.

### Verification carried out here

- `cd ai-service && PYTHONPATH=. python -m pytest -q tests` → **29 passed**.
- `npm install --offline` → **failed**: dependencies not cached (`ENOTCACHED`).
- `npm install` → **failed**: cannot resolve `registry.npmjs.org` (`EAI_AGAIN`).
- `.NET SDK` absent → backend build and SQL integration tests **not run**.
- SQL Server absent → checkout retry / concurrent order tests **not run**.

Python tests are an unchanged regression suite and **do not test the new C# checkout feature**. Do **not** mark it verified until .NET+SQL Server tests pass on Windows.

## Windows verification plan (must be executed)

1. Back up database; run upgrade script in SSMS.
2. `dotnet build backend/SmartTech.Api/SmartTech.Api.csproj`.
3. `cd frontend && npm install && npm run build`.
4. Start API, UI and SQL Server. Log in as a customer; add an available SKU to cart.
5. Submit POST `/api/orders` with a UUID `Idempotency-Key`; record 201, `order.Id`, `order.Number`, inventory `Reserved` delta.
6. Re-submit with the **same** key even after cart cleared; expect 200, identical order and no additional stock hold.
7. Run parallel duplicate requests and verify exactly one order committed, zero extra holds and no unexpected 500 errors. Current implementation may still need exception handling for SQL serialization conflicts.
8. Submit with a new UUID after adding new cart items; expect an independent order.
9. Verify missing/malformed header returns 400 without inventory mutation.
10. Test same key under a different authenticated user; it must not expose another customer's order.

## Known risks / next work

- Full EF Core migration history is missing.
- Need explicit handling of SQL Server deadlocks and unique constraint races, with safe bounded retries.
- JWT is still stored in browser localStorage; replace with HttpOnly session cookie / CSRF mechanism before production.
- Online payments, Zalo, image search and most planned AI modules are not implemented.
- Do not claim the entire application runs end-to-end until verified on an environment with .NET, SQL Server and npm dependencies.
