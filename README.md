# SMART TECH STORE (STS)

**AI-assisted technology e-commerce and business intelligence platform** — Đồ án II, Đại học Nam Cần Thơ.

> **Status: under development.** Some features exist in source but have not been verified end-to-end on SQL Server. This repository is provided for technical review and educational demonstration, **not** as a production-ready store.

## Overview

SMART TECH STORE combines a React storefront, ASP.NET Core API, SQL Server database, and a Python/FastAPI service for demand forecasting and related business analytics. STS branding uses blue–purple accents. Product data includes an expanded *candidate catalogue* of 250 entries across 8 categories; **233 images are category illustrations rather than verified model-specific photos**, and price/stock/model metadata require validation before commercial use.

## Implemented in source (not automatically end-to-end verified)

- Customer-facing product browsing, product detail, search and catalogue navigation.
- Shopping cart, COD order workflow, login and account-related API/business logic.
- Product favorites and comparison features using browser-local storage.
- Admin reporting and Excel export; AI demand-forecasting service and replenishment analysis.
- PC component compatibility rules and user interface.
- Customer/risk analytics and business question endpoints (rule-based / predefined queries; **not** a verified trained risk model or full LLM/RAG assistant).

Known gaps: exact-model imagery for the complete catalogue, LLM/RAG, visual search, complete automated PC builder, integration/end-to-end verification, and production deployment. Consult `docs/DELIVERY_STATUS_CURRENT.md` and `docs/ENGINEERING_REVIEW_CURRENT.md`.

## Technology

| Layer | Stack |
| --- | --- |
| Frontend | React 18, TypeScript, Vite, React Router, Recharts |
| API | ASP.NET Core 10, Entity Framework Core, JWT |
| Database | Microsoft SQL Server / SQL Server Express |
| AI | Python, FastAPI, scikit-learn |
| Reporting | ClosedXML / Excel |
| Documentation | Markdown, PlantUML |

## Repository layout

```text
frontend/             React + TypeScript storefront / admin
backend/SmartTech.Api/ ASP.NET Core API and EF Core models
ai-service/           Python FastAPI / forecasting tools
 database/            SQL scripts (development options labelled)
docs/                UML, historical notes, QA evidence
 tools/               Development and verification utilities
CHAY_TAT_CA.ps1       Windows development startup
DUNG_SMART_TECH_STORE.ps1    Stop script
```

## Requirements

Windows 11 or another supported OS with **.NET 10 SDK**, **Node.js/npm**, **Python 3.11+**, and **SQL Server**. These services are not hosted by GitHub Pages.

### Windows development start

From the extracted repository root in PowerShell, substitute your **own** SQL Server instance:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\CHAY_TAT_CA.ps1 -SqlServer "localhost\SQLEXPRESS" -DemoData
```

**`-DemoData` is for isolated development databases only.** Never point this seed operation at production. See `BAT_DAU_O_DAY.md` and `docs/README_PREVIOUS.md` for detailed setup, JWT development secret instructions, and caveats. Do not commit `.env`, local credentials, SQL backups, JWT secrets, or real customer data.

### Useful checks

```powershell
cd frontend
npm install
npm run build
npm run test:pc
```

Python test setup follows `ai-service/requirements.txt` and `ai-service/tests/`. Backend compilation can be checked with:

```powershell
dotnet build .\backend\SmartTech.Api\SmartTech.Api.csproj
```

These commands are **instructions**, not claims that all tests have passed in the current release.

## Branding and media

The STS logo, banner, and favicon are under `frontend/public/brand/`. Category illustrations are under `frontend/public/catalog/`. Third-party image URLs in product records should be reviewed for usage terms before public or commercial display. See `docs/REAL_PRODUCT_IMAGES.md`.

## Security and publishing

This repository excludes environment secrets and build outputs through `.gitignore`. Review changes and Git history before each public push. `PUBLISH_GITHUB_STS.ps1` implements an additional pre-push screen but **is not a security guarantee**. Never commit actual credentials or real personal information. Do not publish production databases.

## Deployment

**Source code on GitHub ≠ a running full-stack demo.** GitHub Pages can host a statically built frontend, but cannot run ASP.NET Core, SQL Server, or FastAPI. A working public demo requires separately hosted services and secure production configuration. No live demo is currently verified.

## Author

**Phạm Quốc Huy**
GitHub: https://github.com/PhamQuocHuy2k5

This is an academic development project. Contributions and verified functionality should be evaluated using actual source and test evidence.



<!-- PROJECT-OVERVIEW-START -->

## Professional Project Overview

### SMART TECH STORE

SMART TECH STORE is a technology e-commerce platform designed to integrate online shopping, intelligent product discovery and business analytics.

### Project Scope
- Product catalog and intelligent product search
- Shopping cart and order management
- PC component compatibility analysis
- Demand forecasting and inventory recommendations
- Customer and sales analytics
- Administrative dashboards and reporting

### Technology Stack
C#, ASP.NET Core, React, TypeScript, Python, FastAPI, SQL Server and machine learning.

### Project Value
Combines full-stack software engineering, artificial intelligence and data-driven retail management within a unified platform.

<!-- PROJECT-OVERVIEW-END -->
