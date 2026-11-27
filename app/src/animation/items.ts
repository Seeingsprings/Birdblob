type PixelArt={rows:string[];colors:string[]};
const art=(rows:string[],colors:string[]):PixelArt=>({rows,colors:['',...colors]});
const gold=['#685646','#a37d4a','#d2ad60','#ead18b','#fff0c3'];
const silver=['#515966','#7b8795','#aeb9c5','#d3dce0','#f1eedc'];
/** Original, flat-color pixel clusters. 0 is transparent; indices select colors. */
export const itemArt:Record<string,PixelArt>={
 coin:art(['000111000','001444100','014333210','143434321','143453321','143232321','012333210','001222100','000111000'],gold),
 marble:art(['0011100','0144510','1454331','1433221','1322221','0122210','0011100'],['#405e69','#547d85','#83aaa8','#bed6c4','#e7e7d3']),
 cap:art(['001010100','014444410','143333321','134222431','143333321','012222210','001111100'],['#704e4c','#95615d','#b17c6f','#d3a08a','#efd5b0']),
 clip:art(['00011100','00145410','01400210','01401210','01414210','01414210','01414210','00142100','00011000'],silver),
 key:art(['0011100000','0144410000','1400341000','1400341110','0144433331','0011122421','0000001210','0000000100'],gold),
 button:art(['001111100','014444410','143333341','143131321','143333321','143131321','123333321','012222210','001111100'],['#5a556a','#79738f','#a59bb9','#d0bfd3','#eee0d8']),
 crystal:art(['000010000','000145000','001345100','011345210','143345321','143345321','123345221','012342210','001222100','000111000'],['#575d83','#8288ae','#b4b9d6','#d4d6e4','#f3e8dc']),
 star:art(['000010000','000145000','011345110','145444321','012343210','001333100','001313100','001101100'],gold),
 ring:art(['000111000','001454100','000141000','001333100','014000310','140000021','140000021','012000210','001222100','000111000'],gold),
 gem:art(['001111100','014454410','143343321','112232211','012332210','001332100','000121000','000010000'],['#3e6370','#59858b','#81b7aa','#b7d6bd','#e5e7cf']),
 fries:art(['0101010','0404040','0343430','0343430','0343430','0333330','0011100'],gold),
 grain:art(['0030004','0004000','3000030','0040000'],gold)
};
export function drawPixelItem(ctx:CanvasRenderingContext2D,kind:string,x:number,y:number,scale:number):boolean{
 const item=itemArt[kind];if(!item)return false;const s=Math.max(1,Math.round(scale)),left=Math.round(x-item.rows[0].length*s/2),top=Math.round(y-item.rows.length*s);
 item.rows.forEach((row,yy)=>[...row].forEach((value,xx)=>{if(value!=='0'){ctx.fillStyle=item.colors[Number(value)];ctx.fillRect(left+xx*s,top+yy*s,s,s)}}));return true;
}
