"""Offline source-contract / catalog metadata audit. Does NOT replace build or E2E tests."""
import json
from collections import Counter
from pathlib import Path
import sys

ROOT=Path(__file__).resolve().parents[1]
catalog=json.loads((ROOT/'docs/PRODUCT_CATALOG_250.json').read_text(encoding='utf-8'))
backend=(ROOT/'backend/SmartTech.Api/Program.cs').read_text(encoding='utf-8')
frontend=(ROOT/'frontend/src/main.tsx').read_text(encoding='utf-8')
errors=[]
checks=[]
def check(label,condition):
    checks.append((label,bool(condition)))
    if not condition:errors.append(label)

check('250 catalog entries',len(catalog)==250)
slugs=[r['slug'] for r in catalog]
check('250 unique nonempty product slugs',len(set(slugs))==250 and all(slugs))
counts=Counter(r['category'] for r in catalog)
expected={'Điện thoại':45,'Laptop':40,'Máy tính bảng':20,'Đồng hồ thông minh':20,'Âm thanh':30,'PC và linh kiện':50,'Phụ kiện':30,'Gaming':15}
check('8 category targets',counts==expected)
check('required product fields',all(all(r.get(k) for k in ('name','brand','slug','category','photo','photo_type')) for r in catalog))
check('no public product cutoff under 250','query.Take(500)' in backend)
check('favorites/compare navigation','/saved' in frontend and (ROOT/'frontend/src/SavedProducts.tsx').exists())
check('checkout idempotency', 'Idempotency-Key' in frontend and 'ClientRequestId' in backend)
check('SQL and AI readiness endpoints', all(x in backend for x in ('/api/health/ready','/api/products')))
check('PowerShell launcher present',(ROOT/'CHAY_SMART_TECH_STORE.ps1').exists())
check('actual image placeholder policy',sum(r['photo_type']=='illustration' for r in catalog) >= 200)

for title,passed in checks:
 print(('PASS' if passed else 'FAIL')+' | '+title)
print('\nCATALOG IMAGE ACCOUNTING:')
print('product-specific reference filenames:',sum(r['photo_type']=='wikimedia_filename' for r in catalog))
print('category illustration (NOT an actual product photo):',sum(r['photo_type']=='illustration' for r in catalog))
print('Image licence and external availability were NOT checked by this offline tool.')
print('Storefront / backend / SQL Server end-to-end status: NOT TESTED')
print('RESULT:',f'{len(checks)-len(errors)}/{len(checks)} static checks passed')
sys.exit(1 if errors else 0)
