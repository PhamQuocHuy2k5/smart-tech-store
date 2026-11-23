# V1.5 | SQL-backed Analytics Extension

Base: SMART TECH STORE V1.4 BRANDED. Existing commerce, SQL schema, branding and AI endpoints preserved.

## Delivered code
- New admin tab **Báo cáo kinh doanh** with date filters, 7/30/90/365 day presets, grouping day/month/year.
- Revenue and gross-profit time series based on Completed orders, period-over-period comparison using equal-length preceding period.
- Top selling SKU revenue and gross-profit rankings; revenue by category and brand.
- Current on-hand and available stock, elapsed days since last stock movement, inventory sales/current stock ratio (NOT accounting stock turnover).
- AI proposal review workflow counts and matched historical forecast-vs-actual MAE/WAPE, excluding stockout weeks and requiring all 7 daily observations; latest saved forecast per SKU/week; not claims about causal business lift.
- New authenticated endpoints: `GET /api/admin/analytics` and `GET /api/admin/analytics.xlsx` (query parameters `from`, `to`, `group=day|month|year`). Excel includes Overview, Trend, Top products, Category, Brand, Inventory, AI; sourced from the same reporting method as UI.
- No synthetic KPI data and no database schema changes.

## Important methodological limitations
- Order completion timestamp is not stored separately: reporting attributes Completed orders to `CreatedAt` (UTC). This can shift revenue timing. Add `CompletedAt` + migration before presenting cash/bank-accrual-grade accounting.
- Historical average inventory and receipt batches are not stored. **Do not call** `units sold / current stock` an exact inventory turnover; it is a proxy. Days since last movement is not FIFO age.
- AI replenishment proposal has no separate approval timestamp, so approval counts reflect all-time records rather than the selected date filter.
- MAE/WAPE computed from elapsed forecast weeks that have observation records and no stockouts. This is not an independent model performance study and does not establish causal lift of replenishment.
- Historic categories/brands refer to current catalog mapping. For accounting-grade historical category attribution, snapshot category/brand when completing each order.
- Date filters use UTC calendar dates and inclusive start/end labels, with exclusive end in queries.

## Verification and outstanding work
- Python AI regression: 39 passed (`python -m pytest -q` in ai-service).
- React/TypeScript build: **not executed successfully**; offline npm cache misses `@types/node`.
- ASP.NET Core compile: **not executed** (dotnet SDK not available here).
- SQL Server live query and Excel file execution: **not executed** (SQL Server unavailable here).
- Source-level checks performed for new endpoint routing and UI wiring.
- Next: install .NET 10 SDK, Node.js and dependencies, SQL Server, run actual queries, create sample orders on a test DB, reconcile every metric with SQL, then run E2E.
