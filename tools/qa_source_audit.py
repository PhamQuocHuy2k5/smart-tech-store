"""Non-destructive checks. Does not certify commercial SKU data or rights to photos."""
from __future__ import annotations
import collections
import json
from pathlib import Path
import re
import sys

root = Path(__file__).resolve().parents[1]
seed = (root / 'backend/SmartTech.Api/RealCatalogSeed.cs').read_text(encoding='utf-8')
frontend = (root / 'frontend/src/main.tsx').read_text(encoding='utf-8')
api = (root / 'backend/SmartTech.Api/Program.cs').read_text(encoding='utf-8')
# Listing literals are authored on one C# source line.
listing = re.compile(r'new Listing\("([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)"\)')
items = listing.findall(seed)
slugs = [x[3] for x in items]
images = [x[7] for x in items]
missing_art = [img for img in images if img.startswith('/catalog/') and not (root / 'frontend/public' / img.lstrip('/')).is_file()]
report = {
  'source_listings': len(items),
  'distinct_slugs': len(set(slugs)),
  'categories': dict(collections.Counter(x[0] for x in items)),
  'category_illustrations': sum(x.startswith('/catalog/') for x in images),
  'external_image_file_references': sum(not x.startswith('/catalog/') for x in images),
  'missing_local_art': sorted(set(missing_art)),
  'api_has_readiness': '/api/health/ready' in api,
  'frontend_discloses_fallback_art': 'sts-image-disclaimer' in frontend and 'Hình minh họa' in frontend,
  'windows_visible_launcher_exists': (root / 'CHAY_STS_DEVELOPMENT.ps1').is_file(),
}
checks = {
  'catalog_has_250_source_listings': len(items) == 250,
  'no_duplicate_catalog_slugs': len(set(slugs)) == len(items),
  'all_local_category_art_present': not missing_art,
  'backend_health_endpoint_exists': report['api_has_readiness'],
  'image_fallback_is_explicit': report['frontend_discloses_fallback_art'],
  'visible_windows_launcher_present': report['windows_visible_launcher_exists'],
}
report['static_checks'] = checks
report['status'] = 'PASS' if all(checks.values()) else 'FAIL'
print(json.dumps(report, ensure_ascii=False, indent=2))
# DO NOT mark verification of 250 product photos as passing; this is only a source-data audit.
sys.exit(0 if all(checks.values()) else 1)
