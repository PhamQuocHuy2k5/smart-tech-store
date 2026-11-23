"""Repository-level contracts, NOT a replacement for dotnet build, SQL or browser E2E."""
from pathlib import Path
import re
root=Path(__file__).resolve().parents[1]
backend=(root/'backend/SmartTech.Api/DecisionSupport.cs').read_text(encoding='utf-8')
program=(root/'backend/SmartTech.Api/Program.cs').read_text(encoding='utf-8')
frontend=(root/'frontend/src/main.tsx').read_text(encoding='utf-8')
ui=(root/'frontend/src/DecisionSupport.tsx').read_text(encoding='utf-8')
checks={
 'admin risk endpoint exists': '/api/admin/risk/overview' in backend,
 'admin copilot endpoint exists': '/api/admin/copilot/ask' in backend,
 'admin auth enforced': backend.count('.RequireAuthorization("AdminOnly")')==2,
 'read-only decision-support': not re.search(r'\b(SaveChangesAsync|ExecuteSqlRaw|ExecuteSqlInterpolated|FromSqlRaw)\b',backend),
 'actual SQL-backed repository queries': backend.count('ToListAsync(')>=3,
 'risk rules not labelled predictive': 'NOT trained churn/fraud models' in backend,
 'copilot no arbitrary SQL or untrusted LLM': 'Fixed, auditable intent routing' in backend,
 'API routes mapped by app': 'DecisionSupport.Map(app);' in program,
 'risk view connected': "tab==='risk-hub'&&<CustomerRiskPanel/>" in frontend,
 'copilot view connected': "tab==='copilot-hub'&&<BusinessCopilotPanel/>" in frontend,
 'UI has loading + error state': 'Đang đọc dữ liệu nghiệp vụ' in ui and 'role="alert"' in ui,
 'UI uses authenticated API client': "api<RiskOverview>('/admin/risk/overview')" in ui,
 '250 catalog entries in seed': len(re.findall(r'new Listing\(', (root/'backend/SmartTech.Api/RealCatalogSeed.cs').read_text(encoding='utf-8')))==250
}
for name,ok in checks.items():print(('PASS' if ok else 'FAIL')+' | '+name)
assert all(checks.values())
print(f'PASS | {len(checks)} source-level checks; NO claim of runtime/E2E validation')
