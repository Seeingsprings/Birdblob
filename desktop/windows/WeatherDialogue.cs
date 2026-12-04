using System.Globalization;

namespace Birdblob.Windows;

internal static class WeatherDialogue
{
    internal static string[] Answer(WeatherCity city, WeatherDay day, string species, bool english)
    {
        string L(string zh, string en) => english ? en : zh;
        string Temp(double value) => Math.Round(value).ToString("0", CultureInfo.InvariantCulture) + "°C";
        var condition = day.Condition switch
        {
            WeatherCondition.Clear => L("晴", "clear"),
            WeatherCondition.Cloudy => L("有云", "cloudy"),
            WeatherCondition.Fog => L("有雾", "foggy"),
            WeatherCondition.Rain => L("有雨", "rainy"),
            WeatherCondition.Snow => L("有雪", "snowy"),
            _ => L("有雷雨", "thundery")
        };
        var summary = L($"{city.Name}今天{condition}，最高{Temp(day.High)}，最低{Temp(day.Low)}。",
            $"{city.Name} today: {condition}, with a high of {Temp(day.High)} and a low of {Temp(day.Low)}.");

        var tips = new List<string>(3);
        if (day.Condition == WeatherCondition.Rain || day.RainChance >= 50)
            tips.Add(L("出门带把伞", "Take an umbrella"));
        if (day.Uv >= 3)
            tips.Add(L(tips.Count == 0 ? "出门记得防晒" : "也记得防晒", tips.Count == 0 ? "Wear sun protection" : "wear sun protection too"));
        if (day.Condition == WeatherCondition.Thunder)
            tips.Add(L("听见雷声先到室内躲一躲", "head indoors if you hear thunder"));
        else if (day.Condition == WeatherCondition.Snow)
            tips.Add(L("雨雪天路滑，慢慢走", "walk carefully on slippery paths"));
        else if (day.Condition == WeatherCondition.Fog)
            tips.Add(L("雾里看不远，路上慢一点", "take it slow in the fog"));
        var joined = string.Join(english ? "; " : "；", tips);
        var tip = tips.Count == 0
            ? day is { RainChance: not null, Uv: not null }
                ? L("出门可以带点水，回来再和我聊聊。", "Take some water if you’re heading out. Tell me about it when you’re back.")
                : L("我没查全出门提醒，走前再看一眼当地预报吧。", "I’m missing a few details. Check the local forecast before you head out.")
            : english
                ? char.ToUpperInvariant(joined[0]) + joined[1..] + "."
                : joined + "。";

        var reaction = (species, day.Condition) switch
        {
            ("heron", WeatherCondition.Rain) => L("滴答……我爱听雨打水面。等雨小一点，我再把脚伸出去。", "Pitter-patter… I like listening by the water. I’ll stick a foot out when it lets up."),
            ("heron", WeatherCondition.Snow or WeatherCondition.Thunder) => L("水边有点闹。等它安静下来，我再把长脖子伸出去。", "It’s a bit loud by the water. I’ll stick my long neck out when it settles down."),
            ("heron", _) when day.High >= 32 => L("太晒了，我找片树荫。小鱼路过的话，请装作没看见我。", "Too sunny. I’ll find some shade. Little fish, please pretend you can’t see me."),
            ("heron", _) => L("喜欢。今天在水边站着，连倒影都不想说话。", "I like it. I’ll stand by the water. Even my reflection feels quiet today."),
            ("gull", WeatherCondition.Rain) => L("落几滴雨我不怕，先把薯条藏到翅膀底下！", "A few drops don’t bother me. Quick, tuck the fries under my wing!"),
            ("gull", WeatherCondition.Fog) => L("这雾我熟！看不见码头，闻得到薯条就行。", "I know this fog! As long as I can still smell the fries."),
            ("gull", WeatherCondition.Snow or WeatherCondition.Thunder) => L("今天码头歇业！我把薯条带回来，咱们窝里吃。", "Pier’s closed today! I’ll bring the fries back and we can eat inside."),
            ("gull", _) when day.High >= 32 => L("我去有风的地方站，给薯条也留一小块阴凉。", "I’m finding a breeze and saving a tiny patch of shade for my fries."),
            ("gull", _) => L("喜欢！这就是适合去码头遛薯条的天气。", "Love it! Perfect weather to take a fry for a walk on the pier."),
            ("dove", WeatherCondition.Rain or WeatherCondition.Fog or WeatherCondition.Snow or WeatherCondition.Thunder) =>
                L("咕……我先在屋檐下缩成一颗干团子。", "Coo… I’ll tuck myself under the eaves like a little dry dumpling."),
            ("dove", _) when day.High >= 32 => L("太阳有点烫。咕，我去树荫下当一颗凉团子。", "Sun’s a bit hot. Coo. Time to be a cool little dumpling in the shade."),
            ("dove", _) => L("咕，好舒服。选一块有太阳的地方，给旁边也留个座。", "Coo, lovely. I’ll find a sunny spot and save you a seat."),
            ("sparrow", WeatherCondition.Rain or WeatherCondition.Snow or WeatherCondition.Thunder) =>
                L("外头一滴水就有我眼睛那么大！我先钻到叶子底下。", "Those drops are as big as my eyes! I’m going under this leaf."),
            ("sparrow", _) when day.High < 10 => L("有点凉。啾，把自己蓬成小毛球就不冷啦。", "A bit chilly. Chirp. I’ll puff up into a tiny fluff ball."),
            ("sparrow", _) when day.High >= 32 => L("小脚有点烫，我要一边蹦去阴凉处，一边找小米。", "My feet are hot! I’m hopping into the shade and looking for millet on the way."),
            ("sparrow", _) => L("喜欢喜欢！跳三下就出发，路上看看有没有小米。", "I love it! Three hops and I’m off to look for millet."),
            ("crow", WeatherCondition.Snow or WeatherCondition.Thunder) => L("亮晶晶先寄存在外面。嘎，我在屋里等它们。", "The shinies can stay out there for now. Caw. I’ll wait inside."),
            ("crow", WeatherCondition.Rain) => L("雨停了，水洼就会变成好多亮晶晶的小镜子！我先等一等。", "When the rain stops, the puddles turn into tiny mirrors! I can wait."),
            ("crow", _) when day.High >= 32 => L("嘎，好热。今天只找阴凉处的亮晶晶。", "Caw, it’s hot. Today I’m only looking for shinies in the shade."),
            _ => L("我喜欢！今天的亮晶晶肯定比昨天还亮，嘎。", "I like it! I bet today’s shinies are shinier than yesterday’s. Caw.")
        };
        return [summary, tip, reaction];
    }
}
