export const BASE=import.meta.env.VITE_API_URL||'http://localhost:5000/api';
export const token=()=>localStorage.getItem('sts_token');
export async function api<T=any>(path:string, options:RequestInit={}):Promise<T>{
 const headers:Record<string,string>={...(options.body?{'Content-Type':'application/json'}:{}),...(token()?{Authorization:`Bearer ${token()}`}:{})};
 const res=await fetch(BASE+path,{...options,headers:{...headers,...options.headers},cache:'no-store'});
 if(!res.ok){const t=await res.text();let message=t;try{const j=JSON.parse(t);message=j.error||j.detail||j.title||t}catch{}throw new Error(`${res.status}: ${message}`)}
 if(res.status===204)return undefined as T;return await res.json() as T;
}
export function post<T=any>(path:string,data:unknown):Promise<T>{return api(path,{method:'POST',body:JSON.stringify(data)})}
export const money=(n:number)=>new Intl.NumberFormat('vi-VN',{style:'currency',currency:'VND',maximumFractionDigits:0}).format(n);
export type Variant={id:number,sku:string,label:string,price:number,available:number};
export type Product={id:number,name:string,slug:string,brand:string,description:string,imageUrl:string,category:string,variants:Variant[]};
export type CartItem={id:number,variantId:number,quantity:number,name:string,label:string,price:number,available:number,imageUrl:string};
