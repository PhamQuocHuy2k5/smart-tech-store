# V1.7 — Consolidate AI into five workspaces

## Added
- Route `frontend /ai-tools` with two customer AI workspaces.
- Consolidated admin AI modules into one expandable demand/inventory navigation group.
- Admin status workspaces for customer/risk and business copilot with working links, honest implementation status (no fake inference).
- Responsive UI styles; component UML; implementation mapping document; static workspace checks.

## Preserved
- Existing checkout, JWT, inventory, SQL models, analytics, forecast APIs, simulation, LLM optional catalog chat.

## Verification
- `python -m pytest -q ai-service/tests`: **39 passed**.
- `python tools/check-report-contract.py`: **6 static checks PASS**.
- `python tools/check-ai-workspaces.py`: **11 static checks PASS**.
- `TypeScript createSourceFile TSX parse`: **0 syntax diagnostics**.
- `npm install --offline`: **NOT READY** (missing @types/node in npm cache). Frontend production build not confirmed.
- ASP.NET, SQL Server, E2E: **NOT RUN** on this container (SDK/services unavailable).

## Explicitly not yet complete
- PC Builder, visual/image embedding, LLM RAG vector retrieval, fraud/churn/warranty classifiers and natural-language business copilot.
- Full UI/API/SQL integration and Windows launcher acceptance tests.
