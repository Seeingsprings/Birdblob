import type { BirdState, Language, Species } from '../core/types';
export const speciesList:Species[]=['crow','heron','gull','dove'];
type Localized=[string,string,string];
type Character={name:Localized;zh:string;tw:string;en:string;role:Localized;intro:Localized;image:string;speed:number;dayActive:boolean;hopStep:number;hopLift:number;flySpeed:number;flyTime:number;idle:[BirdState,number][]};
export const characters:Record<Species,Character>={
  crow:{name:['小黑','小黑','Inky'],zh:'乌鸦',tw:'烏鴉',en:'Crow',role:['亮晶晶鉴赏家','亮晶晶鑑賞家','shiny connoisseur'],intro:['太阳一定是它收集到的最亮晶晶的宝物吧。','太陽一定是牠收集到的最亮晶晶的寶物吧。','The sun must be the shiniest treasure Inky ever found.'],image:'crow',speed:112,hopStep:60,hopLift:22,flySpeed:250,flyTime:2.4,dayActive:true,idle:[['walk',25],['hop',18],['look_around',12],['preen',12],['blink',15],['call',5],['takeoff',5],['crouch_down',6],['sleep',2],['idle',8]]},
  heron:{name:['夜师傅','夜師傅','Master Heron'],zh:'夜鹭',tw:'夜鷺',en:'Night heron',role:['资深站立艺术家','資深站立藝術家','standing artist'],intro:['等等你是……','等等你是……','Wait, are you…'],image:'night-heron-rest',speed:35,hopStep:28,hopLift:12,flySpeed:170,flyTime:3.2,dayActive:false,idle:[['stare',25],['blink',15],['neck_extend',15],['one_leg_stand',12],['walk',10],['hop',3],['takeoff',2],['crouch_down',8],['preen',5],['call',3],['sleep',4],['idle',11]]},
  gull:{name:['小鸥','小鷗','Little Gull'],zh:'海鸥',tw:'海鷗',en:'Gull',role:['薯条大盗','薯條大盜','fry bandit'],intro:['去码头整点薯条','去碼頭整點薯條','Let’s go get fries at the pier.'],image:'gull',speed:100,hopStep:48,hopLift:18,flySpeed:260,flyTime:2.4,dayActive:true,idle:[['walk',30],['hop',10],['look_around',18],['preen',8],['blink',12],['call',5],['takeoff',6],['crouch_down',5],['sleep',2],['idle',10]]},
  dove:{name:['咕咕咕','咕咕咕','Coo Coo Coo'],zh:'珠颈斑鸠',tw:'珠頸斑鳩',en:'Spotted dove',role:['咕咕复读机','咕咕複讀機','coo echo'],intro:['「咕、咕、咕——」最后一声拖得老长，像是舍不得把话说完。','「咕、咕、咕——」最後一聲拖得老長，像是捨不得把話說完。','Coo, coo, cooo… The last note lingers, as if there’s just a little more to say.'],image:'dove',speed:42,hopStep:26,hopLift:10,flySpeed:190,flyTime:3,dayActive:true,idle:[['walk',28],['hop',4],['look_around',10],['preen',10],['blink',14],['call',14],['takeoff',3],['crouch_down',7],['sleep',4],['idle',16]]}
};
export const defaultName=(species:Species,language:Language)=>characters[species].name[language==='zh-TW'?1:language==='en'?2:0];
export const defaultNicknames=Object.fromEntries(speciesList.map(s=>[s,defaultName(s,'zh-CN')])) as Record<Species,string>;
export const treasures=[
  {id:'coin',zh:'旧硬币',tw:'舊硬幣',en:'Old coin',color:'#d2ad60',note:'边缘有一点点磨损。',noteTw:'邊緣有一點點磨損。',noteEn:'A little worn around the edge.'},
  {id:'marble',zh:'玻璃珠',tw:'玻璃珠',en:'Glass marble',color:'#83aaa8',note:'里面好像藏着一小片海。',noteTw:'裡面好像藏著一小片海。',noteEn:'A tiny piece of sea seems to live inside.'},
  {id:'cap',zh:'瓶盖',tw:'瓶蓋',en:'Bottle cap',color:'#b17c6f',note:'这大概是一顶很小的帽子。',noteTw:'這大概是一頂很小的帽子。',noteEn:'Perhaps a very small hat.'},
  {id:'clip',zh:'回形针',tw:'迴紋針',en:'Paper clip',color:'#9ca6b5',note:'弯弯绕绕，也是宝贝。',noteTw:'彎彎繞繞，也是寶貝。',noteEn:'Bent and twisty. Still a treasure.'},
  {id:'key',zh:'小钥匙',tw:'小鑰匙',en:'Little key',color:'#c7ad70',note:'也许能打开一扇鸟知道的门。',noteTw:'也許能打開一扇鳥知道的門。',noteEn:'Maybe it opens a door only birds know.'},
  {id:'button',zh:'纽扣',tw:'鈕扣',en:'Button',color:'#9c96b0',note:'四个洞的月亮。',noteTw:'四個洞的月亮。',noteEn:'A moon with four holes.'},
  {id:'crystal',zh:'水晶',tw:'水晶',en:'Crystal',color:'#b4b9d6',note:'很适合得意地展示。',noteTw:'很適合得意地展示。',noteEn:'Perfect for a very proud presentation.'},
  {id:'star',zh:'星星碎片',tw:'星星碎片',en:'Star fragment',color:'#dfc97c',note:'小黑坚信这是从天上捡来的。',noteTw:'小黑堅信這是從天上撿來的。',noteEn:'Crow insists this fell from the sky.'},
  {id:'ring',zh:'戒指',tw:'戒指',en:'Ring',color:'#cdb070',note:'大小刚好，适合套住一束阳光。',noteTw:'大小剛好，適合套住一束陽光。',noteEn:'Just the right size to hold a little sunshine.'},
  {id:'gem',zh:'宝石',tw:'寶石',en:'Gem',color:'#81b7aa',note:'转一转，每一面都值得嘎一下。',noteTw:'轉一轉，每一面都值得嘎一下。',noteEn:'Every facet deserves a little caw.'},
  {id:'crescent-shell',zh:'月牙贝壳',tw:'月牙貝殼',en:'Crescent shell',color:'#dbb6a4',note:'把耳朵贴近，能听见小黑在旁边嘎。',noteTw:'把耳朵貼近，能聽見小黑在旁邊嘎。',noteEn:'Hold it to your ear and hear the crow beside you caw.'},
  {id:'little-bell',zh:'小铜铃',tw:'小銅鈴',en:'Little brass bell',color:'#c89555',note:'走两步就叮一声，完全不适合偷偷捡。',noteTw:'走兩步就叮一聲，完全不適合偷偷撿。',noteEn:'It jingles every two steps. A terrible thing to steal quietly.'},
  {id:'green-barrette',zh:'绿发夹',tw:'綠髮夾',en:'Green barrette',color:'#7b9e70',note:'小黑认真试过了，羽毛夹不住。',noteTw:'小黑認真試過了，羽毛夾不住。',noteEn:'The crow tried. It won’t hold feathers.'},
  {id:'flower-pin',zh:'花形徽章',tw:'花形徽章',en:'Flower pin',color:'#cc908f',note:'没有香味，倒是很会反光。',noteTw:'沒有香味，倒是很會反光。',noteEn:'No fragrance, but spectacular in the light.'},
  {id:'candy-foil',zh:'亮面糖纸',tw:'亮面糖紙',en:'Shiny wrapper',color:'#9d95c5',note:'糖不见了，最要紧的亮闪闪还在。',noteTw:'糖不見了，最要緊的亮閃閃還在。',noteEn:'The candy is gone. The shiny part is what matters.'},
  {id:'silver-spoon',zh:'小银勺',tw:'小銀匙',en:'Tiny silver spoon',color:'#afb8c5',note:'里面住着一只颠倒的小黑。',noteTw:'裡面住著一隻顛倒的小黑。',noteEn:'An upside-down crow lives in the bowl.'}
] as const;
export const foods=[
 {id:'nut',zh:'坚果',tw:'堅果',en:'Nut',species:'crow',edibleBy:['crow']},
 {id:'berry',zh:'浆果',tw:'漿果',en:'Berry',species:'crow',edibleBy:['crow']},
 {id:'bug',zh:'小虫',tw:'小蟲',en:'Bug',species:'crow',edibleBy:['crow']},
 {id:'fish',zh:'小鱼',tw:'小魚',en:'Fish',species:'heron',edibleBy:['heron','gull']},
 {id:'shrimp',zh:'小虾',tw:'小蝦',en:'Shrimp',species:'heron',edibleBy:['heron','gull']},
 {id:'fries',zh:'薯条',tw:'薯條',en:'Fries',species:'gull',edibleBy:['gull','crow']},
 {id:'grain',zh:'谷粒',tw:'穀粒',en:'Grain',species:'dove',edibleBy:['dove']}
] as const;
export const canEat=(species:Species,kind:string)=>foods.some(f=>f.id===kind&&(f.edibleBy as readonly Species[]).includes(species));
