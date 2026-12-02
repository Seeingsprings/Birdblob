namespace Birdblob.Windows;

internal enum ResidentAction
{
    Feed, Pet, Call, Greet, Peek, Stretch, Shiny, Fries, Gift,
    Walk, Hop, Fly, Crouch, Rest, Recall, Roam, Rename, ChangeSpecies, Remove
}

internal sealed record ResidentActionSpec(ResidentAction Action, string Zh, string Tw, string En, PaperIcon Icon = PaperIcon.None,
    bool Picker = false, string? Species = null)
{
    public bool Includes(string species) => Species is null || Species == species;
    public string Label(Func<string, string, string, string> t) => t(Zh, Tw, En);
}

internal static class ResidentActions
{
    public static readonly ResidentActionSpec[] Interaction =
    [
        new(ResidentAction.Feed, "喂食", "餵食", "Feed", PaperIcon.Feed, Picker: true),
        new(ResidentAction.Pet, "摸摸", "摸摸", "Pet", PaperIcon.Pet),
        new(ResidentAction.Call, "叫一声", "叫一聲", "Call", PaperIcon.Call),
        new(ResidentAction.Greet, "打个招呼", "打個招呼", "Say hello", PaperIcon.Bird),
        new(ResidentAction.Peek, "探头", "探頭", "Peek", PaperIcon.Bird, Species: "heron"),
        new(ResidentAction.Stretch, "超长脖子", "超長脖子", "Extra tall", PaperIcon.Bird, Species: "heron"),
        new(ResidentAction.Shiny, "放一件亮晶晶", "放一件亮晶晶", "Drop a shiny", PaperIcon.Sparkle, Species: "crow"),
        new(ResidentAction.Fries, "放薯条", "放薯條", "Drop fries", PaperIcon.Feed, Species: "gull"),
        new(ResidentAction.Gift, "收下礼物", "收下禮物", "Accept gift", PaperIcon.Sparkle)
    ];

    public static readonly ResidentActionSpec[] Movement =
    [
        new(ResidentAction.Walk, "走走", "走走", "Walk"),
        new(ResidentAction.Hop, "蹦一下", "蹦一下", "Hop"),
        new(ResidentAction.Fly, "飞一圈", "飛一圈", "Fly"),
        new(ResidentAction.Crouch, "蹲一下", "蹲一下", "Crouch"),
        new(ResidentAction.Rest, "休息一会儿", "休息一下", "Rest"),
        new(ResidentAction.Recall, "回到屏幕底部", "回到螢幕底部", "Recall to bottom", PaperIcon.Recall),
        new(ResidentAction.Roam, "活动范围", "活動範圍", "Roaming range", PaperIcon.Perch, Picker: true)
    ];

    public static readonly ResidentActionSpec[] Management =
    [
        new(ResidentAction.Rename, "改昵称…", "改暱稱…", "Rename…"),
        new(ResidentAction.ChangeSpecies, "换鸟种", "換鳥種", "Change species", Picker: true),
        new(ResidentAction.Remove, "移除这只鸟", "移除這隻鳥", "Remove this bird", PaperIcon.Remove)
    ];
}
