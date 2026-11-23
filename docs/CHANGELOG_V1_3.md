# SMART TECH STORE V1.3 – SDLC/ADLC execution evidence

## Scope
Based on V1.2; no rewrite of frontend, backend or AI pipeline.

### Implemented
- Added `CHAY_SMART_TECH_STORE.ps1`, `DUNG_SMART_TECH_STORE.ps1`, `KIEM_TRA_HE_THONG.ps1` and Vietnamese user instructions `BAT_DAU_O_DAY.md`.
- One-command first-run workflow: prerequisite checks, initial local key generation, dependency installation, development-only SQL database creation via `EnsureCreated`, launch backend / FastAPI / Vite and probe readiness.
- Added explicit `Demo:AutoCreate` switch *only for Development*, leaving the original sample-data seed opt-in.
- Excluded `.local` from source control; local secrets are not shipped in the archive.
- Failure diagnostics in `.local/logs`.

### Tested in this session
- Executed `python -m pytest tests -q` from `ai-service`: **39 passed**; raw output in `docs/TEST_V1_3.txt`.
- Checked existence of launcher files and source modifications.

### Not verified
- Windows PowerShell launcher end-to-end (no Windows/SQL Server environment available).
- .NET 10 compile/restore, EF Core SQL Server migrations or SQL integration.
- npm/Vite production build (dependencies not available in current environment).
- Business workflow integration: checkout, concurrency, inventory state transitions, Excel, email, online payments.
- UI polish/AI extended features/complete UML coverage.

## Acceptance rule
Do not mark as a ready-to-submit application until the above missing checks pass on target machine. The V1.3 launcher is a developer convenience, not a substitute for deployment and integration tests.
