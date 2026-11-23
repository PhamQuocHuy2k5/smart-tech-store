import {useEffect, useState} from 'react';
import {post, money} from './api';

type Stock={id:number;sku:string;product:string;available:number};
type Preview={variant_id:number;lead_time_days:number;safety_days:number;demand_during_lead:number;demand_through_safety:number;safety_stock_units:number;inventory_position:number;unconstrained_qty:number;suggested_qty:number;budget_limited:boolean;unmet_target_units:number;purchase_cost:number;assumptions:string[];approved:boolean};

/** This panel never creates a PO; admins must approve through a separate workflow. */
export default function ReplenishmentPreview({stock}:{stock:Stock[]}){
  const [sku,setSku]=useState(0);
  const [form,setForm]=useState({leadTimeDays:7,safetyDays:7,incomingBeforeLead:0,packSize:1,minOrderQty:0,budget:0});
  const [result,setResult]=useState<Preview|null>(null);
  const [error,setError]=useState('');
  const [loading,setLoading]=useState(false);
  useEffect(()=>{if(!sku&&stock.length)setSku(stock[0].id)},[stock,sku]);
  const fields:[keyof typeof form,string][]=[
    ['leadTimeDays','Thời gian nhập hàng (ngày)'],
    ['safetyDays','Số ngày dự trữ an toàn'],
    ['incomingBeforeLead','Hàng chắc chắn về trước hạn (chiếc)'],
    ['packSize','Bội số đóng gói (chiếc)'],
    ['minOrderQty','Số lượng đặt tối thiểu'],
    ['budget','Ngân sách tối đa (VND; 0 = không giới hạn)'],
  ];
  async function submit(e:React.FormEvent){
    e.preventDefault();setError('');setResult(null);setLoading(true);
    try {setResult(await post(`/admin/replenishment/preview/${sku}`,{...form,budget:form.budget===0?null:form.budget}));}
    catch(e:any){setError(e.message || 'Không thể tạo đề xuất');}
    finally{setLoading(false);}
  }
  return <div className="panel">
    <h3>Đề xuất nhập kho theo dự báo đã lưu</h3>
    <p className="muted">Đọc kết quả AI và tồn kho từ SQL Server. Chỉ tính phương án tham khảo; không tự nhập kho hoặc tạo đơn mua.</p>
    {!stock.length?<div className="empty">Chưa có SKU để phân tích.</div>:<form className="productform" onSubmit={submit}>
      <label>SKU<select value={sku} onChange={e=>{setSku(Number(e.target.value));setResult(null)}}>{stock.map(s=><option value={s.id} key={s.id}>{s.sku} — {s.product} (khả dụng {s.available})</option>)}</select></label>
      {fields.map(([key,title])=><label key={key}>{title}<input type="number" min={key==='packSize'||key==='leadTimeDays'?1:0} step="1" required value={form[key]} onChange={e=>setForm({...form,[key]:Number(e.target.value)})}/></label>)}
      <button className="primary" disabled={loading||!sku}>{loading?'Đang tính…':'Tính phương án nhập hàng'}</button>
    </form>}
    {error&&<p className="error" role="alert">{error}</p>}
    {result&&<><div className="kpis">
       <div className="kpi"><span>Nhu cầu trong thời gian nhập</span><div className="kpirow"><b>{result.demand_during_lead}</b></div></div>
       <div className="kpi"><span>Nhu cầu gồm dự trữ</span><div className="kpirow"><b>{result.demand_through_safety}</b></div></div>
       <div className="kpi"><span>Gợi ý nhập thêm</span><div className="kpirow"><b>{result.suggested_qty}</b></div></div>
       <div className="kpi"><span>Chi phí dự kiến</span><div className="kpirow"><b>{money(result.purchase_cost)}</b></div></div>
    </div>
    <p><b>Tồn cộng hàng đang về:</b> {result.inventory_position} chiếc. <b>Tồn an toàn:</b> {result.safety_stock_units} chiếc.</p>
    {result.budget_limited&&<p className="warning">Ngân sách không đáp ứng toàn bộ lượng nhập mong muốn; còn thiếu mục tiêu {result.unmet_target_units} chiếc.</p>}
    <p className="muted">Các giả định: {result.assumptions.join(' ')}</p>
    <p><b>Trạng thái:</b> Chưa phê duyệt. Kết quả này chỉ là bản xem trước.</p>
    </>}
  </div>;
}
