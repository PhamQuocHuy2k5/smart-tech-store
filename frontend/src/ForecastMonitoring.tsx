import {useEffect,useState} from 'react';
import {api} from './api';

type Score={mae:number;rmse:number;wape:number|null;bias_units:number;bias_percent:number|null};
type Series={variant_id:number;model_version:string;first_week:string;last_week:string;observations:number;metrics:Score;baseline_metrics:Score|null;alerts:string[];review_required:boolean};
type Monitoring={series:Series[];series_count?:number;message?:string;methodology?:string};
const fmt=(n:number|null,suffix='')=>n===null?'Không xác định':`${n.toLocaleString('vi-VN',{maximumFractionDigits:2})}${suffix}`;
export default function ForecastMonitoring(){
 const[data,setData]=useState<Monitoring|null>(null);
 const[error,setError]=useState('');const[loading,setLoading]=useState(true);
 function load(){setLoading(true);setError('');api<Monitoring>('/admin/forecast/monitor').then(setData).catch(e=>setError(String(e.message||e))).finally(()=>setLoading(false));}
 useEffect(()=>{load()},[]);
 return <div className="panel"><div className="forecast-header"><div><h3>Giám sát dự báo sau triển khai</h3><p className="muted">Đối chiếu dự báo lưu trước kỳ với số bán quan sát được từ SQL Server; loại kỳ hết hàng.</p></div><button className="softbtn" onClick={load} disabled={loading}>Cập nhật</button></div>
 {loading&&<p role="status">Đang kiểm tra các tuần dự báo đã kết thúc...</p>}
 {error&&<p className="error" role="alert">Không tải được báo cáo: {error}</p>}
 {!loading&&!error&&data&&(!data.series||data.series.length===0)&&<p className="empty">{data.message||'Chưa có kỳ dự báo đủ dữ liệu để đối soát. Không tự điền giá trị 0 vào tuần thiếu dữ liệu.'}</p>}
 {!loading&&!error&&data&&data.series.length>0&&<div className="tablewrap"><table className="datatable"><thead><tr><th>SKU ID / Model run</th><th>Số tuần</th><th>MAE</th><th>RMSE</th><th>WAPE</th><th>Bias</th><th>Đánh giá</th></tr></thead><tbody>{data.series.map(s=><tr key={`${s.model_version}-${s.variant_id}`}><td><b>{s.variant_id}</b><small>{s.model_version}</small><small>{s.first_week} → {s.last_week}</small></td><td>{s.observations}</td><td>{fmt(s.metrics.mae)}</td><td>{fmt(s.metrics.rmse)}</td><td>{fmt(s.metrics.wape,'%')}</td><td>{fmt(s.metrics.bias_percent,'%')}</td><td>{s.alerts.length?<span className="warning" title={s.alerts.join(', ')}>Cần kiểm tra: {s.alerts.join(', ')}</span>:<span className="instock">Đạt ngưỡng theo dõi</span>}</td></tr>)}</tbody></table></div>}
 <p className="muted">Ngưỡng cảnh báo mang tính kiểm tra vận hành, không chứng minh mô hình bị data drift. WAPE không xác định khi doanh số thực tế tổng bằng 0.</p></div>;
}
