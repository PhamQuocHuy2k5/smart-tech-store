/** Deterministic engineering checks. Not an ML model and not a guarantee of full compatibility. */
export type PcBuildInput = {
 cpuSocket: string;
 boardSocket: string;
 memoryType: 'DDR4'|'DDR5';
 boardMemoryType: 'DDR4'|'DDR5';
 boardFormFactor: 'ATX'|'Micro-ATX'|'Mini-ITX';
 caseSupportedBoards: string[];
 graphicsCardLengthMm: number;
 caseGpuClearanceMm: number;
 gpuRecommendedPsuW: number;
 powerSupplyW: number;
};
export type CheckResult = { id: string; level: 'pass'|'fail'|'needs_review'; message: string };
export type PcEvaluation = { compatible: boolean; checks: CheckResult[]; caveats: string[] };
const text = (v:string) => v.trim().toUpperCase().replace(/\s+/g,'');
export function evaluatePcCompatibility(input:PcBuildInput):PcEvaluation {
 const checks:CheckResult[]=[];
 const add=(id:string,level:CheckResult['level'],message:string)=>checks.push({id,level,message});
 if(!text(input.cpuSocket)||!text(input.boardSocket))add('socket','needs_review','Thiếu thông tin socket CPU hoặc mainboard.');
 else add('socket',text(input.cpuSocket)===text(input.boardSocket)?'pass':'fail',text(input.cpuSocket)===text(input.boardSocket)?'Socket CPU và mainboard trùng khớp.':'Socket CPU và mainboard khác nhau — không tương thích.');
 add('ram', input.memoryType===input.boardMemoryType?'pass':'fail',input.memoryType===input.boardMemoryType?'Chuẩn DDR của RAM phù hợp với mainboard.':'Chuẩn DDR của RAM không phù hợp với mainboard.');
 add('case',input.caseSupportedBoards.includes(input.boardFormFactor)?'pass':'fail',input.caseSupportedBoards.includes(input.boardFormFactor)?'Case hỗ trợ kích thước mainboard.':'Case không hỗ trợ kích thước mainboard.');
 const lengths=[input.graphicsCardLengthMm,input.caseGpuClearanceMm];
 if(lengths.some(x=>!Number.isFinite(x)||x<=0))add('gpu','needs_review','Cần nhập chiều dài GPU và khoảng trống case lớn hơn 0.');
 else add('gpu',input.graphicsCardLengthMm<=input.caseGpuClearanceMm?'pass':'fail',input.graphicsCardLengthMm<=input.caseGpuClearanceMm?'Chiều dài GPU nằm trong giới hạn case.':'GPU dài hơn không gian hỗ trợ của case.');
 const watts=[input.gpuRecommendedPsuW,input.powerSupplyW];
 if(watts.some(x=>!Number.isFinite(x)||x<=0))add('psu','needs_review','Cần nhập công suất nguồn và mức PSU khuyến nghị hợp lệ.');
 else add('psu',input.powerSupplyW>=input.gpuRecommendedPsuW?'pass':'fail',input.powerSupplyW>=input.gpuRecommendedPsuW?'PSU đáp ứng mức công suất khuyến nghị đã nhập.':'PSU thấp hơn mức công suất khuyến nghị đã nhập.');
 return {compatible:checks.every(c=>c.level==='pass'),checks,caveats:[
 'Cần đối chiếu mã CPU/mainboard cụ thể với BIOS và danh sách CPU hỗ trợ của hãng.',
 'Cần kiểm tra đầu cấp nguồn GPU, công suất hệ thống thực tế, chiều cao tản nhiệt, chiều dài PSU, khe RAM/M.2 và số lượng cổng.',
 'Thông số trong biểu mẫu do người dùng nhập; đây là kiểm tra quy tắc kỹ thuật, không phải AI học máy và không tự kết luận sản phẩm trong kho tương thích.'
 ]};
}
