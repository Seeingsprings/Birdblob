import type {Species} from '../src/core/types';

export type Line = [string, string, string]; // Simplified Chinese, Traditional Chinese, English

// Gull uses the same startled line when dodging or being picked up.
const gullStartled: Line = ['欸欸，轻一点！我被吓到啦。', '欸欸，輕一點！我被嚇到啦。', 'Whoa, easy! You startled me.'];

// Overrides of shared dialogue apply only to Windows. Keys are already in players' saves.
export const revisedBaseBubbles: Record<string, Line> = {
 'crow/pet/1': ['嘿嘿，被你摸摸可开心了，嘎。', '嘿嘿，被你摸摸可開心了，嘎。', 'Hehe. I love your scritches. Caw.'],
 'crow/repeat/1': ['嘎！先停一下，羽毛都乱啦。', '嘎！先停一下，羽毛都亂啦。', 'Caw! Hold on, my feathers are all ruffled.'],
 'crow/repeat/2': ['慢一点嘛，让我站稳再说。', '慢一點嘛，讓我站穩再說。', 'Easy there. Let me get my feet under me.'],
 'crow/repeat/3': ['鸟要晕了。让我理理羽毛嘛。', '鳥要暈了。讓我理理羽毛嘛。', 'Dizzy bird. Let me fix my feathers.'],
 'heron/pet/1': ['……嗯，舒服。我再靠近一点。', '……嗯，舒服。我再靠近一點。', '…Mm, that’s nice. I’ll scoot a little closer.'],
 'heron/pet/2': ['嗯。我喜欢你这样轻轻摸。', '嗯。我喜歡你這樣輕輕摸。', 'Mm. I like those gentle scritches.'],
 'heron/repeat/1': ['……等等。我想自己站一会儿。', '……等等。我想自己站一會兒。', '…Wait. I’d like to stand here by myself a bit.'],
 'heron/repeat/2': ['太快了……让我缓口气。', '太快了……讓我緩口氣。', 'Too fast… Let me catch my breath.'],
 'heron/repeat/3': ['等我把脖子缩好……先别点啦。', '等我把脖子縮好……先別點啦。', 'Wait till I tuck my neck in… No more taps yet.'],
 'gull/pet/1': ['薯条先等等，我还想挨着你。', '薯條先等等，我還想挨著你。', 'Fries can wait. I want to sit by you a little longer.'],
 'gull/repeat/1': gullStartled,
 'gull/drag/1': gullStartled,
 'dove/pet/1': ['咕……好舒服。再挨着你坐一会儿。', '咕……好舒服。再挨著你坐一會兒。', 'Coo… That feels nice. I’ll sit beside you a bit longer.'],
 'dove/repeat/1': ['咕……先别点了，我想安静一会儿。', '咕……先別點了，我想安靜一會兒。', 'Coo… No more taps. I need a little quiet.'],
 'crow/care_stretch/3': ['你怎么比夜师傅还能坐。', '你怎麼比夜師傅還能坐。', 'How do you sit still even longer than Master Heron?'],
 'crow/care_stretch/4': ['腿是拿来用的！嘎！', '腿是拿來用的！嘎！', 'That’s what legs are for! Caw!'],
 'crow/care_eyes/3': ['眼睛用这么久，不会发烫吗？', '眼睛用這麼久，不會發燙嗎？', 'Aren’t your eyes overheating by now?'],
 'crow/care_eyes/4': ['别看屏幕了，看点真的亮晶晶。', '別看螢幕了，看點真的亮晶晶。', 'Look up from that screen. Find something that really shines.'],
 'heron/care_stretch/4': ['换个姿势吧。我也换只脚。', '換個姿勢吧。我也換隻腳。', 'Shift a little. I’ll switch feet, too.'],
 'heron/care_eyes/1': ['你看远一点。我脖子不够长。', '你看遠一點。我脖子不夠長。', 'Look a little farther for me. My neck won’t reach.'],
 'heron/care_eyes/2': ['眼睛也要发会儿呆。', '眼睛也要發會兒呆。', 'Even your eyes need a little time to stare into space.'],
 'gull/idle/2': ['人生的意义就是去码头整点薯条。', '人生的意義就是去碼頭整點薯條。', 'The meaning of life is getting fries at the pier.'],
 'gull/midday/1': ['到饭点了吗？我觉得到了。', '到飯點了嗎？我覺得到了。', 'Is it lunch yet? I say it is.'],
};

export const retiredBubbles = new Set(['heron/care_water/4', 'heron/care_water/5']);

export const welcomes = {
 crow: {
  first_meeting: [['你好呀！这块亮晶晶的地方能坐吗？', '你好呀！這塊亮晶晶的地方能坐嗎？', 'Hi! Can I sit in this shiny spot?']],
  return_visit: [
   ['你回来啦。我刚才有一点点想你，嘎。', '你回來啦。我剛才有一點點想你，嘎。', 'You’re back. I missed you a teeny bit. Caw.'],
   ['回来啦？你旁边的位置我一直留着。', '回來啦？你旁邊的位置我一直留著。', 'You’re back? I kept the spot beside you free.'],
  ],
 },
 heron: {
  first_meeting: [['等等，你是……以后我可以站这儿吗？', '等等，你是……以後我可以站這兒嗎？', 'Wait, you’re… Can I stand here from now on?']],
  return_visit: [
   ['……是你啊。我刚才还在想你呢。', '……是你啊。我剛才還在想你呢。', '…Oh, it’s you. I was just thinking about you.'],
   ['回来啦。旁边这块地方一直空着。', '回來啦。旁邊這塊地方一直空著。', 'Welcome back. The spot next to me is still open.'],
  ],
 },
 gull: {
  first_meeting: [['你好呀！这儿离码头远吗？', '你好呀！這兒離碼頭遠嗎？', 'Hi! How far is it to the pier?']],
  return_visit: [
   ['回来啦！薯条先放一边，我有点想你。', '回來啦！薯條先放一邊，我有點想你。', 'You’re back! Fries can wait. I missed you.'],
   ['嘿！你回来得正好，一起坐坐吧。', '嘿！你回來得正好，一起坐坐吧。', 'Hey! Good timing. Come sit with me.'],
  ],
 },
 dove: {
  first_meeting: [['咕。你好呀，以后这样叫我就好。', '咕。你好呀，以後這樣叫我就好。', 'Coo. Hello. You can call me just like that.']],
  return_visit: [
   ['咕……刚才那几声是在想你。', '咕……剛才那幾聲是在想你。', 'Coo… those last few coos were for you.'],
   ['你回来了。咕，今天也坐一会儿吧。', '你回來了。咕，今天也坐一會兒吧。', 'You’re back. Coo. Let’s sit a while today, too.'],
  ],
 },
} satisfies Record<Species, Record<'first_meeting' | 'return_visit', Line[]>>;

type CompanyEvent = 'morning' | 'midday' | 'evening' | 'return_visit' | 'care_stretch' | 'idle';

export const companyBubbles = {
 crow: {
  morning: [
   ['太阳好闪，可惜叼不动。', '太陽好閃，可惜叼不動。', 'The sun’s so shiny. Shame I can’t pick it up.'],
   ['昨晚梦到我没？我好像把一颗扣子落在你梦里了。', '昨晚夢到我沒？我好像把一顆扣子落在你夢裡了。', 'Did you dream of me? I think I left a button in your dream.'],
  ],
  evening: [['今天辛苦啦。来，给你看看我的扣子。', '今天辛苦啦。來，給你看看我的扣子。', 'Long day, huh? Here, let me show you my button.']],
  return_visit: [['你回来啦！我把最好看的扣子留给你看。', '你回來啦！我把最好看的扣子留給你看。', 'You’re back! I saved my prettiest button to show you.']],
  idle: [
   ['要是今天有件小事让你开心，就把它记住。那也是宝物。', '要是今天有件小事讓你開心，就把它記住。那也是寶物。', 'If something small made you smile today, remember it. That’s treasure, too.'],
   ['没捡到宝贝也不算白过。至少爪子歇了会儿。', '沒撿到寶貝也不算白過。至少爪子歇了會兒。', 'No treasure today, but at least my feet got a rest.'],
  ],
 },
 heron: {
  morning: [
   ['早。你醒啦？我还以为是昨天。', '早。你醒啦？我還以為是昨天。', 'Morning. You’re up? I thought it was still yesterday.'],
   ['昨晚梦到我了吗？', '昨晚夢到我了嗎？', 'Did you dream of me last night?'],
  ],
  evening: [
   ['你今天过得开心吗？我下午发呆的时候，还想着你呢。', '你今天過得開心嗎？我下午發呆的時候，還想著你呢。', 'Did you have a good day? I thought of you while I was daydreaming.'],
   ['晚上好。今天就站到这儿吧。', '晚上好。今天就站到這兒吧。', 'Evening. I think I’ve stood enough for today.'],
  ],
  care_stretch: [['坐累了，就站着累一会儿。', '坐累了，就站著累一會兒。', 'Tired of sitting? Try being tired standing up.']],
  idle: [['有些事明天再想。它又没长腿。', '有些事明天再想。它又沒長腿。', 'It can wait till tomorrow. It hasn’t got legs.']],
 },
 gull: {
  morning: [['昨晚梦到我没？梦里的我飞得帅不帅？', '昨晚夢到我沒？夢裡的我飛得帥不帥？', 'Did you dream of me? Did I look cool flying around?']],
  midday: [['中午好！今天吃点好的吧。', '中午好！今天吃點好的吧。', 'Happy lunchtime! Have something good today.']],
  evening: [['今天过得开心吗？要不要一起吹会儿风？', '今天過得開心嗎？要不要一起吹會兒風？', 'Did you have a good day? Want to feel the breeze with me?']],
  return_visit: [['你回来啦！我本来想去码头，后来想先见你。', '你回來啦！我本來想去碼頭，後來想先見你。', 'You’re back! I was off to the pier, but I wanted to see you first.']],
  idle: [
   ['来，往我这边靠靠。我给你挡会儿风。', '來，往我這邊靠靠。我給你擋會兒風。', 'Come a little closer. I’ll keep the wind off you.'],
   ['今天哪儿也不去。翅膀也有放假的时候。', '今天哪兒也不去。翅膀也有放假的時候。', 'I’m staying put today. Wings deserve a day off, too.'],
  ],
 },
 dove: {
  morning: [
   ['早呀。今天第一声咕，给你。', '早呀。今天第一聲咕，給你。', 'Morning. Today’s first coo is for you.'],
   ['昨晚梦到我了吗？我在梦里有没有咕太大声？', '昨晚夢到我了嗎？我在夢裡有沒有咕太大聲？', 'Did you dream of me? I hope I didn’t coo too loud.'],
  ],
  evening: [
   ['今天有过一小会儿，觉得心里松快吗？', '今天有過一小會兒，覺得心裡鬆快嗎？', 'Did you get a little moment to breathe today?'],
   ['晚安呀。你先睡，我再陪你一会儿。咕。', '晚安呀。你先睡，我再陪你一會兒。咕。', 'Night-night. You go to sleep. I’ll stay a little longer. Coo.'],
  ],
  return_visit: [['你回来啦。我刚好还剩一声咕。', '你回來啦。我剛好還剩一聲咕。', 'You’re back. I had one coo left for you.']],
  idle: [['慢慢来。米也是一粒一粒吃的，叼多了会掉。', '慢慢來。米也是一粒一粒吃的，叼多了會掉。', 'No rush. I eat rice one grain at a time. Any more and I drop it.']],
 },
} satisfies Record<Species, Partial<Record<CompanyEvent, Line[]>>>;
