export type GreetingKind='morning'|'evening';
export type GreetingMarks=Partial<Record<GreetingKind,string>>;
const dayKey=(d:Date)=>`${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')}`;
export function greetingWindow(now:Date):{kind:GreetingKind;key:string}|undefined{
 if(!Number.isFinite(now.getTime()))return;
 const hour=now.getHours();if(hour>=7&&hour<12)return {kind:'morning',key:dayKey(now)};
 if(hour>=12&&hour<19)return;
 const start=new Date(now.getFullYear(),now.getMonth(),now.getDate()-(hour<7?1:0),12);
 return {kind:'evening',key:dayKey(start)};
}
export function greetingDue(marks:GreetingMarks,now:Date){
 const window=greetingWindow(now);if(!window)return;
 // Dates are high-water marks: moving the clock back does not replay past days.
 if(!marks[window.kind]||marks[window.kind]!<window.key)return window;
}
export function cleanGreetings(raw:unknown):GreetingMarks{
 const result:GreetingMarks={};if(!raw||typeof raw!=='object')return result;
 for(const kind of ['morning','evening'] as const){const value=(raw as GreetingMarks)[kind];if(typeof value==='string'&&/^\d{4}-\d{2}-\d{2}$/.test(value)){const date=new Date(value+'T12:00:00');if(Number.isFinite(date.getTime())&&dayKey(date)===value)result[kind]=value}}
 return result;
}
