import type {Language,Species,IntentionKey} from '../core/types';import type {NeedEvent} from '../core/needs';
// Food / closeness / exploration / rest; each row preserves the bird's voice.
const banks:Record<Language,Record<Species,Record<'needs'|'thanks'|'content',string[]>>>={
 'zh-CN':{
  crow:{needs:['嘎，想啄点好吃的。','聪明的鸟想被摸摸。','想找点亮亮的东西。','宝贝放好，想歇一下。'],thanks:['好吃，谢谢你！','嘿嘿，你真懂鸟。','谢谢！一起探险真不错。','嘎，谢谢你陪鸟歇着。'],content:['吃饱啦，鸟很满意。','嘿嘿，现在舒服了。','鸟的好奇心得到了满足。','歇好了，聪明的大脑又上线了。']},
  heron:{needs:['……想吃点东西。','可以……摸一下吗？','想看看那边的空气。','想缩着，歇一会儿。'],thanks:['……谢谢。好吃。','……暖暖的，谢谢。','看到了。谢谢你。','谢谢。这样很舒服。'],content:['……满足。','……舒服。','看完了。很好。','歇好了。继续站着。']},
  gull:{needs:['想吃点什么。薯条就很好。','本大鸟允许你摸摸。','该巡视一下薯条领地了。','巡逻暂停，想歇会儿。'],thanks:['谢啦！你很有眼光。','嗯哼，谢谢。手法不错。','谢啦，这趟巡逻很满意。','谢谢，休息也要有排面。'],content:['这顿不错。大鸟满意。','舒服，本大鸟批准了。','巡逻结束，一切尽在掌握。','歇够了，薯条大盗归队。']},
  dove:{needs:['想啄点谷粒，咕。','想挨着你，咕。','走走看看……咕。','想站着歇一下。'],thanks:['谢谢你，咕咕。','咕……谢谢，好舒服。','谢谢，刚才走得很开心。','谢谢你陪我慢慢来。'],content:['谷粒很好。咕。','咕咕，舒服。','走过了。这里很好。','歇好了，继续咕。']}
 },
 en:{
  crow:{needs:['Caw. A little snack?','Clever bird could use a scritch.','I feel like finding something shiny.','Treasures safe. Time for a little rest?'],thanks:['Delicious. Thanks!','Hehe. You understand bird.','Thanks for the little adventure!','Caw. Thanks for the quiet company.'],content:['Snack success. Happy bird.','Hehe. That feels nice.','Curiosity satisfied.','Rested. Clever brain back online.']},
  heron:{needs:['…A little snack sounds nice.','Could I have… a scritch?','I want to look at the air over there.','I could tuck in for a little rest.'],thanks:['…Thank you. Tasty.','…Warm. Thank you.','Saw it. Thank you.','Thank you. This feels nice.'],content:['…Satisfied.','…Comfortable.','Looked. Good.','Rested. Back to standing.']},
  gull:{needs:['A snack. Fries would do nicely.','This grand bird permits scritches.','Time to patrol the fry territory.','Patrol paused. A little rest?'],thanks:['Thanks! Excellent taste.','Ahem. Thanks. Nice technique.','Thanks. A most satisfactory patrol.','Thanks. Even bandits deserve a break.'],content:['Fine meal. Grand bird approves.','Comfortable. Officially approved.','Patrol complete. All under control.','Rested. Fry bandit reporting back.']},
  dove:{needs:['Some seeds sound nice. Coo.','I feel like being close. Coo.','A little walk and a look… coo.','I could stand and rest a while.'],thanks:['Thank you. Coo coo.','Coo… thanks. So nice.','Thanks. That was a lovely little walk.','Thanks for taking it slowly with me.'],content:['Seeds are good. Coo.','Coo coo. Comfortable.','Walked. Nice place.','Rested. Back to cooing.']}
 }
};
const keys:IntentionKey[]=['food','closeness','exploration','rest'];
export function needLines(language:Language,species:Species,event:NeedEvent){const [kind,key]=event.split('_') as ['needs'|'thanks'|'content',IntentionKey];const line=banks[language][species][kind]?.[keys.indexOf(key)];return line?[line]:[]}
