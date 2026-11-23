#!/usr/bin/env python3
"""Create an evidence-based shortlist of licensed Wikimedia Commons pictures.

No automatic image-to-product assignment: Commons search can return the wrong product
variant, and CC license / attribution requirements must be inspected by a person.
Run while online on Windows:
  py tools/IMAGE_REVIEW_COMMONS.py --limit 250
Output docs/image_review_candidates.csv; review exact product and license before use.
"""
import argparse,csv,json,re,time,urllib.parse,urllib.request
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'backend/SmartTech.Api/RealCatalogSeed.cs'
OUTPUT=ROOT/'docs/image_review_candidates.csv'
# C# catalogue's first 3 listing fields: category, slug, name, product slug.
PATTERN=re.compile(r'new Listing\("([^"]+)",\s*"([^"]+)",\s*"([^"]+)",\s*"([^"]+)"')
API='https://commons.wikimedia.org/w/api.php'
HEADERS={'User-Agent':'SmartTechStoreEducationalProject/1.0 (image license review; no automatic reuse)'}

def query_licensed_candidates(name:str):
    params={'action':'query','format':'json','generator':'search','gsrsearch':'file:'+name,'gsrnamespace':6,'gsrlimit':4,
            'prop':'imageinfo','iiprop':'url|extmetadata','iiurlwidth':600}
    url=API+'?'+urllib.parse.urlencode(params)
    req=urllib.request.Request(url,headers=HEADERS)
    with urllib.request.urlopen(req,timeout=20) as response:
        data=json.load(response)
    for page in data.get('query',{}).get('pages',{}).values():
        info=(page.get('imageinfo') or [{}])[0]
        meta=info.get('extmetadata',{})
        def field(k):return re.sub('<[^>]+>','',meta.get(k,{}).get('value','')).strip()
        yield {'file_title':page.get('title',''),'url':info.get('descriptionurl',''),'preview':info.get('thumburl',''),
               'license':field('LicenseShortName'),'license_url':field('LicenseUrl'),'artist':field('Artist'),
               'usage_terms':field('UsageTerms')}

def main():
    p=argparse.ArgumentParser();p.add_argument('--limit',type=int,default=250);p.add_argument('--delay',type=float,default=0.4)
    args=p.parse_args()
    entries=PATTERN.findall(SOURCE.read_text(encoding='utf-8'))
    OUTPUT.parent.mkdir(parents=True,exist_ok=True)
    rows=[]
    for n,(category,cat_slug,name,slug) in enumerate(entries[:args.limit],1):
        try:
            matches=list(query_licensed_candidates(name))
            for m in matches:
                # A candidate is NOT verified; filenames/metadata may be inaccurate.
                rows.append({'slug':slug,'product_name':name,'category':category,'review_status':'NEEDS_HUMAN_VERIFICATION',**m})
            if not matches:rows.append({'slug':slug,'product_name':name,'category':category,'review_status':'NO_CANDIDATE'})
        except Exception as exc:
            rows.append({'slug':slug,'product_name':name,'category':category,'review_status':'SEARCH_ERROR: '+str(exc)[:100]})
        if n<len(entries[:args.limit]):time.sleep(max(0,args.delay))
        if n%25==0:print(f'Queried {n}/{min(len(entries),args.limit)} products')
    columns=['slug','product_name','category','review_status','file_title','url','preview','license','license_url','artist','usage_terms']
    with OUTPUT.open('w',encoding='utf-8-sig',newline='') as out:
        w=csv.DictWriter(out,fieldnames=columns);w.writeheader();w.writerows(rows)
    print(f'{len(rows)} review candidates written to {OUTPUT}')
    print('Do not automatically use these images without verifying exact model and acceptable reuse terms.')
if __name__=='__main__': main()
