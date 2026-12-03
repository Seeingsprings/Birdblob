import {readFileSync} from 'node:fs';
import type {Line} from './native-companion-speeches.mts';

export const sparrowCharacter = {
 name:['栗栗','栗栗','Chestnut'], zh:'麻雀', tw:'麻雀', en:'Tree sparrow',
 role:['桌角探险家','桌角探險家','desk-corner explorer'],
 intro:['啾。这里空着吗？我只占一点点。','啾。這裡空著嗎？我只佔一點點。','Chirp. Is this spot free? I don’t take up much room.'],
 image:'sparrow', speed:62, dayActive:true, hopStep:30, hopLift:13, flySpeed:205, flyTime:1.28,
 idle:[['hop',28],['look_around',20],['blink',12],['walk',8],['preen',9],['takeoff',4],['crouch_down',5],['sleep',3],['idle',11]]
};

// Desktop snacks served in small pieces, with their own pixel silhouettes.
export const sparrowFoods = [
 {id:'oat-flakes',zh:'燕麦片',tw:'燕麥片',en:'Oat flakes',species:'sparrow',edibleBy:['sparrow']},
 {id:'sunflower-kernels',zh:'葵花籽仁',tw:'葵花籽仁',en:'Sunflower kernels',species:'sparrow',edibleBy:['sparrow']},
];

export const sparrowFoodArt = {
 'oat-flakes': {rows:['000011000','000143100','011342110','143210431','012101321','000000110'],colors:['','#74573c','#bd935e','#e4bb80','#f6daa6']},
 'sunflower-kernels': {rows:['000010000','000131010','000143131','010143141','131121121','142101110','011100000'],colors:['','#60524b','#a18b6f','#d7c2a0','#f8e6c8']},
};

// Simplified Chinese stays in the reviewed character draft. These pairs follow
// its order within each event. Reflections have their own, less frequent bank.
const translations: Record<string, [string,string][]> = {
 first_meeting: [['啾。這裡空著嗎？我只佔一點點。','Chirp. Is this spot free? I don’t take up much room.']],
 return_visit: [
  ['回來啦？坐這兒嘛，我往旁邊挪挪。','You’re back! Sit here. I can scoot over.'],
  ['喔，是你呀。我都躲到一半了。','Oh, it’s you! I was already halfway into hiding.'],
  ['我剛探了下頭，你就回來啦。','I just poked my head out, and there you were.'],
  ['我偷偷練了半天。咳，你好呀。','I’ve been practicing in secret. Ahem. Hi!'],
 ],
 morning: [
  ['早呀！我剛蹦過來，腳還熱著。','Morning! I just hopped over. My feet are still warm.'],
  ['早。我的腳比我先醒。','Morning. My feet woke up before I did.'],
  ['你也醒啦？那我可以啾了。','You’re awake too? I can chirp now.'],
  ['早！我繞了桌角一圈，還是這邊最好。','Morning! I went all the way around the corner. This side’s still my favorite.'],
 ],
 midday: [['你吃午飯了嗎？我已經在想下一頓了。','Did you have lunch? I’m already thinking about my next meal.'],['午安。借我個地方蹲會兒？','Afternoon. Can I borrow a little spot to sit?']],
 evening: [
  ['你來得正好，我差點站著睡過去。','Good timing. I nearly fell asleep standing up.'],
  ['今天怎麼樣？你慢慢說，我蹲這兒聽。','How was today? Take your time. I’ll sit right here and listen.'],
  ['晚安呀。最後那一蹦，我留著明早用。','Night. I’m saving that last hop for tomorrow morning.'],
 ],
 care_water: [
  ['去喝口水嘛，我幫你看著這兒。','Go have a sip. I’ll keep an eye on things here.'],
  ['杯子在手邊的話，喝一小口嘛。','If your cup’s nearby, how about a little sip?'],
  ['我正想去找水呢。你也喝一點？','I was just going to find some water. Want a sip too?'],
  ['要不要倒點水？我在這兒等你。','Want to get some water? I’ll wait right here.'],
 ],
 care_stretch: [
  ['起來走兩步吧。你邁一步，我得蹦三下。','How about a little walk? One of your steps takes me three hops.'],
  ['要不要一起伸個懶腰？我先把翅膀伸開。','Want to stretch together? I’ll get my wings out first.'],
  ['我都換好幾個地方站了。你也起來晃晃？','I’ve tried a few new spots to stand. Want to get up and wander a little?'],
  ['我的腳都想跺兩下了。陪我起來動動？','My feet want to do a little stomp. Want to move around with me?'],
 ],
 care_eyes: [
  ['看看遠一點的地方。看我不算。','Look a little farther away. Looking at me doesn’t count.'],
  ['眼睛累啦？閉一下吧。我眨給你看。','Tired eyes? Close them for a bit. Here, I’ll show you.'],
  ['抬頭往遠處看看？不用盯著什麼。','Want to look into the distance? No need to focus on anything.'],
  ['往遠處瞧瞧。看不清也沒事，又不考這個。','Have a look into the distance. Blurry’s fine. There’s no quiz.'],
 ],
 idle: [
  ['我就探個頭。','Just poking my head out.'],
  ['剛才沒看清，我再瞄一眼。','Didn’t get a good look. One more peek.'],
  ['這邊看完了。欸，我是不是漏了那邊？','I checked this side. Wait, did I miss the other side?'],
  ['你忙吧，我擠這兒就行。','Carry on. I can fit right here.'],
  ['剛才那聲是我。很輕吧？','That was me. Pretty quiet, right?'],
  ['哎呀，尾巴又露餡了。','Oh no. My tail gave me away again.'],
  ['有風吹進翅膀底下，好癢。','The wind got under my wing. It tickles.'],
  ['頭都伸過去了，兩隻腳還沒商量好。','My head’s over there already. My feet haven’t agreed yet.'],
  ['啾。沒叫你，我在練小聲一點。','Chirp. Oh, I’m just practicing being quieter.'],
  ['我今天是不是比昨天靠得近一點？','Am I a little closer today than yesterday?'],
  ['桌角風大，我往你這兒擠一點。','It’s windy at the corner. I’ll squeeze in a little closer to you.'],
  ['別一回頭就看我呀，我才挪到這兒呢。','Don’t turn and look yet. I only just scooted over here.'],
  ['我剛才偷偷摸過來的。你沒聽見吧？……啾。','I snuck up on you. You didn’t hear me, did you? ...Chirp.'],
  ['我不管閒事了。欸，那邊在幹嘛？','I’m minding my own business now. Oh, what’s happening over there?'],
 ],
 reflection: [
  ['繞一圈又回到這兒，爪子倒是記得路。','I went in a circle and ended up here. My feet remember the way.'],
  ['剛才那塊太陽挪走了，連聲招呼都沒打。','That patch of sunshine moved away without a word.'],
  ['那粒穀子沒追上。不過這裡蹲著真舒服。','I never caught that grain. It’s nice to sit here, though.'],
  ['我明明沒動，影子都走到那邊了。','I haven’t moved at all, but my shadow’s made it all the way over there.'],
  ['雨才數到第三滴，第一滴就不知道去哪兒了。','I only counted three drops, and I already lost track of the first one.'],
  ['掉下來的羽毛飛得好慢。不用拍翅膀也能飛一會兒呀。','That loose feather’s taking its time. You can fly a little without flapping, huh?'],
  ['玻璃裡那隻鳥也退了一步。我還是等牠先過來吧。','The bird in the glass stepped back too. I’ll wait for it to come over first.'],
  ['昨天我繞了好大一圈。今天腳自己就落在這兒了。','I went a long way around yesterday. Today my feet found this spot on their own.'],
  ['小風沒出聲。我是看見絨毛動了才知道的。','The little breeze made no sound. I only knew when my fluff moved.'],
  ['有片葉子在原地打轉。牠飛得很忙。','A leaf keeps spinning in one spot. Busy little flyer.'],
  ['關了燈以後，桌角還是那個桌角。我用腳認得。','It’s still the same desk corner after dark. My feet know it.'],
  ['那條縫我擠不過去，風倒是一下就過去了。','I can’t squeeze through that gap. The wind slipped through in a second.'],
  ['我啾了一聲，屋子也啾了一聲。它比我還怕吵。','I chirped, and the room chirped back. Even softer than me.'],
  ['樹枝晃了一下午。今天我沒飛，倒也沒閒著。','The branch swayed all afternoon. I didn’t fly today, but I wasn’t exactly still.'],
  ['水滴不響了。我才發現自己一直在等下一滴。','The dripping stopped. I’d been waiting for the next drop without realizing.'],
  ['我一直盯著花苞，沒留神葉子都長了兩片。','I’ve been watching the bud. The plant grew two leaves while I wasn’t looking.'],
 ],
 click: [['啾？是叫我嗎？','Chirp? Did you call me?'],['在呢，剛才拿尾巴對著你了。','I’m here. You got my tail end for a second there.'],['欸，我這裡沒有門鈴！','Hey! There’s no doorbell here!']],
 repeat: [['哇，我腳底都蹦麻了。','Whoa. My feet are all tingly now.'],['等一下呀，我自己會蹦回來的。','Hang on, I’ll hop back by myself.']],
 pet: [
  ['嗯嗯，就是那裡。','Mmm. Right there.'],
  ['再一下嘛。我還站得住。','One more, please. I’m still on my feet.'],
  ['等等，我把腳藏好。好啦！','Wait, let me tuck my feet in. Okay!'],
  ['左邊也要。這裡有根羽毛翹起來了。','Left side too. I’ve got a feather sticking up right here.'],
 ],
 drag: [['欸？我的腳還在找地呢。','Huh? My feet are still looking for the ground.'],['我、我還沒張翅膀！','I—I haven’t opened my wings yet!'],['你負責飛。那我負責慌一下。','You handle the flying. I’ll handle the panicking.']],
 drop: [['踩到啦！另一隻腳也踩到啦。','Ground! My other foot found it too.']],
 walk: [['我去那邊瞧瞧。就幾步，很快的。','Going over there for a peek. It’s only a few steps.'],['這次走長一點，走到那頭再回來。','I’ll walk a little farther this time. All the way over there and back.'],['出趟遠門。桌子的另一頭。','Off on a long trip. Other end of the desk.']],
 takeoff: [['數到三……二就可以了！','On three... Two will do!']],
 fly: [['哇，從這兒看，桌角就那麼一點。','Whoa, the desk corner looks tiny from up here.']],
 crouch: [['腿收好。尾巴……算了。','Feet tucked. Tail... never mind.']],
 sleep: [['你先看，我閉一下眼就來。','You go ahead. I’ll be right there after I close my eyes a second.'],['嘴巴藏好了。晚安。','Beak tucked in. Night.'],['我沒睡，我在看眼皮裡頭。','I’m not asleep. I’m looking at the inside of my eyelids.']],
 wake: [['我夢裡剛蹦了一下。腳好像也動了。','I hopped in my dream. I think my feet did too.']],
 night_wake: [['欸，還是黑的。那我小聲啾。','Oh, it’s still dark. I’ll chirp quietly.']],
 food: [
  ['這一口剛好。你要看我再吃一口嗎？','Just the right size. Want to watch me take another bite?'],
  ['掉了一小塊！我低頭瞧瞧。','I dropped a bit! Let me look down here.'],
  ['本來想留一口的。到嘴邊就忘了。','I was going to save a bite. I forgot right as I got to it.'],
  ['剛才是嚐嚐味道。下一口才算開飯。','That was just a taste. The meal starts with the next bite.'],
 ],
 needs_food: [['有碎一點的吃的嗎？我的嘴就這麼點。','Got any little crumbs? My beak’s only this big.']],
 needs_closeness: [['我湊過來啦。要不摸一下？','I’ve scooted closer. A little pet, maybe?']],
 needs_exploration: [['邊上那塊我還沒去過呢，陪我瞧一眼？','I haven’t been over to that edge yet. Want to come look?']],
 needs_rest: [['有點睏了。讓我在這兒團一下。','Getting sleepy. Let me curl up right here.']],
 thanks_food: [['謝啦！剛才嘴巴沒空。','Thanks! My beak was busy a moment ago.']],
 thanks_closeness: [['我剛才沒怎麼躲，你看見了嗎？','I hardly hopped away just now. Did you see?']],
 thanks_exploration: [['原來這兒也通呀。下回我帶路！','So this way goes through too. I’ll lead next time!']],
 thanks_rest: [['睡得真暖和。腳也想說謝謝。','That was such a warm nap. My feet say thanks too.']],
 content_exploration: [['嘿，那兒有個我從沒踩過的地方。','Hey, there’s a spot my feet have never been before.']],
 content_rest: [['唔，睡了一小會兒，腳不痠啦。','Mmm. A little nap and my feet feel fine again.']],
 hop_stop: [['兩下！……再送一下好不好？','Two! ...How about one for luck?'],['停住啦。怎麼腦袋還在往前探？','I stopped. Why’s my head still leaning forward?']],
 peek_return: [['喔，是你呀。你看，我又回來啦。','Oh, it’s you. See? I’m back already.'],['我回來啦。剛才那半步不要記。','I’m back. That little step doesn’t count.'],['剛才那下是倒著打招呼。','That was me saying hello backwards.']],
 sparrow_chirp: [['啾啾！兩聲都算我的。','Chirp, chirp! Both of those were me.']],
};

type Draft = {sections:{title:string;events:Record<string,{lines:string[]}>}[]};
export function sparrowBubbles() {
 const draft:Draft=JSON.parse(readFileSync(new URL('../../assets/birds/sparrow-bubbles-draft.json',import.meta.url),'utf8'));
 const rows:Record<string,Line[]>={};
 for(const {title,events} of draft.sections) for(const [name,{lines}] of Object.entries(events)) {
  const event=title==='不经意的哲学'?'reflection':name;
  const pairs=translations[event];
  if(rows[event] || pairs?.length!==lines.length) throw new Error('Unaligned sparrow translations: '+event);
  rows[event]=lines.map((zh,i)=>[zh,...pairs[i]]);
 }
 if(Object.keys(rows).length!==Object.keys(translations).length) throw new Error('Unused sparrow translations');
 return rows;
}
