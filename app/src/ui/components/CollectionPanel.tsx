import {useEffect,useRef,useState} from 'react';
import type {Bird,Language,Treasure} from '../../core/types';
import {treasures} from '../../characters/config';
import {moveTreasure} from '../../core/collection';
import {showcasePose} from '../../core/showcase';
import {SpriteRenderer,drawItem} from '../../animation/renderer';
import {ItemIcon} from './ItemIcon';

const notes={
 'zh-TW':['邊緣有一點點磨損。','裡面好像藏著一小片海。','這大概是一頂很小的帽子。','彎彎繞繞，也是寶貝。','也許能打開一扇鳥知道的門。','四個洞的月亮。','很適合得意地展示。','小黑堅信這是從天上撿來的。'],
 en:['A little worn around the edge.','A tiny piece of sea seems to live inside.','Perhaps a very small hat.','Bent and twisty. Still a treasure.','Maybe it opens a door only birds know.','A moon with four holes.','Perfect for a very proud presentation.','Crow insists this fell from the sky.']
};
type Props={collection:Treasure[];order:string[];language:Language;renderer:SpriteRenderer;crow?:Bird;onOrder:(order:string[])=>void;onPreview:()=>void};
export function CollectionPanel({collection,order,language,renderer,crow,onOrder,onPreview}:Props){
 const label=(cn:string,tw:string,en:string)=>language==='en'?en:language==='zh-TW'?tw:cn;
 const name=(item:typeof treasures[number])=>language==='en'?item.en:language==='zh-TW'?item.tw:item.zh;
 const [selected,setSelected]=useState<string|undefined>(()=>collection[0]?.kind),[play,setPlay]=useState(0);
 const canvas=useRef<HTMLCanvasElement>(null),preview=useRef<HTMLDivElement>(null),dragged=useRef<string|null>(null);
 const found=collection.find(t=>t.kind===selected),item=treasures.find(t=>t.id===selected),index=selected?order.indexOf(selected):-1;
 useEffect(()=>{
  const c=canvas.current;if(!c)return;let frame=0,start=0;
  const loop=(now:number)=>{
   if(!start)start=now;const seconds=(now-start)/1000,ratio=window.devicePixelRatio||1;
   if(c.width!==Math.round(320*ratio)||c.height!==Math.round(200*ratio)){c.width=Math.round(320*ratio);c.height=Math.round(200*ratio)}
   const ctx=c.getContext('2d')!;ctx.setTransform(ratio,0,0,ratio,0,0);ctx.clearRect(0,0,320,200);ctx.imageSmoothingEnabled=false;
   ctx.fillStyle='#c6cfb7';ctx.fillRect(12,184,296,3);
   if(crow&&renderer.manifest){
    const pose=showcasePose(crow,seconds,!!play&&!!found);renderer.drawBird(ctx,pose,2);
    if(found){const carrying=['pickup_item','carry_item','showoff'].includes(pose.state);drawItem(ctx,found.kind,carrying?pose.x+50:252,carrying?116:180,carrying?2:3,seconds)}
   }else if(found)drawItem(ctx,found.kind,160,162,5,seconds);
   frame=requestAnimationFrame(loop);
  };frame=requestAnimationFrame(loop);return()=>cancelAnimationFrame(frame);
 },[renderer,crow?.id,selected,play,!!found]);
 const choose=(kind:string)=>{setSelected(kind);if(crow){setPlay(v=>v+1);onPreview()}requestAnimationFrame(()=>preview.current?.scrollIntoView({block:'nearest',behavior:'smooth'}))};
 const move=(direction:number)=>{if(!selected||!found)return;const target=order[index+direction];if(target)onOrder(moveTreasure(order,selected,target))};
 return <div className="collection-panel">
  <div className="collection-heading"><p>{label('小黑的了不起收藏','小黑的了不起收藏','A very important collection')}</p><span>{collection.length} / 8</span></div>
  <p className="fine-print collection-help">{label('点击宝物给小黑看看。拖动调整位置，也可用下方按钮或 Alt + 左右方向键。','點擊寶物給小黑看看。拖動調整位置，也可用下方按鈕或 Alt + 左右方向鍵。','Choose a treasure for crow. Drag to arrange, or use the buttons or Alt + Left/Right.')}</p>
  <div className="treasure-grid" aria-label={label('收藏展示架','收藏展示架','Treasure shelf')}>
   {order.map(kind=>{const treasure=treasures.find(t=>t.id===kind)!;const owned=collection.find(t=>t.kind===kind);return <button type="button" key={kind} className={`treasure ${owned?'found':''} ${selected===kind?'selected':''}`} aria-pressed={selected===kind} aria-label={owned?name(treasure):label('未发现的宝物','未發現的寶物','Undiscovered treasure')} draggable={!!owned}
    onClick={()=>{if(owned)choose(kind)}}
    onDragStart={e=>{if(!owned){e.preventDefault();return}dragged.current=kind;e.dataTransfer.effectAllowed='move';e.dataTransfer.setData('text/plain',kind)}}
    onDragEnd={()=>{dragged.current=null}}
    onDragOver={e=>{if(dragged.current)e.preventDefault()}}
    onDrop={e=>{e.preventDefault();const from=dragged.current;dragged.current=null;if(from&&collection.some(t=>t.kind===from))onOrder(moveTreasure(order,from,kind))}}
    onKeyDown={e=>{if(e.altKey&&owned&&['ArrowLeft','ArrowRight'].includes(e.key)){e.preventDefault();setSelected(kind);const target=order[order.indexOf(kind)+(e.key==='ArrowLeft'?-1:1)];if(target)onOrder(moveTreasure(order,kind,target))}}}>
    <ItemIcon kind={owned?kind:'unknown'}/><strong>{owned?name(treasure):'???'}</strong><span>{owned?'× '+owned.count:label('还没遇见','還沒遇見','Not found yet')}</span>
   </button>})}
  </div>
  {found&&item?<section className="treasure-detail" aria-label={label('宝物详情','寶物詳情','Treasure details')}>
   <h3>{name(item)} <small>× {found.count}</small></h3>
   <p>{language==='zh-CN'?item.note:notes[language][treasures.findIndex(t=>t.id===item.id)]}</p>
   <p className="fine-print">{label('第一次发现：','第一次發現：','First found: ')}{new Date(found.discoveredAt).toLocaleDateString(language)}</p>
   <div className="collection-actions"><button type="button" disabled={index<=0} onClick={()=>move(-1)}>{label('向前移动','向前移動','Move earlier')}</button><button type="button" disabled={index>=order.length-1} onClick={()=>move(1)}>{label('向后移动','向後移動','Move later')}</button></div>
  </section>:<p className="fine-print">{label('放一件亮晶晶，或等小黑带回一次小发现。','放一件亮晶晶，或等小黑帶回一次小發現。','Drop a shiny, or wait for crow to discover one.')}</p>}
  <div className="collection-preview" ref={preview}><canvas ref={canvas} width="320" height="200" aria-label={label('独立宝物展示预览','獨立寶物展示預覽','Treasure presentation preview')}/>
   <p aria-live="polite">{!crow?label('添加一只乌鸦，就能请它来欣赏宝物。','新增一隻烏鴉，就能請牠來欣賞寶物。','Add a crow to invite a shiny expert.'):found?label('「看看我的宝贝！」','「看看我的寶貝！」','“Look at my treasure!”'):label('小黑正在等一件闪闪的宝物。','小黑正在等一件閃閃的寶物。','Crow is waiting for something shiny.')}</p>
   <button type="button" className="pixel-button" disabled={!crow||!found} onClick={()=>{setPlay(v=>v+1);onPreview()}}>{label('再给小黑看看','再給小黑看看','Show crow again')}</button>
  </div>
 </div>;
}
