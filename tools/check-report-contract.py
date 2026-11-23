from pathlib import Path
root=Path(__file__).resolve().parents[1]
api=(root/'backend/SmartTech.Api/BusinessAnalytics.cs').read_text(encoding='utf-8')
ui=(root/'frontend/src/BusinessReports.tsx').read_text(encoding='utf-8')
checks={
 '3 distinct backend rankings':all(x in api for x in ['topByUnits = products.OrderByDescending(x => x.Units)','topByProfit = products.OrderByDescending(x => x.Profit)','top = products.OrderByDescending(x => x.Revenue)']),
 'API result fields':all(x in api for x in ['TopByUnits','TopByProfit','TopProducts']),
 '3 Excel worksheets':all(x in api for x in ['"Top doanh thu"','"Top ban chay"','"Top loi nhuan"']),
 'frontend selector':all(x in ui for x in ["setRank('units')","setRank('profit')","setRank('revenue')"]),
 'data binding':all(x in ui for x in ['report.topByUnits','report.topByProfit','report.topProducts']),
 'admin permission':api.count('.RequireAuthorization("AdminOnly")')>=2,
}
for name,passed in checks.items():print(('PASS' if passed else 'FAIL')+' | '+name)
assert all(checks.values())
print('NOTE: Static contract checks, not build/integration tests.')
