import type {Language,Species} from '../core/types';import type {CareKind} from '../core/careReminders';
export const careLines:Record<Language,Record<Species,Record<CareKind,string[]>>>={
  "zh-CN": {
    "crow": {
      "water": [
        "宝贝先放这儿，你也喝口水吧。",
        "我的收藏很满，你的杯子呢？",
        "嘎，陪你歇一会儿，喝点水？"
      ],
      "stretch": [
        "宝贝我看着，你起来走两步？",
        "伸个懒腰吧，聪明的大脑也要休息。",
        "嘎，站起来活动一下，我不乱捡。"
      ],
      "eyes": [
        "屏幕交给鸟，看看远处吧。",
        "远处也许有亮晶晶，替我看看？",
        "眼睛歇一会儿，宝贝不会跑的。"
      ]
    },
    "heron": {
      "water": [
        "……杯子在旁边吗？喝口水吧。",
        "水。你也可以喝一点。",
        "我继续站着，你去喝点水。"
      ],
      "stretch": [
        "……站一会儿？我可以陪你。",
        "慢慢起来，伸个懒腰吧。",
        "走两步也好。我在这里等你。"
      ],
      "eyes": [
        "……看看远处。我替你站一会儿。",
        "让眼睛歇歇，空气也值得看看。",
        "不用一直盯着我。远处也很好。"
      ]
    },
    "gull": {
      "water": [
        "薯条可以等等，先喝口水。",
        "巡逻暂停！你也补一口水吧。",
        "我的薯条归我，你的水记得喝。"
      ],
      "stretch": [
        "起来走走？本鸟继续巡逻。",
        "伸个懒腰！薯条不会自己跑。",
        "先活动一下，回来我还在这儿。"
      ],
      "eyes": [
        "远处看看！也许那里有薯条。",
        "眼睛歇一歇，本鸟替你望风。",
        "看会儿远景，再来看本鸟的威风。"
      ]
    },
    "dove": {
      "water": [
        "喝口水吧……咕，我等你。",
        "咕。杯子是不是在旁边？",
        "咕咕，陪你停一会儿，喝点水。"
      ],
      "stretch": [
        "伸个懒腰……咕，不用着急。",
        "咕，起来走走？我也走两步。",
        "站一会儿也很好。咕。"
      ],
      "eyes": [
        "看一看远处……咕。",
        "咕，眼睛也休息一下吧。",
        "我看这边，你看看远处。咕。"
      ]
    }
  },
  "zh-TW": {
    "crow": {
      "water": [
        "寶貝先放這兒，你也喝口水吧。",
        "我的收藏很滿，你的杯子呢？",
        "嘎，陪你歇一會兒，喝點水？"
      ],
      "stretch": [
        "寶貝我看著，你起來走兩步？",
        "伸個懶腰吧，聰明的大腦也要休息。",
        "嘎，站起來活動一下，我不亂撿。"
      ],
      "eyes": [
        "螢幕交給鳥，看看遠處吧。",
        "遠處也許有亮晶晶，替我看看？",
        "眼睛歇一會兒，寶貝不會跑的。"
      ]
    },
    "heron": {
      "water": [
        "……杯子在旁邊嗎？喝口水吧。",
        "水。你也可以喝一點。",
        "我繼續站著，你去喝點水。"
      ],
      "stretch": [
        "……站一會兒？我可以陪你。",
        "慢慢起來，伸個懶腰吧。",
        "走兩步也好。我在這裡等你。"
      ],
      "eyes": [
        "……看看遠處。我替你站一會兒。",
        "讓眼睛歇歇，空氣也值得看看。",
        "不用一直盯著我。遠處也很好。"
      ]
    },
    "gull": {
      "water": [
        "薯條可以等等，先喝口水。",
        "巡邏暫停！你也補一口水吧。",
        "我的薯條歸我，你的水記得喝。"
      ],
      "stretch": [
        "起來走走？本鳥繼續巡邏。",
        "伸個懶腰！薯條不會自己跑。",
        "先活動一下，回來我還在這兒。"
      ],
      "eyes": [
        "遠處看看！也許那裡有薯條。",
        "眼睛歇一歇，本鳥替你望風。",
        "看會兒遠景，再來看本鳥的威風。"
      ]
    },
    "dove": {
      "water": [
        "喝口水吧……咕，我等你。",
        "咕。杯子是不是在旁邊？",
        "咕咕，陪你停一會兒，喝點水。"
      ],
      "stretch": [
        "伸個懶腰……咕，不用著急。",
        "咕，起來走走？我也走兩步。",
        "站一會兒也很好。咕。"
      ],
      "eyes": [
        "看一看遠處……咕。",
        "咕，眼睛也休息一下吧。",
        "我看這邊，你看看遠處。咕。"
      ]
    }
  },
  "en": {
    "crow": {
      "water": [
        "I'll guard the treasures. Have a sip?",
        "My collection is full. How's your cup?",
        "Caw. A little water break together?"
      ],
      "stretch": [
        "I'll watch the shinies. Stretch your legs?",
        "Even clever brains like a little stretch.",
        "Caw! Stand up for a moment. I'll behave."
      ],
      "eyes": [
        "Bird has the screen covered. Look far away?",
        "There might be shinies in the distance.",
        "Rest your eyes. My treasures can wait."
      ]
    },
    "heron": {
      "water": [
        "…Is your cup nearby? Have a sip.",
        "Water. You could have some, too.",
        "I'll keep standing. Take a water break."
      ],
      "stretch": [
        "…Stand a little? I'll join you.",
        "Slowly now. A small stretch sounds nice.",
        "A few steps? I'll be here."
      ],
      "eyes": [
        "…Look into the distance. I'll stand watch.",
        "Rest your eyes. Air is worth watching, too.",
        "You can look away. I'll still be here."
      ]
    },
    "gull": {
      "water": [
        "Fries can wait. Have a little water.",
        "Patrol break! Time for a sip?",
        "My fries are mine. Your water is yours."
      ],
      "stretch": [
        "Stretch your legs? I'll keep patrolling.",
        "Have a stretch! Fries can't run away.",
        "Move around a little. I'll be here."
      ],
      "eyes": [
        "Look far away! Maybe there are fries.",
        "Rest your eyes. I'll be the lookout.",
        "A distant view, then back to my glory."
      ]
    },
    "dove": {
      "water": [
        "Have a sip… coo. I'll wait.",
        "Coo. Is your cup nearby?",
        "Coo coo. A quiet little water break?"
      ],
      "stretch": [
        "A little stretch… coo. Take your time.",
        "Coo. A few steps? I'll take some, too.",
        "Standing a little is nice. Coo."
      ],
      "eyes": [
        "Look into the distance… coo.",
        "Coo. Give your eyes a little rest.",
        "I'll look here. You look far away. Coo."
      ]
    }
  }
};

// Append variants so the native field guide keeps its existing stable IDs.
const extraCare = {
 'zh-CN': {
  crow:['嘎。你喝水的时候，我看着窗外。','起来走一圈？我数你的脚印。','让我守着屏幕，你去找找远处的光。'],
  heron:['喝一小口就好。我不急。','坐太久了吗？换个姿势，像我换只脚。','……眨眨眼。我也眨一个。'],
  gull:['补一口水再出发！','离开椅子转一圈，算你也巡逻了。','看窗外一会儿。天上可宽了。'],
  dove:['咕。喝点水，再慢慢忙。','动动肩膀？咕，我也抖抖翅膀。','咕……让眼睛停在远处一会儿。']
 },
 'zh-TW': {
  crow:['嘎。你喝水的時候，我看著窗外。','起來走一圈？我數你的腳印。','讓我守著螢幕，你去找找遠處的光。'],
  heron:['喝一小口就好。我不急。','坐太久了嗎？換個姿勢，像我換隻腳。','……眨眨眼。我也眨一個。'],
  gull:['補一口水再出發！','離開椅子轉一圈，算你也巡邏了。','看窗外一會兒。天上可寬了。'],
  dove:['咕。喝點水，再慢慢忙。','動動肩膀？咕，我也抖抖翅膀。','咕……讓眼睛停在遠處一會兒。']
 },
 en: {
  crow:['Caw. I’ll watch the window while you have a sip.','Take a little walk? I’ll count your steps.','I’ll guard the screen. Find a light in the distance.'],
  heron:['Just a little sip. I’m in no hurry.','Been sitting a while? Change position. I switch feet.','…Blink a little. I’ll do one too.'],
  gull:['A sip before we set off!','Take a lap around the chair. It counts as patrol.','Look out the window. There’s a lot of sky today.'],
  dove:['Coo. Sip some water. The rest can wait.','Roll your shoulders? Coo. I’ll shake my wings.','Coo… let your eyes settle somewhere far away.']
 }
} satisfies Record<Language,Record<Species,string[]>>;
for(const language of Object.keys(extraCare) as Language[])
 for(const species of Object.keys(extraCare[language]) as Species[])
  (['water','stretch','eyes'] as const).forEach((kind,index)=>careLines[language][species][kind].push(extraCare[language][species][index]));
