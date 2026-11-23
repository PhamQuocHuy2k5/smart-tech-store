# SMART TECH STORE — Actual audit & incremental engineering handoff

## Scope and source

Input is the user-supplied `SMART_TECH_STORE_V2_2_PC_COMPATIBILITY_CHECKED(1).zip`. No replacement project was created. This package modifies that source in place.

## Changes applied

1. **Windows startup:** `CHAY_TAT_CA.ps1` now invokes `CHAY_STS_DEVELOPMENT.ps1`. The latter validates runtime prerequisites, generates/reuses development-only credentials, compiles both back and front ends, opens visible child terminals with inherited env configuration, separately checks frontend, API liveness, SQL readiness, and AI readiness. It does not claim the store is ready when only React responds. This is designed for Windows and **has not been run on the user's Windows machine**.
2. **Product image transparency:** the `Photo` component in `frontend/src/main.tsx` now labels product-category illustrations and broken-image fallbacks as **Hình minh họa**. It preserves item-specific photo URLs where available, and does not claim those have been license-verified. Styling added to `frontend/src/style.css`.
3. **Source-level catalogue audit:** `tools/qa_source_audit.py` verifies the 250-source-listing total, unique slugs, per-category totals, local illustration asset existence, and key code references. It makes **no claim** about product identity, commercial SKU verification, copyright permission, stock levels, price verification, or web-UI function.
4. **UML:** `docs/uml/System_Component_Implemented.puml` describes the *implemented* main components, with limitations called out. It does not depict the incomplete advanced AI modules as operational.
5. **Documentation:** updated `BAT_DAU_O_DAY.md` to refer to the visible-process launcher and identify the source catalogue's price/stock limitations.

## Test execution (in this engineering environment)

| Test / gate | Status | Evidence |
| --- | --- | --- |
| Python AI regression suite | PASS | `python -m pytest ai-service/tests -q`: 39 passed |
| PC compatibility Node tests | PASS | `node --experimental-strip-types --test frontend/tests/pcCompatibility.test.mjs`: 8 passed |
| Catalogue/asset/static contract audit | PASS | `python tools/qa_source_audit.py`: 6/6 static checks passed |
| TypeScript/TSX **syntax only** | PASS | TypeScript `createSourceFile` parse of 10 files: 0 parse diagnostics |
| React production build, current package | BLOCKED | npm offline install fails (`@types/node` not cached), dependencies absent |
| ASP.NET Core build, current package | BLOCKED | .NET SDK not present in test container |
| Windows launcher execution | NOT TESTED | Windows / PowerShell runtime unavailable in test container |
| SQL Server integration | BLOCKED | SQL Server instance on user's PC is not reachable from this environment |
| Browser/checkout/admin end-to-end | NOT TESTED | integrated services not running in test environment |
| 250 authentic product photos and legal reuse | NOT IMPLEMENTED | 233 category illustration references and 17 external file references; none formally licensed/audited here |
| LLM+RAG, complete PC builder, visual search, risk ML, business LLM copilot | NOT IMPLEMENTED | only partial/rule-based mechanisms in original source |

*PASS for syntax or source-level checks is not a full build or E2E PASS.*

## Prioritized unresolved defects and risks

- Product seed assigns zero sellable stock and zero price to all imported variants. This is intentional to avoid fabricated commercial information; selling flows require Admin entry of verified prices and stock. With zero stock, checkout cannot be demonstrated with these imported products without explicitly establishing legitimate **development test inventory** and labeling it as synthetic.
- Backend uses `EnsureCreatedAsync` in Development. This cannot substitute for an EF migration strategy when evolving a persistent schema. Never run against an existing production database without backup and migration planning.
- Actual SQL Server instance `LAPTOP-FGT2G759\\SQLEXPRESS` must be verified on the user's PC. HTTP liveness is not proof of DB connectivity.
- Open package advisories from previous Windows logs: Microsoft.OpenApi 2.3.0 and System.Security.Cryptography.Pkcs 9.0.4; npm packages also had reported vulnerabilities. Re-evaluate upgrades and run dependency tests in a fully provisioned environment.
- Not all requested admin CRUD, payments, AI capabilities, image rights or UML acceptance artifacts are in place. Do not release as 100% complete.
- The launcher's visible PowerShell terminals should be closed individually after use; the older stop script tracks the older background process launcher and may not close these terminals.

## Windows run command

From the **project root** (folder containing `CHAY_TAT_CA.ps1`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\CHAY_TAT_CA.ps1 -SqlServer 'LAPTOP-FGT2G759\SQLEXPRESS' -DemoData
```

Use `-SkipInstall` after dependencies exist. Keep the terminal windows open. Check `http://127.0.0.1:5173`, `http://127.0.0.1:5000/api/health`, `http://127.0.0.1:5000/api/health/ready`, and `http://127.0.0.1:8000/health`. The launcher prints each outcome separately.

## Next acceptance milestones

1. Confirm the Windows launcher and SQL Server connectivity with real console evidence.
2. Implement and test a full COD checkout against *explicitly labeled test data* including concurrency; fix defects.
3. Refine storefront, product imagery, data validation and admin content-management workflows with browser screenshots taken from the running app.
4. Verify report and Excel reconciliation against SQL Server fixture records.
5. Implement and scientifically evaluate the remaining promised AI modules with available dataset/provider constraints; synchronize UML, test traceability and capstone material.
