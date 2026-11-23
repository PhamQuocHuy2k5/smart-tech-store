# SMART TECH STORE V0.4 — documented changes / actual validation

## Changes on top of V0.3

1. AI weekly forecast now refuses discontinuous observation periods instead of silently inserting zero sales for missing weeks. This avoids treating missing data as zero demand.
2. Recent stockouts prevent a forecast rather than using stockout-suppressed demand as valid recent lag features. Historical windows containing stockouts are excluded from model fitting/backtests.
3. Per-SKU walk-forward validation selects either Random Forest or 4-week moving-average baseline according to MAE; selected model and count of evaluation observations are returned in the API result.
4. Model version advanced to `rf-or-ma4-weekly-v2` to distinguish outputs from V0.3. The aggregate baseline and Random Forest metrics remain available for comparison.
5. Added HTTP-contract tests for service-key authorization, health endpoint, empty-history validation and prediction result shape.
6. Added editable PlantUML `Domain_Class.puml` and `Customer_UseCases.puml` based on implemented entities and endpoints.

## Actual execution evidence

Python command: `cd ai-service && PYTHONPATH=. pytest -q tests`
Result: **13 passed** in this environment (Python 3.13). Also ran `python -m compileall -q app`.

Cannot claim frontend build: `npm install` timed out, so React dependencies were not available. A global `tsc --noEmit` attempt emitted missing-module/types errors. Cannot claim C# compile/integration: .NET SDK and SQL Server are unavailable in this environment. Neither browser E2E tests nor SMTP/Zalo/LLM integrations were verified.

## Technical limitations remaining (not completed)

- The current order pipeline records `DailySales` on successful completion, not a fully reconciled daily calendar with known in-stock zero-sales days. Therefore insufficient or sparse data may correctly cause the revised forecasting service to reject a run with 422. Historical-data ingestion and stock-availability calendar are still needed before production forecasting.
- Existing forecast UI may show comparison numbers for Random Forest even when per-SKU fallback selects moving average. The response now contains `selected_method`, but the backend does not persist it per forecast. Add a persistence column/migration before relying on model attribution in reports.
- No EF Core migrations were generated; development relies on `EnsureCreated` in the existing source. Migrate before deploying or updating a live database.
- Existing inventory reorder proposal uses a simple 4-week forecast and heuristic safety stock. Lead time, incoming purchase orders and supplier optimization remain unimplemented.
- No claim of finished payment gateway, full AI RAG/image search, multi-source data collection, PC Builder, ERP-grade reporting, or complete UML suite.

## Reproduce tests on Windows

```powershell
cd ai-service
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
pip install httpx pytest
$env:PYTHONPATH='.'
pytest -q tests
```

This is an incremental verified patch, **not** the final SMART TECH STORE delivery.
