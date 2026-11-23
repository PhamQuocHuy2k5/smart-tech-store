import {useEffect,useState} from 'react';
import {api} from './api';
type Issue={severity:'critical'|'warning'|'info';code:string;sku:string;detail:string};
type Quality={generatedAtUtc:string;source:string;totals:{products:number;skus:number;salesRecords:number;issues:number};issues:Issue[]};
export default function DataQualityPanel(){
 const [data,setData]=useState<Quality|null>(null);
 const [error,setError]=useState('');
 const [loading,setLoading]=useState(true);
 const [filter,setFilter]=useState('all');
 async function refresh(){setLoading(true);setError('');try{setData(await api<Quality>('/admin/data-quality'));}catch(e){setError(e instanceof Error?e.message:String(e));}finally{setLoading(false);}}
 useEffect(()=>{void refresh();},[]);
 const issues=(data?.issues||[]).filter(x=>filter==='all'||x.severity===filter);
 return <section className="panel" aria-labelledby="dq-title">
  <div className="sectiontitle"><div><h2 id="dq-title">Kiểm soát chất lượng dữ liệu</h2><p>Kiểm tra dữ liệu sản phẩm, SKU, tồn kho và lịch sử bán trực tiếp từ SQL Server. Không phải kết quả huấn luyện AI.</p></div><button type="button" onClick={()=>void refresh()} disabled={loading}>Làm mới</button></div>
  {loading&&<p role="status">Đang kiểm tra dữ liệu...</p>}
  {error&&<div className="error" role="alert">Không tải được báo cáo: {error}</div>}
  {data&&!loading&&<>
   <div className="kpis"><div className="kpi"><span>Sản phẩm</span><b>{data.totals.products}</b></div><div className="kpi"><span>SKU</span><b>{data.totals.skus}</b></div><div className="kpi"><span>Dòng lịch sử bán</span><b>{data.totals.salesRecords}</b></div><div className="kpi"><span>Vấn đề cần xem</span><b>{data.totals.issues}</b></div></div>
   <p className="muted">Nguồn: {data.source} • Thời điểm UTC: {new Date(data.generatedAtUtc).toLocaleString('vi-VN',{timeZone:'UTC'})}</p>
   <label>Độ nghiêm trọng <select value={filter} onChange={e=>setFilter(e.target.value)}><option value="all">Tất cả</option><option value="critical">Nghiêm trọng</option><option value="warning">Cảnh báo</option><option value="info">Thông tin</option></select></label>
   <div className="tablewrap"><table className="datatable"><thead><tr><th>Mức độ</th><th>Vấn đề</th><th>SKU / Sản phẩm</th><th>Chi tiết</th></tr></thead><tbody>{issues.map((x,i)=><tr key={x.code+x.sku+i}><td><span className="pill">{x.severity}</span></td><td>{x.code}</td><td>{x.sku}</td><td>{x.detail}</td></tr>)}</tbody></table></div>
   {issues.length===0&&<p className="empty">Không phát hiện vấn đề thuộc bộ quy tắc hiện tại. Điều này không bảo đảm dữ liệu hoàn toàn chính xác.</p>}
  </>}
 </section>;
}
