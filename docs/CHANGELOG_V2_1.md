# V2.1 – Targeted functionality & honest QA (from V2.0)

- Raised public product list safety cap 150 → 500 to stop hiding 100 out of 250 catalog entries.
- Added storefront pagination (24 products/page, previous/next).
- Added genuinely clickable favorite and comparison buttons and a `/saved` page. The page queries current API product details and clearly states that selection is stored in the local browser only.
- Added a working "Mua ngay" path (authenticated customer, confirmed price/stock) using existing cart API followed by checkout navigation.
- Made Windows launcher check both builds before starting and report readiness individually with log tails if startup fails. Added `CHAY_TAT_CA.ps1` as entrypoint.
- Added catalog/static audit, a new UML sequence diagram, and SDLC/ADLC acceptance matrix.
- **Not completed:** 250 verified photos and product-specific variant data; LLM/RAG and other AI hubs; .NET/SQL/E2E acceptance and security upgrades.

No prices, inventory quantities, revenue totals, customer reviews or AI predictions were fabricated for the storefront.
- Improved the one-command launcher with a visible-terminal fallback if Windows terminates background processes; the fallback keeps API/AI/Vite errors visible instead of silently failing readiness.
