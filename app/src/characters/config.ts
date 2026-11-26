import type { BirdState, Species } from '../core/types';
export const characters:Record<Species,{name:string;speed:number;dayActive:boolean;idle:[BirdState,number][]}>={
  crow:{name:'小黑',speed:112,dayActive:true,idle:[['walk',25],['hop',18],['look_around',12],['preen',12],['blink',15],['call',5],['takeoff',5],['crouch_down',6],['sleep',2],['idle',8]]},
  heron:{name:'小夜',speed:35,dayActive:false,idle:[['stare',25],['blink',15],['neck_extend',15],['one_leg_stand',12],['walk',10],['hop',3],['takeoff',2],['crouch_down',8],['preen',5],['call',3],['sleep',4],['idle',11]]}
};
export const treasures=[
  {id:'coin',zh:'旧硬币',tw:'舊硬幣',en:'Old coin',color:'#d2ad60',note:'边缘有一点点磨损。'},
  {id:'marble',zh:'玻璃珠',tw:'玻璃珠',en:'Glass marble',color:'#83aaa8',note:'里面好像藏着一小片海。'},
  {id:'cap',zh:'瓶盖',tw:'瓶蓋',en:'Bottle cap',color:'#b17c6f',note:'这大概是一顶很小的帽子。'},
  {id:'clip',zh:'回形针',tw:'迴紋針',en:'Paper clip',color:'#9ca6b5',note:'弯弯绕绕，也是宝贝。'},
  {id:'key',zh:'小钥匙',tw:'小鑰匙',en:'Little key',color:'#c7ad70',note:'也许能打开一扇鸟知道的门。'},
  {id:'button',zh:'纽扣',tw:'鈕扣',en:'Button',color:'#9c96b0',note:'四个洞的月亮。'},
  {id:'crystal',zh:'水晶',tw:'水晶',en:'Crystal',color:'#b4b9d6',note:'很适合得意地展示。'},
  {id:'star',zh:'星星碎片',tw:'星星碎片',en:'Star fragment',color:'#dfc97c',note:'小黑坚信这是从天上捡来的。'}
] as const;
export const foods=[{id:'nut',zh:'坚果',tw:'堅果',en:'Nut',species:'crow'},{id:'berry',zh:'浆果',tw:'漿果',en:'Berry',species:'crow'},{id:'bug',zh:'小虫',tw:'小蟲',en:'Bug',species:'crow'},{id:'fish',zh:'小鱼',tw:'小魚',en:'Fish',species:'heron'},{id:'shrimp',zh:'小虾',tw:'小蝦',en:'Shrimp',species:'heron'}] as const;
