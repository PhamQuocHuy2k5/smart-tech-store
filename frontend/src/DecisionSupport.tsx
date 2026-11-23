import {useEffect,useState} from 'react';
import {api} from './api';

type Flag={number:string;rule:string;detail:string;createdAt:string};
type RiskOverview={periodDays:number;orderCount:number;cancelledOrders:number;cancellationRatePercent:number|null;warrantiesStarted:number;lowAvailableStockSkus:number;flags:Flag[];methodology:string};
type CopilotAnswer={mode:string;supported:boolean;intent:string;periodDays:number;answer:string;facts?:unknown};

export function CustomerRiskPanel(){
 const [data,setData]=useState<RiskOverview|null>(null);
 const [error,setError]=useState('');const [busy,setBusy]=useState(true);
 function reload(){setBusy(true);setError('');api<RiskOverview>('/admin/risk/overview').then(setData).catch(e=>{setError(e.message);setData(null)}).finally(()=>setBusy(false))}
 useEffect(reload,[]);
 return <div className="decision-support">
   <section className="panel"><div className="decision-heading"><div><h2>Customer & Risk Intelligence</h2><p className="muted">Giám sát theo quy tắc minh bạch từ đơn hàng và kho SQL Server — không phải mô hình dự đoán gian lận.</p></div><button className="softbtn" onClick={reload} disabled={busy}>Làm mới dữ liệu</button></div></section>
   {busy&&<div className="panel" role="status">Đang đọc dữ liệu nghiệp vụ…</div>}
   {error&&<div className="panel error" role="alert">{error}</div>}
   {data&&!busy&&<><div className="decision-kpis"><div className="panel"><small>Đơn trong 90 ngày</small><strong>{data.orderCount}</strong></div><div className="panel"><small>Đơn hủy</small><strong>{data.cancelledOrders}</strong><small>{data.cancellationRatePercent===null?'Chưa đủ dữ liệu':data.cancellationRatePercent+'%'}</small></div><div className="panel"><small>SKU khả dụng ≤ 5</small><strong>{data.lowAvailableStockSkus}</strong></div><div className="panel"><small>Bảo hành bắt đầu</small><strong>{data.warrantiesStarted}</strong></div></div>
    <section className="panel"><h3>Các tín hiệu cần nhân viên xem xét</h3><p className="muted">Tín hiệu không chứng minh khách hàng có hành vi bất thường hoặc gian lận.</p><div className="tablewrap"><table className="datatable"><thead><tr><th>Đơn hàng</th><th>Quy tắc</th><th>Diễn giải</th><th>Thời gian</th></tr></thead><tbody>{data.flags.map((f,i)=><tr key={f.number+'-'+f.rule+'-'+i}><td>{f.number}</td><td><span className="pill">{f.rule}</span></td><td>{f.detail}</td><td>{new Date(f.createdAt).toLocaleString('vi-VN')}</td></tr>)}</tbody></table></div>{data.flags.length===0&&<div className="empty">Không có tín hiệu khớp các quy tắc hiện tại.</div>}</section>
    <p className="muted">Phương pháp: {data.methodology}</p></>}
 </div>
}
const SUGGESTIONS=['Doanh thu 30 ngày gần đây?','Lợi nhuận gộp 30 ngày gần đây?','Tình hình tồn kho hiện tại?','Tổng hợp đơn hàng 30 ngày gần đây?'];
export function BusinessCopilotPanel(){
 const [question,setQuestion]=useState(SUGGESTIONS[0]);const [answer,setAnswer]=useState<CopilotAnswer|null>(null);
 const [error,setError]=useState('');const [busy,setBusy]=useState(false);
 async function ask(q:string){setQuestion(q);setBusy(true);setError('');setAnswer(null);try{setAnswer(await api<CopilotAnswer>('/admin/copilot/ask',{method:'POST',body:JSON.stringify({question:q})}))}catch(e){setError(e instanceof Error?e.message:String(e))}finally{setBusy(false)}}
 return <div className="decision-support"><section className="panel"><h2>STS Business Copilot • SQL-backed</h2><p className="muted">Trợ lý phân tích bằng câu hỏi có giới hạn. Dữ liệu lấy trực tiếp từ SQL Server, không sử dụng LLM và không tự cập nhật giá hoặc tồn kho.</p><div className="decision-prompts">{SUGGESTIONS.map(s=><button key={s} type="button" className="softbtn" disabled={busy} onClick={()=>ask(s)}>{s}</button>)}</div><form onSubmit={e=>{e.preventDefault();void ask(question)}} className="decision-form"><label htmlFor="copilot-query">Nhập câu hỏi về doanh thu, lợi nhuận, tồn kho hoặc đơn hàng</label><div><input id="copilot-query" value={question} maxLength={300} required minLength={3} onChange={e=>setQuestion(e.target.value)} placeholder="Ví dụ: Doanh thu tháng qua?"/><button type="submit" className="primary" disabled={busy}>{busy?'Đang truy vấn…':'Phân tích dữ liệu'}</button></div></form></section>{error&&<div className="panel error" role="alert">{error}</div>}{answer&&<section className="panel" aria-live="polite"><h3>{answer.supported?'Kết quả từ cơ sở dữ liệu':'Câu hỏi chưa hỗ trợ'}</h3><p>{answer.answer}</p><small className="muted">Chế độ: {answer.mode}; kỳ báo cáo: {answer.periodDays} ngày. Doanh thu tính từ đơn Completed theo ngày tạo đơn; không phải ngày thanh toán.</small></section>}{!answer&&<div className="panel"><p className="muted">Chọn một câu hỏi phía trên để truy vấn dữ liệu; chưa có câu trả lời được tạo sẵn.</p></div>}</div>
}
