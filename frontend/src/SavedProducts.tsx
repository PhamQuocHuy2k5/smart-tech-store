import React, {useEffect,useState} from 'react';
import {Link} from 'react-router-dom';
import {api,money,type Product} from './api';

type Mode='saved'|'compare';
const keys:Record<Mode,string>={saved:'sts_saved_slugs',compare:'sts_compare_slugs'};
function readSlugs(mode:Mode):string[]{
 try{const values=JSON.parse(localStorage.getItem(keys[mode])||'[]');return Array.isArray(values)?values.filter((s):s is string=>typeof s==='string').slice(0,100):[]}
 catch{return []}
}
const smallestPrice=(p:Product)=>p.variants.filter(v=>v.price>0).map(v=>v.price).sort((a,b)=>a-b)[0];
const availability=(p:Product)=>p.variants.reduce((sum,v)=>sum+Math.max(0,v.available),0);
export default function SavedProducts(){
 const [mode,setMode]=useState<Mode>('saved');
 const [ids,setIds]=useState<string[]>([]);
 const [items,setItems]=useState<Product[]>([]);
 const [loading,setLoading]=useState(true);
 const [error,setError]=useState('');
 useEffect(()=>{const refresh=()=>setIds(readSlugs(mode));refresh();window.addEventListener('sts-saved-changed',refresh);window.addEventListener('storage',refresh);return()=>{window.removeEventListener('sts-saved-changed',refresh);window.removeEventListener('storage',refresh)}},[mode]);
 useEffect(()=>{let alive=true;setLoading(true);setError('');
  Promise.allSettled(ids.map(slug=>api<Product>('/products/'+encodeURIComponent(slug)))).then(results=>{
   if(!alive)return;
   setItems(results.flatMap((r)=>r.status==='fulfilled'?[r.value]:[]));
   const lost=results.filter(r=>r.status==='rejected').length;
   if(lost)setError(`${lost} sản phẩm không tải được hoặc không còn trong danh mục.`);
  }).finally(()=>{if(alive)setLoading(false)});
  return()=>{alive=false};
 },[ids]);
 function remove(slug:string){localStorage.setItem(keys[mode],JSON.stringify(ids.filter(x=>x!==slug)));window.dispatchEvent(new Event('sts-saved-changed'))}
 function clear(){localStorage.removeItem(keys[mode]);window.dispatchEvent(new Event('sts-saved-changed'))}
 return <section className="shell spaced"><div className="sectiontitle"><div><span className="eyebrow red">SMART TECH STORE</span><h1>Yêu thích & so sánh sản phẩm</h1><p>Chọn sản phẩm từ danh mục để xem lại và so sánh thông tin.</p></div></div>
 <p className="saved-info">Danh sách được lưu trên trình duyệt đang sử dụng, không đồng bộ tài khoản. Giá và tồn kho hiển thị theo API hiện tại; sản phẩm chưa định giá sẽ không thể đặt hàng.</p>
 <div className="saved-toolbar"><button type="button" className={mode==='saved'?'active':''} onClick={()=>setMode('saved')}>♡ Đã lưu ({readSlugs('saved').length})</button><button type="button" className={mode==='compare'?'active':''} onClick={()=>setMode('compare')}>⇄ So sánh ({readSlugs('compare').length}/4)</button>{ids.length>0&&<button type="button" onClick={clear}>Xóa danh sách</button>}</div>
 {error&&<p role="alert" className="error">{error}</p>}
 {loading?<div role="status">Đang tải thông tin sản phẩm...</div>:items.length===0?<div className="empty">Chưa có sản phẩm trong danh sách. <Link to="/">Khám phá danh mục →</Link></div>:mode==='saved'?<div className="saved-list">{items.map(p=><article className="saved-card" key={p.slug}><Link to={'/product/'+p.slug}><img src={p.imageUrl||'/catalog/phu-kien.svg'} alt={p.name} onError={e=>{e.currentTarget.src='/catalog/phu-kien.svg'}}/></Link><b>{p.brand}</b><Link to={'/product/'+p.slug}>{p.name}</Link><strong>{smallestPrice(p)?money(smallestPrice(p)!):'Giá đang cập nhật'}</strong><span>{availability(p)>0?'Còn hàng':'Chưa mở bán / hết hàng'}</span><div className="saved-actions"><Link to={'/product/'+p.slug}>Xem chi tiết</Link><button type="button" onClick={()=>remove(p.slug)}>Bỏ lưu</button></div></article>)}</div>:<div className="comparison-scroll"><table className="comparison-table"><thead><tr><th>Tiêu chí</th>{items.map(p=><th key={p.slug}>{p.name}<button type="button" onClick={()=>remove(p.slug)} aria-label={'Xóa '+p.name}> × </button></th>)}</tr></thead><tbody><tr><th>Hình ảnh</th>{items.map(p=><td key={p.slug}><img src={p.imageUrl||'/catalog/phu-kien.svg'} alt={p.name} onError={e=>{e.currentTarget.src='/catalog/phu-kien.svg'}}/></td>)}</tr><tr><th>Thương hiệu</th>{items.map(p=><td key={p.slug}>{p.brand}</td>)}</tr><tr><th>Danh mục</th>{items.map(p=><td key={p.slug}>{p.category}</td>)}</tr><tr><th>Giá đã xác nhận</th>{items.map(p=><td key={p.slug}>{smallestPrice(p)?money(smallestPrice(p)!):'Chưa định giá'}</td>)}</tr><tr><th>Tình trạng kho</th>{items.map(p=><td key={p.slug}>{availability(p)} sản phẩm khả dụng</td>)}</tr><tr><th>Cấu hình / SKU</th>{items.map(p=><td key={p.slug}>{p.variants.map(v=><p key={v.id}>{v.label} • {v.sku}</p>)}</td>)}</tr><tr><th>Mô tả</th>{items.map(p=><td key={p.slug}>{p.description}</td>)}</tr><tr><th>Thao tác</th>{items.map(p=><td key={p.slug}><Link to={'/product/'+p.slug}>Xem chi tiết →</Link></td>)}</tr></tbody></table></div>}
 </section>
}
