namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private readonly DesktopMenu desktopMenu = new();
    private BirdSpriteWindow? menuBird;
    private static MenuChoice Split => MenuChoice.Divider;

    private void ShowBirdMenu(BirdSpriteWindow bird, Point at)
    {
        if (measurementMode || exiting || hidden || desktopMenu.IsOpen || !birds.Contains(bird)) return;
        StopPetChase();
        CancelStories();
        ResetClickBurst(bird.Motion);
        Action? run;
        menuBird = bird;
        try { run = desktopMenu.Choose(BirdMenu(bird), at); }
        finally { menuBird = null; }
        if (!exiting && !hidden && birds.Contains(bird)) run?.Invoke();
    }

    private void ShowTrayMenu(Point at)
    {
        if (exiting) return;
        StopPetChase();
        CancelStories();
        var run = desktopMenu.Choose(TrayMenu(), at);
        if (!exiting) run?.Invoke();
    }

    private void ShowHouseMenu(Button button, IReadOnlyList<MenuChoice> choices, BirdSpriteWindow? bird = null)
    {
        if (exiting || birdhouse is not { Visible: true } house) return;
        var run = desktopMenu.Choose(choices, button.PointToScreen(new Point(0, button.Height)), house);
        if (!exiting && birdhouse == house && (bird is null || birds.Contains(bird))) run?.Invoke();
    }

    private MenuChoice[] BirdMenu(BirdSpriteWindow bird) =>
    [
        new(ResidentName(bird), Icon: PaperIcon.Bird, Heading: true),
        .. ResidentActions.Interaction.Where(s => s.Action != ResidentAction.Gift && s.Includes(bird.Motion.Species))
            .Select(s => s.Action == ResidentAction.Pet ? ScritchesChoice(shortLabel: true) : ResidentChoice(bird, s)),
        .. (bird.Motion.Species == "heron" ? new MenuChoice[]
        {
            new(T("蟑螂", "Cockroach"), () => Command(bird, BirdTricks.Roach))
        } : []),
        .. (bird.Motion.Species == "sparrow" ? new MenuChoice[]
        {
            new(T("躲猫猫", "Peekaboo"), () => PlaySparrowPeek(bird))
        } : []),
        Split,
        .. ResidentActions.Movement.Select(s => ResidentChoice(bird, s)),
        Split,
        AddBirdChoice(),
        ResidentChoice(bird, ResidentActions.Management.Single(s => s.Action == ResidentAction.Remove)),
        Split,
        new(T("鸟舍…", "鳥舍…", "Birdhouse…"), () => OpenBirdhouse(birdId: bird.Motion.Id), Icon: PaperIcon.House),
        new(T("设置…", "設定…", "Settings…"), ShowSettings, Icon: PaperIcon.Settings)
    ];

    private MenuChoice[] TrayMenu()
    {
        if (measurementMode) return [new(T("结束内存测试", "結束記憶體測試", "Stop memory test"), ExitThread)];
        return
        [
            new(T("叫小鸟回来", "叫小鳥回來", "Show birds"), ShowBirds, Enabled: birds.Count > 0, Icon: PaperIcon.Recall),
            AddBirdChoice(),
            new(T("鸟舍…", "鳥舍…", "Birdhouse…"), ShowBirdhouse, Icon: PaperIcon.House),
            Split,
            ScritchesChoice(),
            new(T("专注模式", "Focus mode"), () => SetFocusMode(!focusMode), Checked: focusMode, Icon: PaperIcon.Perch),
            new(T("静音", "Mute"), ToggleMute, Checked: SaveFile.Read(Settings, "muted", false), Icon: PaperIcon.Call),
            new(T("暂时隐藏", "暫時隱藏", "Hide birds"), HideBirds, Enabled: birds.Count > 0 && !hidden),
            new(T("显示器", "顯示器", "Display"), Children: Screen.AllScreens.Select((screen, i) =>
                new MenuChoice(T($"显示器 {i + 1}", $"顯示器 {i + 1}", $"Display {i + 1}"),
                    () => ChangeDisplay(screen), Checked: screen.DeviceName == display.Name)).ToArray()),
            Split,
            new(T("设置…", "設定…", "Settings…"), ShowSettings, Icon: PaperIcon.Settings),
            .. (Program.LocalPreview ? new[] { GreetingPreviewMenu() } : []),
            .. (LocalReminderPreview.Enabled ? ReminderPreviewMenu() : []),
            .. (availableUpdate is null && portableResult?.Update is null ? Array.Empty<MenuChoice>() : new MenuChoice[]
            {
                new(T("有新版本…", "有新版本…", "Update available…"), OpenUpdateSettings)
            }),
            new(T("重启 Birdblob", "重新啟動 Birdblob", "Restart Birdblob"), Restart),
            Split,
            new(T("退出 Birdblob", "結束 Birdblob", "Quit Birdblob"), ExitThread)
        ];
    }

    private MenuChoice AddBirdChoice() => new(
        CanInvite ? T("添加小鸟", "Add a bird") :
            T($"添加小鸟（{SaveFile.MaxBirds} / {SaveFile.MaxBirds}，已满）", $"Add a bird ({SaveFile.MaxBirds} / {SaveFile.MaxBirds})"),
        Children: InviteChoices(Add), Enabled: CanInvite, Icon: PaperIcon.Add);

    private MenuChoice[] InviteChoices(Action<string> invite) =>
        SaveFile.Species.Select(species => new MenuChoice(SpeciesName(species), () => invite(species),
            Enabled: CanInvite, Icon: PaperIcon.Bird)).ToArray();

    private MenuChoice ScritchesChoice(bool shortLabel = false) =>
        new(shortLabel ? petMode ? T("结束摸摸", "End scritches") : T("摸摸", "Pet") : T("摸摸模式", "Scritches mode"),
            () => SetPetMode(!petMode), Checked: petMode, Icon: PaperIcon.Pet);

    private MenuChoice FeedChoice(BirdSpriteWindow bird)
    {
        var choices = new List<MenuChoice>();
        if (bird.Motion.Species is "crow" or "gull")
        {
            choices.Add(new(T("拿根薯条", "拿根薯條", "Pick up a fry"), () => PrepareFries(bird), Enabled: items.Lure is null, Icon: PaperIcon.Feed));
            choices.Add(new(T("直接放薯条", "直接放薯條", "Drop fries"), () => DropNear(bird, "fries")));
            if (bird.Motion.Species == "crow") choices.Add(Split);
        }
        choices.AddRange(ItemCatalog.Shared.Foods.Where(food => food.Id != "fries" && food.EdibleBy.Contains(bird.Motion.Species))
            .Select(food => new MenuChoice(T(food.Zh, food.Tw, food.En), () => DropNear(bird, food.Id))));
        return new(T("喂食", "餵食", "Feed"), Children: choices, Icon: PaperIcon.Feed);
    }

    private MenuChoice ResidentChoice(BirdSpriteWindow bird, ResidentActionSpec spec)
    {
        var title = spec.Label(T);
        return spec.Action switch
        {
            ResidentAction.Feed => FeedChoice(bird),
            ResidentAction.Pet => Direct(() => PetBird(bird)),
            ResidentAction.Call => Direct(() => CallBird(bird)),
            ResidentAction.Greet => Direct(() => GreetBird(bird)),
            ResidentAction.Peek => Motion("neck_extend"),
            ResidentAction.Stretch => Motion("neck_super_extend"),
            ResidentAction.Shiny => Direct(() => DropNear(bird,
                ItemCatalog.Shared.PickTreasure(Collection, itemRandom.NextDouble(), favorNew: false))),
            ResidentAction.Fries => Direct(() => DropNear(bird, "fries")),
            ResidentAction.Gift => Direct(() => AcceptGift(bird)),
            ResidentAction.Walk => Motion("walk"),
            ResidentAction.Hop => Motion("hop"),
            ResidentAction.Fly => Motion("fly"),
            ResidentAction.Crouch => Motion("crouch_down"),
            ResidentAction.Rest => Motion("sleep"),
            ResidentAction.Recall => Direct(() => Recall(bird)),
            ResidentAction.Roam when focusMode => new(T("退出专注后可调整活动范围", "Leave Focus mode to change roaming"), Enabled: false, Icon: spec.Icon),
            ResidentAction.Roam => new(title, Children:
            [
                Roam("bottom", T("只在底部", "只在底部", "Bottom only")),
                Roam("nearby", T("落脚点附近", "落腳點附近", "Near perch")),
                Roam("desktop", T("整个桌面", "整個桌面", "Whole desktop"))
            ], Icon: spec.Icon),
            ResidentAction.Rename => Direct(() => RenameBirdDialog(bird)),
            ResidentAction.ChangeSpecies => new(title, Children: SaveFile.Species.Select(key =>
                new MenuChoice(SpeciesName(key), () => ChangeSpecies(bird, key),
                    Enabled: key != bird.Motion.Species, Checked: key == bird.Motion.Species)).ToArray()),
            ResidentAction.Remove => Direct(() => Remove(bird)),
            _ => throw new ArgumentOutOfRangeException(nameof(spec))
        };

        MenuChoice Direct(Action command) => new(title, command, Icon: spec.Icon);
        MenuChoice Motion(string action) => Direct(() => Command(bird, action));
        MenuChoice Roam(string id, string label) => new(label, () => SetRoaming(bird, id), Checked: bird.Motion.Roaming == id);
    }

    private MenuChoice[] FlockActions() =>
    [
        ScritchesChoice(),
        new(T("分享零食", "分享零食", "Share a snack"), Children: ItemCatalog.Shared.Foods.Select(food =>
            new MenuChoice(T(food.Zh, food.Tw, food.En), () =>
            {
                var recipient = birds.Find(b => b.Motion.Species == food.Species)
                    ?? birds.Find(b => food.EdibleBy.Contains(b.Motion.Species));
                if (recipient is null && CanInvite)
                {
                    Add(food.Species);
                    recipient = birds.Find(b => b.Motion.Species == food.Species);
                }
                if (recipient is not null) DropNear(recipient, food.Id);
            })).ToArray(), Icon: PaperIcon.Feed),
        new(T("放一件亮晶晶", "放一件亮晶晶", "Drop a shiny"), DropShiny, Icon: PaperIcon.Sparkle),
        new(T("全部改为附近活动", "全部改為附近活動", "Let all explore nearby"), () =>
        {
            foreach (var bird in birds) SetRoaming(bird, "nearby", persist: false);
            Save();
        }, Enabled: birds.Count > 0 && !focusMode)
    ];

}
