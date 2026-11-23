# SMART TECH STORE V1.7.1 - build hotfix

Fixes derived from actual Windows build diagnostics provided by the user (2026-11-06).

- Fix CS8110: evaluate authenticated user ID outside EF Core IQueryable expression trees.
- Fix CS0833: unique names for Id fields in anonymous JSON response.
- Fix TS2339: add Vite import.meta.env type declaration.
- Fix TS18047: guard nullable forecast monitor data before reading series.
- Fix TS2367 / TS2339: avoid shadowing selected variant ID in product detail predicate.
- Fix Windows PowerShell/python -c quoting in launcher version check.

Validation status: syntax/source changes reviewed. .NET SDK and local SQL Server are unavailable in the packaging environment; backend compile, integration checks and real Windows launcher require verification on the user's machine.

From the project root:

```powershell
dotnet build .\backend\SmartTech.Api\SmartTech.Api.csproj
cd .\frontend; npm run build; cd ..
powershell -ExecutionPolicy Bypass -File .\CHAY_SMART_TECH_STORE.ps1 -SqlServer "LAPTOP-FGT2G759\SQLEXPRESS" -DemoData -SkipInstall
```

Do not share `.local/` files, which may contain development credentials.
