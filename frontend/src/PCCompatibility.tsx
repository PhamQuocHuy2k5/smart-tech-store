import React, {useState} from 'react';
import {evaluatePcCompatibility, type PcBuildInput, type CheckResult} from './pcCompatibility';
const defaults:PcBuildInput={cpuSocket:'AM5',boardSocket:'AM5',memoryType:'DDR5',boardMemoryType:'DDR5',boardFormFactor:'ATX',caseSupportedBoards:['ATX','Micro-ATX','Mini-ITX'],graphicsCardLengthMm:300,caseGpuClearanceMm:340,gpuRecommendedPsuW:750,powerSupplyW:850};
export default function PCCompatibility(){
 const [input,setInput]=useState<PcBuildInput>(defaults);
 const [result,setResult]=useState<ReturnType<typeof evaluatePcCompatibility>|null>(null);
 const update=<K extends keyof PcBuildInput>(field:K,value:PcBuildInput[K])=>{setInput(s=>({...s,[field]:value}));setResult(null)};
 const positiveNumber=(key:'graphicsCardLengthMm'|'caseGpuClearanceMm'|'gpuRecommendedPsuW'|'powerSupplyW',label:string)=><label>{label}<input type="number" min="1" max="3000" required value={input[key]} onChange={e=>update(key,Number(e.target.value))}/></label>;
 const checksLabel=(check:CheckResult)=>check.level==='pass'?'✓ Đạt':check.level==='fail'?'✕ Không tương thích':'! Cần kiểm tra';
 return <section className="shell spaced pc-compatibility"><div className="sectiontitle"><div><span className="eyebrow red">STS PC & DEVICE ADVISOR</span><h1>Kiểm tra tương thích linh kiện PC</h1><p>Công cụ quy tắc kỹ thuật có kiểm thử, không phải AI tạo cấu hình tự động. Điền thông số từ nhà sản xuất trước khi đánh giá.</p></div></div>
 <div className="panel"><form className="pc-check-form" onSubmit={e=>{e.preventDefault();setResult(evaluatePcCompatibility(input))}}>
 <label>Socket CPU<input aria-label="Socket CPU" required value={input.cpuSocket} onChange={e=>update('cpuSocket',e.target.value)} placeholder="Ví dụ: AM5"/></label>
 <label>Socket mainboard<input aria-label="Socket mainboard" required value={input.boardSocket} onChange={e=>update('boardSocket',e.target.value)} placeholder="Ví dụ: AM5"/></label>
 <label>RAM<select value={input.memoryType} onChange={e=>update('memoryType',e.target.value as PcBuildInput['memoryType'])}><option>DDR4</option><option>DDR5</option></select></label>
 <label>Mainboard hỗ trợ RAM<select value={input.boardMemoryType} onChange={e=>update('boardMemoryType',e.target.value as PcBuildInput['boardMemoryType'])}><option>DDR4</option><option>DDR5</option></select></label>
 <label>Kích thước mainboard<select value={input.boardFormFactor} onChange={e=>update('boardFormFactor',e.target.value as PcBuildInput['boardFormFactor'])}>{['ATX','Micro-ATX','Mini-ITX'].map(v=><option key={v}>{v}</option>)}</select></label>
 <fieldset><legend>Case hỗ trợ loại mainboard</legend>{['ATX','Micro-ATX','Mini-ITX'].map(v=><label className="pc-inline" key={v}><input type="checkbox" checked={input.caseSupportedBoards.includes(v)} onChange={e=>update('caseSupportedBoards',e.target.checked?[...input.caseSupportedBoards,v]:input.caseSupportedBoards.filter(x=>x!==v))}/>{v}</label>)}</fieldset>
 {positiveNumber('graphicsCardLengthMm','Chiều dài GPU (mm)')}{positiveNumber('caseGpuClearanceMm','Case cho phép GPU tối đa (mm)')}{positiveNumber('gpuRecommendedPsuW','PSU khuyến nghị theo hãng GPU (W)')}{positiveNumber('powerSupplyW','Công suất nguồn đã chọn (W)')}
 <div className="pc-form-actions"><button className="primary" type="submit">Kiểm tra cấu hình</button><button type="button" className="softbtn" onClick={()=>{setInput(defaults);setResult(null)}}>Đặt lại ví dụ minh họa</button></div>
 </form>{result&&<div className="pc-check-results" role="status" aria-live="polite"><h2>{result.compatible?'✓ Đạt 5 kiểm tra cơ bản':'Cần điều chỉnh / xác minh cấu hình'}</h2><p className="muted">Kiểm tra chỉ dựa trên thông số đã nhập, không bảo đảm tương thích toàn bộ PC.</p><div className="pc-check-list">{result.checks.map(c=><div className={'pc-check-item '+c.level} key={c.id}><b>{checksLabel(c)}</b><span>{c.message}</span></div>)}</div><h3>Giới hạn cần kiểm tra thêm</h3><ul>{result.caveats.map(c=><li key={c}>{c}</li>)}</ul></div>}</div></section>;
}
