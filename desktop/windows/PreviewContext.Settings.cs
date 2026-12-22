using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private void ShowSettings() => ShowSettings(visualSettingsSection);

    private void ShowSettings(int section, Func<Form, StartupControls?>? startupControls = null)
    {
        if (settingsVisible || (measurementMode && measurementPanel != "settings")) return;
        StopPetChase();
        var target = birdhouse is { Visible: true } house ? DisplayTarget.From(Screen.FromControl(house)) : display;
        var sizeHint = narrowVisual ? new Size(420, 465) : new Size(656, 467);
        var panel = PixelUi.Window(T("Birdblob 设置", "Birdblob 設定", "Birdblob settings"), sizeHint, target, LargeUi);
        panel.Icon = icon;
        using var ownedPanel = measurementMode ? null : panel;
        var deck = new SettingsDeck(T("分类", "分類", "Category"), LargeUi);
        panel.Controls.Add(deck);
        TableLayoutPanel layout = null!;
        var volume = Percent("volume", .2, T("音量", "音量", "Volume"));
        var mute = Toggle("muted", T("静音", "靜音", "Mute"), false);
        var autoCalls = Toggle("autoCalls", T("允许小鸟自行叫声", "允許小鳥自行鳴叫", "Allow automatic calls"), true);
        var callNotes = Toggle("callNotes", T("显示鸟鸣音符", "顯示鳥鳴音符", "Show notes when birds call"), true);
        var foodFrequency = Frequency(shiny: false);
        var shinyFrequency = Frequency(shiny: true);
        var bubbleFrequencyLabel = T("气泡频率", "Bubble frequency");
        var bubbleFrequency = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = bubbleFrequencyLabel };
        bubbleFrequency.Items.AddRange([T("关闭", "Off"), T("偶尔", "Occasional"), T("正常", "Normal"), T("经常", "Frequent")]);
        bubbleFrequency.SelectedIndex = (int)AmbientBubbles.Read(Settings);
        PixelUi.SizePicker(bubbleFrequency, 148);
        var bubbles = Toggle("bubbles", T("显示气泡", "顯示氣泡", "Show speech bubbles"), true);
        var top = Toggle("alwaysOnTop", T("小鸟保持置顶", "小鳥保持置頂", "Keep birds on top"), true);
        var needs = Toggle("needsEnabled", T("开启小鸟意愿（可选）", "開啟小鳥意願（選用）", "Enable bird intentions (optional)"), false);
        var greetingCategories = ContextGreetings.ReadCategories(Settings);
        var solarTerms = CalendarOption(CalendarGreetingCategories.SolarTerms, T("中国节气", "Chinese solar terms"));
        var mainlandHolidays = CalendarOption(CalendarGreetingCategories.MainlandHolidays, T("中国大陆假日", "Mainland Chinese holidays"));
        var westernHolidays = CalendarOption(CalendarGreetingCategories.WesternHolidays, T("西方节日", "Western holidays"));
        var large = Toggle("largeUi", T("放大界面和气泡文字", "放大介面和氣泡文字", "Larger interface and bubble text"),
            SaveFile.Read(Settings, "uiSize", "standard") == "large");
        var size = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
        size.Items.AddRange(["2×", "3×", "4×"]);
        size.SelectedIndex = Math.Clamp(SaveFile.Read(Settings, "scale", 3), 2, 4) - 2;
        PixelUi.SizePicker(size);
        var activity = Percent("activity", .6, T("活动程度", "活動程度", "Activity"));
        var avoidPointer = Toggle(AvoidPointerKey, T("小鸟避开鼠标", "小鳥避開滑鼠", "Birds give the pointer space"), false);
        var avoidCaret = Toggle(AvoidCaretKey, T("小鸟避开输入光标", "小鳥避開輸入游標", "Birds give the text cursor space"), false);
        var strength = Percent("fallStrength", .5, T("下落力度", "下落力道", "Fall strength"));
        var bounce = Percent("fallBounce", BirdMotion.DefaultFallBounce, T("落地回弹", "落地回彈", "Fall bounce"));
        var screens = Screen.AllScreens;
        var monitor = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
        monitor.Items.AddRange(screens.Select((_, i) => (object)T($"显示器 {i + 1}", $"顯示器 {i + 1}", $"Display {i + 1}")).ToArray());
        monitor.SelectedIndex = Math.Max(0, Array.FindIndex(screens, screen => screen.DeviceName == display.Name));
        PixelUi.SizePicker(monitor, 148);
        string[] languages = ["zh-CN", "en"];
        var language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        language.Items.AddRange(["简体中文", "English"]);
        language.SelectedIndex = Math.Max(0, Array.IndexOf(languages, Language));
        language.SelectedIndexChanged += (_, _) => UpdateCalendarOptions();
        UpdateCalendarOptions();
        PixelUi.SizePicker(language, 148);
        Section(T("外观与显示", "外觀與顯示", "Appearance and display"), T("给小鸟留一个舒服的角落。", "給小鳥留一個舒服的角落。", "Set aside a little corner for the birds."));
        foreach (var option in new[] { bubbles, top, large }) Span(option);
        Row(T("小鸟大小", "小鳥大小", "Bird size"), size);
        Row(T("显示器", "顯示器", "Display"), monitor);
        Row(T("语言", "語言", "Language"), language);
        var startup = (startupControls ?? BuildStartupControls)(panel);
        if (startup is not null)
            Row(T("开机自启动", "開機自動啟動", "Start with Windows"), startup.View);
        Section(T("声音", "聲音", "Sound"), T("轻一点，或安静地陪你。", "輕一點，或安靜地陪你。", "A little birdsong, or a little quiet."));
        Row(T("音量", "音量", "Volume"), volume);
        Row(T("试听", "試聽", "Sound preview"), BuildVoicePreview(panel, volume, mute));
        foreach (var option in new[] { mute, autoCalls, callNotes }) Span(option);
        Section(T("陪伴", "陪伴", "Company"), T("按自己喜欢的方式相处。", "按自己喜歡的方式相處。", "Keep company your way."));
        Row(bubbleFrequencyLabel, bubbleFrequency);
        Note(T("偶尔：3–5 分钟；正常：90–150 秒；经常：30–60 秒。主动互动和定时问候照常。",
            "Occasional: 3–5 min. Normal: 90–150 sec. Frequent: 30–60 sec. Replies and scheduled greetings still appear."));
        Row(T("自动出现食物", "自動出現食物", "Automatic food"), foodFrequency);
        Row(T("自动出现亮晶晶", "自動出現亮晶晶", "Automatic shinies"), shinyFrequency);
        Note(T("只影响自动掉落；亮晶晶由小黑发现。手动喂食和薯条照常。",
            "只影響自動掉落；亮晶晶由小黑發現。手動餵食和薯條照常。",
            "Only affects automatic drops. Crow finds shinies. Hand feeding and fries work as usual."));
        Span(needs);
        Note(T("开启后，小鸟会按各自的喜好活动，偶尔用气泡表示想吃东西、被摸摸、出去走走或休息。不回应也没有惩罚。",
            "開啟後，小鳥會按各自的喜好活動，偶爾用氣泡表示想吃東西、被摸摸、出去走走或休息。不回應也沒有懲罰。",
            "Birds follow their own preferences and may ask for food, scritches, a walk or a rest. There’s no penalty for ignoring a request."));
        Note(T("小鸟在桌面陪伴你时，大约每半小时会轮流提醒你喝水、起来走走或放松眼睛。关闭气泡时不会提醒。",
            "小鳥在桌面陪伴你時，大約每半小時會輪流提醒你喝水、起來走走或放鬆眼睛。關閉氣泡時不會提醒。",
            "About every half hour together, a bird may suggest water, a stretch or resting your eyes. Turning off bubbles silences these reminders."));
        var calendarOptions = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1 };
        foreach (var option in new[] { solarTerms, mainlandHolidays, westernHolidays }) PixelUi.Stack(calendarOptions, option);
        Row(T("节日和节气问候", "Holiday greetings"), calendarOptions);
        Note(T("可多选，按电脑日期离线问候。", "Uses your computer’s date offline."));
        Section(T("移动与下落", "移動與下落", "Movement and landing"), T("调整活动和落地手感。", "調整活動和落地手感。", "Find a pace and landing that feel right."));
        Row(T("活动程度 (%)", "活動程度 (%)", "Activity (%)"), activity);
        Span(avoidPointer);
        Span(avoidCaret);
        Note(T("鼠标在小鸟身边停一会儿，它会在自己的活动范围内挪开一点。",
            "滑鼠在小鳥身邊停一會兒，牠會在自己的活動範圍內挪開一點。",
            "Birds step aside within their roaming range when the pointer lingers nearby."));
        Row(T("下落力度 (%)", "下落力道 (%)", "Fall strength (%)"), strength);
        Row(T("落地回弹 (%)", "落地回彈 (%)", "Fall bounce (%)"), bounce);
        Note(T("想看清桌面上的回弹？右键小鸟，选择「活动范围 → 只在底部」，再把小鸟拖到高处松手。",
            "想看清桌面上的回彈？在小鳥上按滑鼠右鍵，選擇「活動範圍 → 只在底部」，再把小鳥拖到高處放開。",
            "For a clearer bounce on the desktop, right-click a bird, choose Roaming range > Bottom only, then drag it up and let go."));
        Span(PixelUi.TextLine(T("试落一下", "試落一下", "Drop preview"), heading: true));
        Span(BuildFallPreview(layout.Parent!, strength, bounce));
        Section(T("游戏进度", "遊戲進度", "Game progress"), T("进度会自动保存在这台电脑上。", "進度會自動儲存在這台電腦上。", "Progress is saved automatically on this computer."));
        var progressActions = PreviewContext.Row();
        var reset = Button(progressActions, T("重置进度…", "重置進度…", "Reset progress…"), () =>
        {
            if (!measurementMode && ConfirmResetProgress(panel)) panel.DialogResult = DialogResult.Retry;
        });
        Span(progressActions);
        Note(T("想从头养鸟，可以重置游戏进度。已保存的设置会保留。", "想從頭養鳥，可以重置遊戲進度。已儲存的設定會保留。",
            "Reset progress to start over with your birds. Your saved preferences stay the same."));
        Section(T("更新", "更新", "Updates"), T("当前版本：", "目前版本：", "Current version: ") +
            (updater?.Version ?? WindowsUpdates.BuildVersion));
        var autoUpdateChecks = Toggle(AutoCheckKey, T("自动检查更新", "自動檢查更新", "Automatically check for updates"), true);
        if (updater is not null)
        {
            Span(autoUpdateChecks);
            Span(BuildUpdateControls(panel));
        }
        else if (CanCheckPortableUpdates)
        {
            Span(autoUpdateChecks);
            Span(BuildPortableUpdateControls());
        }
        else
            Note(T("安装版支持检查更新。此版本需要手动下载新版。", "安裝版支援檢查更新。此版本須手動下載新版。",
                "The installer edition checks for updates. This copy is updated by downloading a new version."));
        var actions = PreviewContext.Row();
        actions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        actions.FlowDirection = FlowDirection.RightToLeft;
        actions.Dock = DockStyle.Bottom; actions.Padding = new Padding(12, 5, 12, 6);
        actions.BackColor = PixelUi.Paper;
        var accept = Button(actions, T("保存设置", "儲存設定", "Save settings"), () =>
        {
            if (startup?.Confirm() != false) panel.DialogResult = DialogResult.OK;
        });
        var cancel = Button(actions, T("取消", "取消", "Cancel"), () => panel.DialogResult = DialogResult.Cancel);
        panel.Controls.Add(actions);
        panel.AcceptButton = accept; panel.CancelButton = cancel;
        PixelUi.Style(panel);
        accept.BackColor = PixelUi.Sage;
        reset.ForeColor = PixelUi.RemoveInk;
        deck.OpenSection(Math.Clamp(section, 0, UpdateSection));
        if (measurementMode) { settingsVisible = true; ShowMeasurementForm(panel); return; }
        settingsVisible = true;
        DialogResult result;
        settingsPanel = panel;
        try { result = birdhouse is { Visible: true } owner ? panel.ShowDialog(owner) : panel.ShowDialog(); }
        finally { settingsVisible = false; settingsPanel = null; }
        if (result == DialogResult.Retry) { ResetProgress(); return; }
        if (result != DialogResult.OK) return;
        var previous = (JsonObject)Settings.DeepClone();
        var newLanguage = languages[language.SelectedIndex];
        var newSize = size.SelectedIndex + 2;
        var redraw = newLanguage != Language || newSize != SaveFile.Read(Settings, "scale", 3) ||
            bubbles.Checked != SaveFile.Read(Settings, "bubbles", true) || top.Checked != SaveFile.Read(Settings, "alwaysOnTop", true)
            || large.Checked != (SaveFile.Read(Settings, "uiSize", "standard") == "large");
        Settings["volume"] = (double)volume.Value / 100;
        Settings["muted"] = mute.Checked;
        Settings["autoCalls"] = autoCalls.Checked;
        Settings["callNotes"] = callNotes.Checked;
        Settings[AmbientBubbles.Setting] = ((BubbleFrequency)bubbleFrequency.SelectedIndex).ToString().ToLowerInvariant();
        var food = (DropFrequency)foodFrequency.SelectedIndex;
        var shiny = (DropFrequency)shinyFrequency.SelectedIndex;
        Settings["foodDropFrequency"] = AmbientDrops.Key(food);
        Settings["shinyDropFrequency"] = AmbientDrops.Key(shiny);
        Settings["autoTreasure"] = shiny != DropFrequency.Off; // The saved preference also makes sense in rc.10.
        Settings["bubbles"] = bubbles.Checked;
        Settings["alwaysOnTop"] = top.Checked;
        Settings["needsEnabled"] = needs.Checked;
        var selectedCategories =
            (solarTerms.Checked ? CalendarGreetingCategories.SolarTerms : CalendarGreetingCategories.None) |
            (mainlandHolidays.Checked ? CalendarGreetingCategories.MainlandHolidays : CalendarGreetingCategories.None) |
            (westernHolidays.Checked ? CalendarGreetingCategories.WesternHolidays : CalendarGreetingCategories.None);
        ContextGreetings.WriteCategories(Settings, selectedCategories);
        Settings.Remove("careReminders");
        Settings["uiSize"] = large.Checked ? "large" : "standard";
        Settings["activity"] = (double)activity.Value / 100;
        Settings[AvoidPointerKey] = avoidPointer.Checked;
        Settings[AvoidCaretKey] = avoidCaret.Checked;
        Settings["fallStrength"] = (double)strength.Value / 100;
        Settings["fallBounce"] = (double)bounce.Value / 100;
        Settings["scale"] = newSize;
        Settings["language"] = newLanguage;
        if (updater is not null || CanCheckPortableUpdates) Settings[AutoCheckKey] = autoUpdateChecks.Checked;
        if (!Save()) { data["settings"] = previous; return; }
        if (!AutoCheckEnabled) ClearUpdateNotice();
        startup?.Save();
        SyncAmbientSpeech();
        if (!bubbles.Checked || selectedCategories != greetingCategories || newLanguage != SaveFile.Read(previous, "language", "zh-CN"))
            ClearContextGreeting(ContextGreetings.Kind.Calendar);
        if (!bubbles.Checked) ClearContextGreeting(ContextGreetings.Kind.Night);
        if (needs.Checked != SaveFile.Read(previous, "needsEnabled", false)) company.ResetNeeds();
        if (!bubbles.Checked) company.BubblesOff();
        else if (redraw) company.ClearFeedback();
        foreach (var motion in motions) ConfigureMotion(motion);
        if (mute.Checked || volume.Value == 0) audio.Stop();
        if (!callNotes.Checked) foreach (var bird in birds) bird.ClearCallNote();
        if (!autoCalls.Checked)
        {
            ambient.Clear();
            if (coo?.Automatic == true && cooBird is { } bird) StopVoice(bird);
            foreach (var other in birds.Where(b => b.Motion.AutomaticCall))
            { StopVoice(other); other.Motion.Start("idle"); }
        }
        var newScreen = screens[Math.Max(0, monitor.SelectedIndex)];
        if (redraw)
        {
            foreach (var bird in birds) bird.Motion.PlaceForDisplayChange();
            DiscardBirdhouse();
        }
        if (DisplayTarget.From(newScreen) != display) ChangeDisplay(newScreen);
        else if (redraw) RebuildWindows();

        CheckBox Toggle(string key, string name, bool fallback)
        {
            return Option(name, SaveFile.Read(Settings, key, fallback));
        }
        CheckBox CalendarOption(CalendarGreetingCategories category, string name) => Option(name, (greetingCategories & category) != 0);
        static CheckBox Option(string name, bool enabled) =>
            new() { Checked = enabled, AutoSize = true, Text = name, AccessibleName = name, Margin = new(0, 5, 0, 5) };
        void UpdateCalendarOptions() => solarTerms.Visible = mainlandHolidays.Visible = language.SelectedIndex == 0;
        ComboBox Frequency(bool shiny)
        {
            var picker = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = shiny
                ? T("自动出现亮晶晶", "自動出現亮晶晶", "Automatic shinies")
                : T("自动出现食物", "自動出現食物", "Automatic food") };
            picker.Items.AddRange([T("关闭", "關閉", "Off"), T("偶尔", "偶爾", "Occasionally"),
                T("正常", "正常", "Normal"), T("经常", "經常", "Often")]);
            picker.SelectedIndex = (int)AmbientDrops.Read(Settings, shiny);
            PixelUi.SizePicker(picker, 148);
            return picker;
        }
        PercentSlider Percent(string key, double fallback, string name) =>
            new((int)Math.Round(Math.Clamp(SaveFile.Read(Settings, key, fallback), 0, 1) * 100), name);
        void Section(string name, string note) => layout = deck.AddSection(name, note);
        void Span(Control control) => PixelUi.Stack(layout, control);
        void Note(string text)
        {
            var page = layout;
            var label = PixelUi.TextLine(text);
            label.Margin = new(0, 0, 0, 10);
            void Fit() => label.MaximumSize = new(Math.Max(1, page.ClientSize.Width - page.Padding.Horizontal - PixelUi.Px(page, 20)), 0);
            page.SizeChanged += (_, _) => Fit();
            Span(label);
            if (page.Width > 0) Fit();
        }
        void Row(string name, Control control)
        {
            var group = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1, Margin = new(0, 4, 0, 6) };
            group.ColumnStyles.Add(new(SizeType.Percent, 100));
            PixelUi.Stack(group, PixelUi.TextLine(name, heading: true));
            group.Controls.Add(control, 0, group.RowCount++);
            Span(group);
        }
    }
}
