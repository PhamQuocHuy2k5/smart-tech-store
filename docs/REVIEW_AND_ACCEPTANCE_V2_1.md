# SMART TECH STORE V2.1 – SDLC/ADLC technical review and acceptance

**Baseline:** V2.0 expanded catalog (the attached existing source, not a new project).
**Target environment:** Windows, SQL Server Express, .NET 10, Node.js 22+, Python 3.11/3.12.
**Rule:** A changed source file or a mocked UI is not a PASS for running business processes.

## 1. Request → implementation → evidence traceability

| ID | User requirement | Concrete location | Status |
|---|---|---|---|
| CAT-01 | 250 products in eight categories | `RealCatalogSeed.cs`, `docs/PRODUCT_CATALOG_250.json` | PASS metadata audit; SQL runtime NOT TESTED |
| CAT-02 | All catalog products visible | `Program.cs` `/api/products` now fetches up to 500, homepage client renders 24/page | Code changed, frontend/backend build NOT TESTED |
| CAT-03 | Real photos for all 250 | 17 Commons filenames, 233 labeled category illustration placeholders | **NOT MET**; licensing and URL availability NOT VERIFIED |
| UI-01 | Saved favorites | `/saved` page, browser localStorage | Code implemented; browser E2E NOT TESTED |
| UI-02 | Product comparison | `/saved` comparison table, max 4 real catalog records | Code implemented; browser E2E NOT TESTED |
| UI-03 | Buy now | Detail page adds selected SKU to cart then navigates checkout | Code implemented; browser E2E NOT TESTED |
| UX-01 | Pagination | 24 items per page, previous/next | Code implemented; browser E2E NOT TESTED |
| OPS-01 | One-command Windows start | `CHAY_TAT_CA.ps1`, amended `CHAY_SMART_TECH_STORE.ps1` | Script written; Windows runtime NOT TESTED |
| QA-01 | Python AI regression | `ai-service/tests` | **PASS: 39/39** in current environment |
| QA-02 | Catalog & source audit | `tools/VERIFY_SOURCE.py` | **PASS: 10/10** offline/static checks |
| QA-03 | TypeScript source parses | Global TypeScript parser | PASS syntax only; `tsc` type-check and Vite build NOT RUN |
| QA-04 | SQL Server and checkout | Requires a Windows SQL instance | **BLOCKED: no .NET SDK or SQL Server in this execution environment** |
| QA-05 | Backend security advisories | NuGet dependency warnings reported in prior Windows log | OPEN: review/update vulnerable packages after compatibility testing |
| AI-01 | Forecast model and replenishment | `ai-service`, backend endpoints, admin panels | Python units PASS; full SQL-backed workflow NOT TESTED |
| AI-02 | LLM/RAG, PC Builder, visual search, risk engine, business copilot | Some UI placeholders exist | **NOT IMPLEMENTED / NOT VERIFIED**, do not claim AI results |
| DOC-01 | UML corresponds to code | Existing diagrams plus `docs/uml/Customer_Saved_Products_V2_1.puml` | Partially complete; full diagram/code audit still needed |

## 2. Functional scope currently present in source

React storefront, browse/search, product details, cart, COD checkout, customer orders/cancellation, admin products/pricing/stock/orders, business reporting, Excel, forecast/monitoring/simulation, and the five AI navigation workspaces. **Presence in source does not mean integration acceptance.**

## 3. High-priority gaps and risks

1. Verify .NET + React production builds on Windows **for V2.1**, not just V1.7.1.
2. Confirm SQL Server connection and DB auto-creation in **Development only**. The script seeds 250 catalog entries only with `-DemoData`; this does not invent prices or stock. Older DBs may need schema migration, not `EnsureCreated`.
3. Test full customer signup → cart → COD checkout → admin processing → shipment → completion, including concurrency, stock reservation and idempotency.
4. Verify chart/Excel financial reconciliation with SQL data and test filters/date boundaries.
5. Vet **250 actual photos, product-specific SKUs and manufacturer specs**; the 233 illustrations are **not photos**. Avoid copying copyrighted store photos.
6. Implement LLM/RAG, PC Builder, visual search and risk/copilot as separate authorized work; current hubs must remain honest about unavailable functions.
7. Update vulnerable NuGet/npm dependencies only after verifying breaking changes. Never blindly use `npm audit fix --force`.
8. Complete UML traceability and demonstration report with observed evidence.

## 4. Manual Windows acceptance test (record actual results)

- `powershell -ExecutionPolicy Bypass -File .\CHAY_TAT_CA.ps1 -SqlServer 'LAPTOP-FGT2G759\SQLEXPRESS' -DemoData`
- Open `http://127.0.0.1:5173` and check product count, paginate to the last page, view product detail, save 2 devices, compare them, refresh saved page.
- Open `http://localhost:5000/api/health` (process health) and `/api/health/ready` (SQL connectivity). Both must return HTTP 200 before claiming SQL readiness.
- Open `http://127.0.0.1:8000/health` to check AI liveness; protected endpoints need the internal key.
- Create a test customer account (Development DB only), log in, add a price-confirmed in-stock SKU to cart, submit COD once and repeat with the same `Idempotency-Key`: only **one** order should exist.
- Cancel eligible order and check reserved stock released; repeat with two clients to prove no overselling.
- Admin dashboard and Excel should agree with the same completed orders and dates.
- Record screenshots/logs and mark each item PASS, FAIL, BLOCKED, or NOT TESTED.

**Release criterion:** Do not label this ZIP '100% complete' before these tests and required AI/asset sourcing are finished.
