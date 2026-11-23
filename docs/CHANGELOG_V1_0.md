# SMART TECH STORE V1.0 – incremental hardening

Source: V0.9; changes are limited to checkout validation, defensive inventory checks and runnable QA documentation.

## Changed code
- `backend/SmartTech.Api/Program.cs`: validate COD shipping data **before** looking up a prior idempotent order. Reusing the same idempotency key with different shipping/payment details now returns HTTP 409 (previously returned unrelated prior order). Add max-length checks.
- `backend/SmartTech.Api/Program.cs`: Admin transition `Processing → Shipped` and cancellation now checks reserved/on-hand inventory before decrement, returns 409 without saving on mismatch.
- `tools/smoke-cod.ps1`: executable HTTP smoke test for register, cart, COD checkout, repeat request and cancellation against a running local SQL Server-backed API.
- `docs/uml/Checkout_Idempotency_Sequence_V1_0.puml`: updated interaction model for the checkout behavior.

## Tests actually executed in this environment
- `cd ai-service && python -m pytest -q`: **29 passed**.
- Frontend `npm install --prefer-offline`: **TIMED OUT** because dependencies could not be installed in the runtime. Consequently NO React build is claimed.
- .NET SDK and SQL Server are not installed in this execution environment. NO backend build, DB integration, checkout smoke or browser E2E test is claimed.

## Critical remaining risks
- Concurrent same-key checkout or SQL Server deadlocks may still return server errors; run concurrent integration tests and implement a transaction/retry policy before production.
- Existing DB uses `EnsureCreated` and manual schema upgrades. Move to EF Core migrations and test upgrade path on a copy of the database.
- Frontend JWT currently persists in localStorage; transition to a secure browser session approach with CSRF mitigation before public deployment.
- Order lifecycle does not yet support real payment provider, returns/refunds or complete warranty management.
- AI demand evaluation uses limited data; production readiness and real-business predictive value have not been demonstrated.

## On Windows – actual runtime smoke test
1. Start SQL Server and backend with a separate development database (README instructions).
2. Ensure at least one seeded SKU has stock >= 1.
3. In PowerShell: `powershell -ExecutionPolicy Bypass -File .\\tools\\smoke-cod.ps1 -BaseUrl http://localhost:5000`
4. Record output and verify database/stock invariants in SSMS. This test creates a temporary user, COD order, and cancels it; run in a disposable development database only.
