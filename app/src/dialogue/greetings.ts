import type {Language,Species} from '../core/types';
export const greetingLines:Record<Language,Record<Species,Record<'morning'|'midday'|'evening',string[]>>>= {
 'zh-CN':{
  crow:{morning:['早安！今天捡点什么？','早上好！窗边亮起来啦。'],midday:['中午好！正好晒晒我的宝贝。','吃饭了吗？亮晶晶的东西可不能当午饭。'],evening:['晚安，宝贝也要休息。','晚上好。宝贝数过了，一件没少。']},
  heron:{morning:['早……我准备睡了。','早上好。我先站一会儿。'],midday:['中午好。太阳站得比我还高。','吃饭了吗？我刚想到小鱼。'],evening:['晚上好。轮到我站岗了。','晚上好……你也还醒着。']},
  gull:{morning:['早安！早餐薯条呢？','早上好！码头开门了吗？'],midday:['中午好！今天的风里有薯条味。','吃饭了吗？我可以帮你看看薯条。'],evening:['晚安，梦里也有薯条。','晚上好！最后再巡一圈。']},
  dove:{morning:['早安，咕咕咕——','早上好。第一声咕送给你。'],midday:['中午好，咕。太阳暖暖的。','吃饭了吗？咕，我数到第三粒了。'],evening:['晚安。明天继续咕。','晚上好。今天轻轻咕。']}
 },
 'zh-TW':{
  crow:{morning:['早安！今天撿點什麼？','早上好！窗邊亮起來啦。'],midday:['中午好！正好曬曬我的寶貝。','吃飯了嗎？亮晶晶的東西可不能當午飯。'],evening:['晚安，寶貝也要休息。','晚上好。寶貝數過了，一件沒少。']},
  heron:{morning:['早……我準備睡了。','早上好。我先站一會兒。'],midday:['中午好。太陽站得比我還高。','吃飯了嗎？我剛想到小魚。'],evening:['晚上好。輪到我站崗了。','晚上好……你也還醒著。']},
  gull:{morning:['早安！早餐薯條呢？','早上好！碼頭開門了嗎？'],midday:['中午好！今天的風裡有薯條味。','吃飯了嗎？我可以幫你看看薯條。'],evening:['晚安，夢裡也有薯條。','晚上好！最後再巡一圈。']},
  dove:{morning:['早安，咕咕咕——','早上好。第一聲咕送給你。'],midday:['中午好，咕。太陽暖暖的。','吃飯了嗎？咕，我數到第三粒了。'],evening:['晚安。明天繼續咕。','晚上好。今天輕輕咕。']}
 },
 en:{
  crow:{morning:['Morning! What shall I collect today?','Good morning! The window is getting bright.'],midday:['Good afternoon! A fine time to air out my shinies.','Had lunch yet? Shinies don’t count as a meal.'],evening:['Good night. My treasures need rest too.','Good evening. I counted the shinies. All present!']},
  heron:{morning:['Morning… I might have a nap.','Good morning. I think I’ll stand a while.'],midday:['Good afternoon. The sun stands even taller than I do.','Had lunch? I was just thinking about fish.'],evening:['Good evening. My watch begins.','Good evening… You’re still up too.']},
  gull:{morning:['Morning! Where are the breakfast fries?','Good morning! Is the pier open yet?'],midday:['Good afternoon! The wind smells like fries.','Had lunch yet? I can check on your fries.'],evening:['Good night. Dreaming of fries.','Good evening! One last patrol.']},
  dove:{morning:['Morning. Coo coo coooo—','Good morning. The first coo is for you.'],midday:['Good afternoon, coo. The sun feels warm.','Had lunch yet? Coo. I’m on my third grain.'],evening:['Good night. More cooing tomorrow.','Good evening. Just a soft coo today.']}
 }
};
