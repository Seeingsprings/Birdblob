type Line = [zh: string, en: string];

export const scritchesLines: Record<string, Record<'scritches' | 'scritches_content' | 'pet_request' | 'idle', Line[]>> = {
 crow: {
  scritches: [
   ['嘎！你摸到我藏起来的软毛了。', 'Caw! You found the fluff I keep hidden.'],
   ['摸摸可以，别告诉别的乌鸦我喜欢。', 'Scritches are fine. Just don’t tell the other crows I like them.'],
  ],
  scritches_content: [
   ['呼噜……这只手该放进我的宝物堆。', 'Rrr… This hand belongs in my treasure pile.'],
   ['我本来要酷一点的。算了，再摸摸。', 'I was going to play it cool. Oh well. Keep going.'],
   ['我数到第三根羽毛，就忘了数。', 'I got to the third feather and forgot how to count.'],
  ],
  pet_request: [
   ['手掌失踪案！有目击证鸟吗？', 'Case of the missing hand! Any bird witnesses?'],
   ['嘎，我捡到一只手。失主能摸摸我吗？', 'Caw! I found a hand. Could its owner pet me?'],
  ],
  idle: [
   ['我把硬币按面额分好了：闪的，和还没擦亮的。', 'I sorted my coins by value: shiny, and needs a polish.'],
   ['我没有黑眼圈。我整只鸟都是这个色号。', 'Those aren’t dark circles. That’s just my shade.'],
  ],
 },
 heron: {
  scritches: [
   ['……好，这边也归你摸。', '…All right. You can pet this side, too.'],
   ['嗯。那根羽毛正好翘了半天。', 'Mmm. That feather’s been sticking out all day.'],
  ],
  scritches_content: [
   ['……我宣布，这个脖子伸得值。', '…I declare that neck stretch well worth it.'],
   ['再这么舒服，我就要把脖子收成一团了。', 'Any cozier and I’ll tuck my whole neck into a ball.'],
   ['……刚才那声不是鱼。是我。', '…That noise wasn’t a fish. It was me.'],
  ],
  pet_request: [
   ['……麻烦等一下。这里还有半截脖子没摸到。', '…One moment. You missed half a neck.'],
   ['我把头送过来了。手可以不动。', 'I’ve brought my head over. Your hand can stay right there.'],
  ],
  idle: [
   ['鱼说让我别盯着它。我改盯水。鱼也在水里。', 'The fish asked me to stop staring. So I’m watching the water. The fish is in the water.'],
   ['今天不想伸脖子。上面的事，明天再说。', 'Not stretching my neck today. Whatever’s up there can wait until tomorrow.'],
  ],
 },
 gull: {
  scritches: [
   ['你这手法，值半根薯条！', 'That technique is worth half a fry!'],
   ['头顶这里！对，就是没沾盐的那边。', 'Right on top! Yep, the side without salt.'],
  ],
  scritches_content: [
   ['我宣布，今天摸摸和薯条并列第一！', 'I declare a tie for first place: scritches and fries!'],
   ['舒服得我连薯条都忘……等等，薯条呢？', 'So good I forgot all about my fr—wait, where are my fries?'],
   ['哼哼！要是翅膀能鼓掌，我就鼓给你听。', 'Mmm! If wings could clap, I’d give you an ovation.'],
  ],
  pet_request: [
   ['等等！我这个回头客还没领到摸摸呢！', 'Wait! This regular hasn’t had their scritches yet!'],
   ['你的手在外带吗？我能跟着拿一份摸摸吗？', 'Taking that hand to go? Can I get scritches to go, too?'],
  ],
  idle: [
   ['我没偷薯条。我在防止它受潮。', 'I didn’t steal the fry. I was keeping it from going soggy.'],
   ['我会数薯条。一、二、好吃。', 'I can count fries. One, two, delicious.'],
  ],
 },
 dove: {
  scritches: [
   ['咕。团子收到摸摸，会变得更圆哦。', 'Coo. Scritches make a dumpling even rounder.'],
   ['这边也咕一下？嗯，就是这里。', 'A little coo over here? Mmm, that’s the spot.'],
  ],
  scritches_content: [
   ['咕噜噜……我软到快要从脚上流下去了。', 'Coo-roo… I’m so soft I might melt right off my feet.'],
   ['好了，咕咕团子今天可以不用揉面了。', 'There. This coo dumpling’s had all the kneading it needs today.'],
   ['咕……耳朵没找到，但舒服找到了。', 'Coo… You didn’t find my ears, but you did find the good spot.'],
  ],
  pet_request: [
   ['咕？手走了，团子滚过来啦。', 'Coo? The hand left, so the dumpling rolled over.'],
   ['借我一下手嘛。团子只占一点点。', 'Could I borrow your hand? A dumpling takes up barely any room.'],
  ],
  idle: [
   ['今天领悟了一个道理：坐圆一点，就不容易倒。', 'Today’s discovery: the rounder I sit, the harder I am to tip over.'],
   ['咕了一声，等了半天。哦，没人欠我一个咕。', 'I cooed and waited. Oh. Nobody owes me a coo back.'],
   ['我不胖，是引力太大了。', 'I’m not fat. Gravity is just too strong.'],
   ['咕，我这是蓬松。你看，里面全是空气。', 'Coo. I’m fluffy, that’s all. It’s mostly air in here.'],
   ['我只是把脚收起来了。圆是姿势，不是体重。', 'I just tucked my feet in. Round is a pose, not a weight.'],
   ['我刚吃的是小米。「小」字作证。', 'I only had tiny seeds. The word “tiny” is my witness.'],
  ],
 },
 sparrow: {
  scritches: [
   ['啾！轻轻一下，我就蓬起来了。', 'Chirp! One little scritch and I’m all puffed up.'],
   ['摸到栗栗啦！还有一点没蓬开的毛。', 'You found Chestnut! And one feather that hasn’t fluffed yet.'],
  ],
  scritches_content: [
   ['啾……我现在是颗热乎乎的栗子。', 'Chirp… I’m a nice warm chestnut now.'],
   ['本来想蹦一下的。太舒服了，蹦不动。', 'I was going to hop. Too cozy now. Can’t do it.'],
   ['我把最软的羽毛都给你留着啦。', 'I saved all my softest feathers for you.'],
  ],
  pet_request: [
   ['手等一等！栗栗的腿比手短啦。', 'Wait up, hand! Chestnut’s legs are shorter than yours.'],
   ['啾！我到了。可以再摸一下我这颗栗子吗？', 'Chirp! Made it. Can this little chestnut have one more scritch?'],
  ],
  idle: [
   ['为什么叫小米？我每次都吃一大口。', 'You call those tiny seeds? Look how big a beakful I can take.'],
   ['我飞慢一点，是怕地上的小米来不及跟我打招呼。', 'I fly slowly so the millet down there has time to say hello.'],
  ],
 },
};
