import type {Language,Species} from '../core/types';
export const greetingLines:Record<Language,Record<Species,{morning:string[];evening:string[]}>>={
 'zh-CN':{
  crow:{morning:['早安！今天捡点什么？'],evening:['晚安，宝贝也要休息。']},
  heron:{morning:['早……我准备睡了。'],evening:['晚上好。轮到我站岗了。']},
  gull:{morning:['早安！早餐薯条呢？'],evening:['晚安，梦里也有薯条。']},
  dove:{morning:['早安，咕咕咕——'],evening:['晚安。明天继续咕。']}
 },
 'zh-TW':{
  crow:{morning:['早安！今天撿點什麼？'],evening:['晚安，寶貝也要休息。']},
  heron:{morning:['早……我準備睡了。'],evening:['晚上好。輪到我站崗了。']},
  gull:{morning:['早安！早餐薯條呢？'],evening:['晚安，夢裡也有薯條。']},
  dove:{morning:['早安，咕咕咕——'],evening:['晚安。明天繼續咕。']}
 },
 en:{
  crow:{morning:['Morning! What shall I collect today?'],evening:['Good night. My treasures need rest too.']},
  heron:{morning:['Morning… I might have a nap.'],evening:['Good evening. My watch begins.']},
  gull:{morning:['Morning! Where are the breakfast fries?'],evening:['Good night. Dreaming of fries.']},
  dove:{morning:['Morning. Coo coo coooo—'],evening:['Good night. More cooing tomorrow.']}
 }
};
