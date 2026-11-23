"""V1.7 static UI contract check; does not claim runtime integration."""
from pathlib import Path
root=Path(__file__).resolve().parents[1]
main=(root/'frontend/src/main.tsx').read_text(encoding='utf-8')
style=(root/'frontend/src/style.css').read_text(encoding='utf-8')
checks={
'customer hub route':'path="/ai-tools"' in main,
'existing real assistant':'post(\'/ai/chat\'' in main,
'customer shop assistant card':'STS AI Shopping Assistant' in main,
'customer device advisor card':'STS AI PC & Device Advisor' in main,
'admin demand/inventory grouped':'AI Nhu cầu & Kho' in main and 'ai-sidebar-subnav' in main,
'admin customer/risk':'AI Khách hàng & Rủi ro' in main,
'admin business copilot':'AI Business Copilot' in main,
'not implemented clearly marked':'Chưa triển khai' in main,
'real admin forecast retained':'/admin/forecast/run' in main,
'analytics unchanged':'Báo cáo kinh doanh' in main,
'responsive hub styles':'@media(max-width:780px){.ai-hub-grid' in style,
}
for name,ok in checks.items():print(('PASS' if ok else 'FAIL')+' | '+name)
raise SystemExit(0 if all(checks.values()) else 1)
