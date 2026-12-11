import {lines} from '../src/dialogue/index';
import {speciesList} from '../src/characters/config';
import type {Language, Species} from '../src/core/types';
import {companyBubbles, retiredBubbles, revisedBaseBubbles, welcomes} from './native-companion-speeches.mts';
import {idleReflections} from './native-idle-speeches.mts';
import {sparrowBubbles} from './native-sparrow.mts';

const languages: Language[] = ['zh-CN', 'en'];
// Keep the retired middle slot so the native catalogue format and IDs stay stable.
const localizedSlots = 3;
type Localized = string[];
type Entry = {id:string; hint:string; text:Localized};
type NativeSpecies = Species | 'sparrow';

// Ordered by context in the guide. Each mask names the native action that can
// actually display the line; fallback lines reuse idle IDs and never add entries.
const common = ['idle','click','repeat','pet','drag','drop','walk','takeoff','fly','crouch','sleep','wake','night_wake','food'];
const interactions = {
 crow:['shiny','received','showoff','acquired','duplicate','gift','gift_ack','fries_notice','fries_pickup','fries_lost'],
 heron:['stare','oneleg','neck','super','retract','fish','food_fish'],
 gull:['food_fish','fries_notice','fries_pickup','fries_lost'],
 dove:['coo','echo'],
} satisfies Record<Species,string[]>;
const needs = ['food','closeness','exploration','rest'];
const scheduled = ['morning','midday','evening','care_water','care_stretch','care_eyes',
 ...['needs','thanks'].flatMap(prefix=>needs.map(key=>`${prefix}_${key}`)), 'content_exploration','content_rest'];

const hints: Record<string,Localized> = {
 idle:['让小鸟自由活动，等它自己开口。','讓小鳥自由活動，等牠自己開口。','Let the bird roam and speak on its own.'],
 click:['左键轻点一只醒着的小鸟。','左鍵輕點一隻醒著的小鳥。','Click a bird while it is awake.'],
 repeat:['快速连续点同一只鸟六下，等它说完撒娇的话。','快速連續點同一隻鳥六下，等牠說完撒嬌的話。','Click the same bird six times quickly and wait for its scritches bubble to finish.'],
 pet:['快速点同一只鸟三下，或在鸟舍里摸摸它。','快速點同一隻鳥三下，或在鳥舍裡摸摸牠。','Click the same bird three times quickly or pet it in the birdhouse.'],
 scritches:['右键选择「摸摸」，在小鸟身上轻点或按住左键。','右鍵選擇「摸摸」，在小鳥身上輕點或按住左鍵。','Choose Pet from the bird’s menu, then click or hold the left button over it.'],
 scritches_content:['在「摸摸」模式里按住小鸟 3 秒，留在鸟身上等它说完。','在「摸摸」模式裡按住小鳥 3 秒，留在鳥身上等牠說完。','In Scritches mode, hold over the bird for 3 seconds. Stay on the bird until it finishes speaking.'],
 pet_request:['摸过小鸟后松开左键、移开鼠标，等刚摸过的那只跟过来。','摸過小鳥後鬆開左鍵、移開滑鼠，等剛摸過的那隻跟過來。','Pet the bird, release the left button, then move the pointer away and wait for that bird to catch up.'],
 roach_start:['右键夜师傅，选「蟑螂」看它冲到桌角；白天空闲时，它也可能自己来一趟。','右鍵夜師傅，選「蟑螂」看牠衝到桌角；白天空閒時，牠也可能自己來一趟。','Right-click Master Heron and choose Cockroach to send it dashing into a corner. It may also scuttle on its own during the day.'],
 drag:['按住左键，把小鸟拖起来。','按住左鍵，把小鳥拖起來。','Pick up the bird with the left mouse button.'],
 drop:['拖起小鸟后松手，等它落脚。','拖起小鳥後放手，等牠落腳。','Let the bird land after a drag.'],
 walk:['在小鸟的右键菜单选择「走走」。','在小鳥的右鍵選單選擇「走走」。','Choose Walk in the bird’s menu.'],
 takeoff:['选择「飞一圈」，听它起飞时说什么。','選擇「飛一圈」，聽牠起飛時說什麼。','Choose Fly and watch for the takeoff bubble.'],
 fly:['选择「飞一圈」，等它飞起来。','選擇「飛一圈」，等牠飛起來。','Choose Fly and wait until it is airborne.'],
 crouch:['在小鸟的右键菜单选择「蹲一下」。','在小鳥的右鍵選單選擇「蹲一下」。','Choose Crouch in the bird’s menu.'],
 sleep:['选择「休息一会儿」，等它合上眼睛。','選擇「休息一下」，等牠閉上眼睛。','Choose Rest and wait for it to close its eyes.'],
 wake:['白天（07:00–19:00）等它醒来，或轻点熟睡的鸟。','白天（07:00–19:00）等牠醒來，或輕點熟睡的鳥。','Between 07:00 and 19:00, wait for it to wake or click it while asleep.'],
 night_wake:['入夜后或清晨（19:00–07:00）把睡着的小鸟轻轻叫醒。','入夜後或清晨（19:00–07:00）把睡著的小鳥輕輕叫醒。','Between 19:00 and 07:00, click a sleeping bird to wake it.'],
 food:['喂它小鱼以外、它能吃的食物，等它吃完。','餵牠小魚以外、牠能吃的食物，等牠吃完。','Feed it a suitable food other than fish and wait for it to finish.'],
 fish:['给夜师傅放一条小鱼，看看它发现时的反应。','給夜師傅放一條小魚，看看牠發現時的反應。','Drop a fish for Master Heron and watch it spot the fish.'],
 food_fish:['从「喂食」放一条小鱼，等它吃完。','從「餵食」放一條小魚，等牠吃完。','Drop a fish from Feed and wait for it to finish.'],
 stare:['等夜师傅自己开始发呆。','等夜師傅自己開始發呆。','Wait for Master Heron to stare into space.'],
 oneleg:['等夜师傅自己单脚站立。','等夜師傅自己單腳站立。','Wait for Master Heron to stand on one leg.'],
 neck:['右键夜师傅并选择「探头」。','右鍵夜師傅並選擇「探頭」。','Right-click Master Heron and choose Peek.'],
 super:['选择「超长脖子」，等它伸到最高。','選擇「超長脖子」，等牠伸到最高。','Choose Extra tall and let it reach full height.'],
 retract:['请夜师傅伸脖子，让它自己缩回来。','請夜師傅伸脖子，讓牠自己縮回來。','Ask Master Heron to stretch, then let it settle.'],
 shiny:['放一件亮晶晶，留意小黑刚看见宝物的时候。','放一件亮晶晶，留意小黑剛看見寶物的時候。','Drop a shiny and watch Crow spot it.'],
 shiny_drama:['放一件亮晶晶，听小黑发现宝物时的第一句。','放一件亮晶晶，聽小黑發現寶物時的第一句。','Drop a shiny and listen for the first part of Crow’s little act.'],
 shiny_delight:['等小黑把亮晶晶的小戏说完。','等小黑把亮晶晶的小戲說完。','Give Crow a moment to finish its little act about the shiny.'],
 received:['多放几次亮晶晶，小黑偶尔会把它当作礼物。','多放幾次亮晶晶，小黑偶爾會把它當作禮物。','Drop a few shinies. Crow may react as if one is a gift.'],
 showoff:['放一件亮晶晶，等小黑捡起来展示。','放一件亮晶晶，等小黑撿起來展示。','Drop a shiny and watch Crow show it off.'],
 acquired:['等小黑捡到新宝物，或在收藏里选择「回想捡到它时」。','等小黑撿到新寶物，或在收藏裡選擇「回想撿到它時」。','Let Crow find a new shiny, or choose Replay the discovery on the shelf.'],
 duplicate:['等小黑捡到已经收藏过的宝物。','等小黑撿到已經收藏過的寶物。','Let Crow pick up a treasure it already knows.'],
 gift:['多陪小黑捡亮晶晶，它偶尔会送你一件。','多陪小黑撿亮晶晶，牠偶爾會送你一件。','Help Crow find shinies. It sometimes leaves one for you.'],
 gift_ack:['小黑送出礼物后，点击桌面上的礼物。','小黑送出禮物後，點擊桌面上的禮物。','Click a gift after Crow leaves it on the desktop.'],
 fries_notice:['拿起一根薯条，或把薯条放在小鸟够得着的地方。','拿起一根薯條，或把薯條放在小鳥搆得到的地方。','Pick up a fry, or drop one where the bird can reach it.'],
 fries_pickup:['放下薯条，让这只鸟先抢到。','放下薯條，讓這隻鳥先搶到。','Drop the fry closer to this bird so it reaches it first.'],
 fries_lost:['让小黑和小鸥一起追，松手时把薯条放得离另一只鸟更近。','讓小黑和小鷗一起追，放手時把薯條放得離另一隻鳥更近。','Let Crow and Gull chase. Release the fry nearer the other bird.'],
 coo:['对斑鸠选择「叫一声」。','對斑鳩選擇「叫一聲」。','Choose Call for a spotted dove.'],
 echo:['趁斑鸠醒着，连续点两下（间隔不到 0.7 秒），再等它应和。','趁斑鳩醒著，連續點兩下（間隔不到 0.7 秒），再等牠應和。','Tap the awake dove twice, less than 0.7 seconds apart, then wait for its reply.'],
 first_meeting:['邀请一只这个鸟种的新鸟，等它第一次打招呼。','邀請一隻這個鳥種的新鳥，等牠第一次打招呼。','Invite a new bird of this species and wait for its first hello.'],
 return_visit:['退出并重新打开应用，等这只鸟欢迎你。','退出並重新開啟應用程式，等牠歡迎你。','Quit and reopen the app, then wait for this bird to welcome you.'],
 morning:['本地时间 07:00–12:00，留这只鸟在桌面上等问候。','本地時間 07:00–12:00，留這隻鳥在桌面上等問候。','Keep this bird on screen between 07:00 and 12:00 local time.'],
 midday:['本地时间 12:00–14:00，留这只鸟在桌面上等问候。','本地時間 12:00–14:00，留這隻鳥在桌面上等問候。','Keep this bird on screen between 12:00 and 14:00 local time.'],
 evening:['本地时间 19:00–24:00，留这只鸟在桌面上等问候。','本地時間 19:00–24:00，留這隻鳥在桌面上等問候。','Keep this bird on screen between 19:00 and midnight local time.'],
 care_water:['桌面陪伴时留意轮到喝水的提醒，约每半小时轮换主题。','桌面陪伴時留意輪到喝水的提醒，約每半小時輪換主題。','Watch for the water reminder. Topics rotate roughly every half hour.'],
 care_stretch:['桌面陪伴时留意轮到起身活动的提醒。','桌面陪伴時留意輪到起身活動的提醒。','Watch for the stretch reminder while the birds are on screen.'],
 care_eyes:['桌面陪伴时留意轮到放松眼睛的提醒。','桌面陪伴時留意輪到放鬆眼睛的提醒。','Watch for a reminder to rest your eyes.'],
 needs_food:['开启「小鸟意愿」，等它偶尔表示想吃东西。','開啟「小鳥意願」，等牠偶爾表示想吃東西。','Enable Bird intentions and wait for a food request.'],
 needs_closeness:['开启「小鸟意愿」，等它偶尔表示想被摸摸。','開啟「小鳥意願」，等牠偶爾表示想被摸摸。','Enable Bird intentions and wait for a request for scritches.'],
 needs_exploration:['开启「小鸟意愿」，等它偶尔表示想出去走走。','開啟「小鳥意願」，等牠偶爾表示想出去走走。','Enable Bird intentions and wait for a request to explore.'],
 needs_rest:['开启「小鸟意愿」，等它偶尔表示想休息。','開啟「小鳥意願」，等牠偶爾表示想休息。','Enable Bird intentions and wait for a request to rest.'],
 thanks_food:['开启意愿；等它想吃东西时，喂它并等它吃完。','開啟意願；等牠想吃東西時，餵牠並等牠吃完。','With intentions enabled, feed a bird when it wants food.'],
 thanks_closeness:['开启意愿；等它想亲近时摸摸它。','開啟意願；等牠想親近時摸摸牠。','With intentions enabled, pet it when it wants company.'],
 thanks_exploration:['开启意愿；等它想探索时请它走走，等活动结束。','開啟意願；等牠想探索時請牠走走，等活動結束。','With intentions enabled, ask it to walk when it wants to explore.'],
 thanks_rest:['开启意愿；等它想休息时请它休息，等它自然醒。','開啟意願；等牠想休息時請牠休息，等牠自然醒。','With intentions enabled, ask it to rest when it wants to and let it wake.'],
 content_exploration:['开启意愿，让它自己完成一次想做的探索。','開啟意願，讓牠自己完成一次想做的探索。','With intentions enabled, let it finish exploring on its own.'],
 content_rest:['开启意愿，让它自己决定休息，并等它醒来。','開啟意願，讓牠自己決定休息，並等牠醒來。','With intentions enabled, let it choose to rest and wake on its own.'],
 reflection:['等栗栗自由活动、自己停下来想事情。','等栗栗自由活動、自己停下來想事情。','Let Chestnut roam and pause to think.'],
 hop_stop:['对栗栗选择「蹦一下」，等它连蹦两下停住。','對栗栗選擇「蹦一下」，等牠連蹦兩下停住。','Choose Hop for Chestnut and wait for the pause after two hops.'],
 peek_return:['右键栗栗，选「躲猫猫」，等它蹦回来。','右鍵栗栗，選「躲貓貓」，等牠蹦回來。','Right-click Chestnut, choose Peekaboo, and wait for it to hop back.'],
 sparrow_chirp:['对栗栗选择「叫一声」。','對栗栗選擇「叫一聲」。','Choose Call for Chestnut.'],
};

const extras: Record<NativeSpecies, Record<string, [string,string]>> = {
 crow: {
  idle: ['请不要再叫我治病了。是的，你认错人了，我不是什么瘟疫先生。', 'Please stop asking me to cure people. Yes, wrong bird. I’m not a plague doctor.'],
  shiny_drama: ['黑暗、死亡、厄运的象征……', 'A symbol of darkness, death, and doom…'],
  shiny_delight: ['哇！亮晶晶的东西！', 'Whoa! A shiny thing!'],
  scritches: ['嘎……再一下，刚刚那里最舒服。', 'Caw… One more? Right there was the best spot.'],
   pet_request: ['嘎，手空着的话，可以摸摸鸟吗？', 'Caw! Got a spare hand for scritches?'],
 },
 heron: {
  neck: ['其它鸟做得到吗？', 'Can any other bird do this?'],
  stare: ['没能成为人', 'I never managed to become a person.'],
  scritches: ['……脖子下面也可以。再摸一小下。', '…Under my neck is nice, too. A little more?'],
   pet_request: ['我跟过来啦……可以摸摸我的脑袋吗？', 'I followed you over… Can I have a little head scratch?'],
 },
 gull: {
  fries_pickup: ['麦当劳薯条，条条条～', 'McDonald’s fries, fries, fries~'],
  scritches: ['再来一下嘛！我把最脆的薯条分你。', 'A little more? I’ll share my crispiest fry.'],
   pet_request: ['我来排队啦！这里领摸摸吗？', 'I’m in line! Is this where I get scritches?'],
 },
 dove: {
  scritches: ['咕噜噜……再摸两下，我就变成软团子了。', 'Coo-roo… Two more strokes and I’ll turn into a soft little dumpling.'],
   pet_request: ['咕……这颗小团子也想被摸摸。', 'Coo… This little dumpling would like scritches, too.'],
 },
 sparrow: {
  idle: ['在？看看鸟', 'You there? Look at this bird.'],
  fly: ['虽然飞得慢，但我一直在飞啊。', 'I fly slowly, but I’m still flying.'],
  scritches: ['啾，我把羽毛蓬起来啦。这里也摸摸，好不好？', 'Chirp! I fluffed up. Can you pet me right here, too?'],
   pet_request: ['啾，我追上啦！能领一个摸摸吗？', 'Chirp! I caught up! Can I have a scritch?'],
 },
};

const roachLines: [string,string][] = [
 ['白辫子启动！我是限量版小蟑鹭。', 'Plumes up! I’m a limited-edition heronroach.'],
 ['别拿拖鞋！我有鸟证！', 'Put that slipper down! I have a bird license!'],
 ['借过借过，桌角有鸟预订！', 'Coming through! This corner is reserved for a bird!'],
];

const clickReplies: Record<string, [string, string]> = {
 'crow/repeat/1':['嘎，六下！我记在羽毛账本上了。','Caw, six taps! I’ll put them in my feather ledger.'],
 'crow/repeat/2':['你的手指也要摸摸吗？嘎。','Does your finger want scritches too? Caw.'],
 'crow/repeat/3':['小黑今日份的摸摸，装满一只口袋了。','Today’s scritches filled a whole Crow pocket.'],
 'heron/repeat/1':['……六下都数清了。脖子长，记性也长。','…I counted all six. Long neck, long memory.'],
 'heron/repeat/2':['这么熟练，手指以前在鱼塘打过工？','Those fingers are quick. Did they work at a fish pond?'],
 'heron/repeat/3':['……替我的羽毛谢谢这位技师。','…My feathers thank their very skilled technician.'],
 'gull/repeat/1':['第六下免费！前五下也免费。薯条另算。','The sixth is free! So are the first five. Fries are extra.'],
 'dove/repeat/1':['咕……这颗团子已经揉匀啦。','Coo… This little dumpling is kneaded just right.'],
 'sparrow/repeat/1':['啾，半打摸摸！我数到啦！','Chirp, half a dozen scritches! I counted!'],
 'sparrow/repeat/2':['手指舞跳完了吗？栗栗给你鼓掌，啾！','Was that a finger dance? Chestnut applauds! Chirp!'],
};

import {scritchesLines} from './native-scritches.mts';

const newLines = (species:NativeSpecies) => Object.entries(scritchesLines[species])
 .map(([event, lines]) => [event, lines.map(([zh,en]):Localized => [zh,zh,en])] as const);

const group = (species:NativeSpecies, event:string) =>
 (species==='sparrow' ? ['hop_stop','peek_return','sparrow_chirp'] : interactions[species]).includes(event) ||
 ['roach_start','shiny_drama','shiny_delight'].includes(event) ? 'habits'
 : ['first_meeting','return_visit','morning','midday','evening'].includes(event) || event.startsWith('care_') ? 'company'
 : /^(needs|thanks|content)_/.test(event) ? 'intentions' : 'everyday';

export function nativeBubbles() {
 const nativeSpecies:NativeSpecies[]=[...speciesList,'sparrow'];
 const catalogue = Object.fromEntries(nativeSpecies.map(s=>[s,[]])) as unknown as Record<NativeSpecies,Entry[]>;
 const banks:Record<string,Record<string,string[]>> = {};
 const seen = new Map<string,string>();
 const revisions = new Map(Object.entries(revisedBaseBubbles));
 const add = (species:NativeSpecies,event:string,id:string,text:Localized) => {
  const revision = revisions.get(id);
  if (revision) { text = revision; revisions.delete(id); }
  if(!hints[event] || text.length !== localizedSlots || text.some(value=>!value)) throw new Error('Incomplete bubble '+id);
  // In the source language, the same sentence can serve two contexts (e.g. resume standing).
  const signature = JSON.stringify([species,text[0]]);
  const existing = seen.get(signature);
  if(existing) return existing;
  seen.set(signature,id);
  // Replace the displayed line after resolving its original aliases so saved IDs stay stable.
  const reply = clickReplies[id];
  if (reply) text = [reply[0], reply[0], reply[1]];
  catalogue[species].push({id,hint:event,text});
  return id;
 };
 for(const species of speciesList) {
  const bank:Record<string,string[]> = banks[species] = {};
  // The numbering includes retired slots because the IDs are used in saves.
  const slots:Record<string,number> = {};
  const append = (event:string, variants:Localized[]) => {
   slots[event] ??= 0;
   bank[event] = (bank[event] ?? []).concat(variants.map(text=>{
    let id:string;
    do { id = `${species}/${event}/${++slots[event]}`; } while(retiredBubbles.has(id));
    if(add(species,event,id,text) !== id) throw new Error(`Duplicate bubble ${id}`);
    return id;
   }));
  };
  for(const event of [...common,...interactions[species],...scheduled]) {
   const variants = languages.map(lang=>lines(lang,species,event));
   if(variants.some(v=>v.length!==variants[0].length)) throw new Error(`Unaligned translations for ${species}/${event}`);
   slots[event] = variants[0].length;
   bank[event]=variants[0].flatMap((_,i)=>{
    const id = `${species}/${event}/${i+1}`;
    return retiredBubbles.has(id) ? [] : [add(species,event,id,[variants[0][i],variants[0][i],variants[1][i]])];
   });
  }
  // A plain idle coo is not a six-tap response.
  if (species === 'dove') bank.repeat = bank.repeat.filter(id => id.startsWith('dove/repeat/'));
  // The old gull protest doubled as a drag line. Keep that ID collectible by tapping.
  if (species === 'gull') bank.drag = bank.drag.filter(id => !id.startsWith('gull/repeat/'));
  for (const [event, variants] of Object.entries(welcomes[species])) {
   slots[event] = variants.length;
   bank[event] = variants.map((text,i)=>add(species,event,`${species}/${event}/${i+1}`,text));
  }
  if(species==='gull') bank.fish=bank.idle; // Keep the original fish-approach fallback, without the new idle-only lines.
  for (const [event, variants] of Object.entries(companyBubbles[species])) append(event, variants);
  append('idle',idleReflections[species]);
  for (const [event, [zh,en]] of Object.entries(extras[species])) append(event, [[zh,zh,en]]);
  if (species==='heron') append('roach_start', roachLines.map(([zh,en])=>[zh,zh,en]));
  for (const [event, variants] of newLines(species)) append(event, variants);
 }
 const sparrow = banks.sparrow = Object.fromEntries(Object.entries(sparrowBubbles()).map(([event, rows])=>
  [event, rows.map((text,i)=>add('sparrow',event,`sparrow/${event}/${i+1}`,text))]));
 if(catalogue.sparrow.length!==100) throw new Error('Expected 100 distinct sparrow bubbles');
 const appendSparrow = (event:string, rows:Localized[]) => {
  const bank = sparrow[event] ??= [];
  for (const text of rows) {
   const id = `sparrow/${event}/${bank.length+1}`;
   if(add('sparrow',event,id,text) !== id) throw new Error(`Duplicate bubble ${id}`);
   bank.push(id);
  }
 };
 for (const [event, [zh,en]] of Object.entries(extras.sparrow)) appendSparrow(event, [[zh,zh,en]]);
 for (const [event, variants] of newLines('sparrow')) appendSparrow(event, variants);
 if(revisions.size) throw new Error(`Unknown revised bubbles: ${[...revisions.keys()].join(', ')}`);
 const guide = Object.fromEntries(nativeSpecies.map(species=>[species,catalogue[species].map(entry=>({...entry,group:group(species,entry.hint)}))]));
 return {guide, banks, hints};
}
