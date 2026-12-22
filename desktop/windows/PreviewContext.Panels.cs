using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Timer = System.Windows.Forms.Timer;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private Form? measurementForm;

    private Form CreatePanel(string title, Size size)
    {
        var panel = new Form { Text = title, Icon = icon, ClientSize = size, MinimumSize = new(350, 225), BackColor = PixelUi.Paper, ForeColor = PixelUi.Ink,
            StartPosition = FormStartPosition.CenterScreen, MinimizeBox = false, MaximizeBox = false, KeyPreview = true };
        PixelUi.Prepare(panel, SaveFile.Read(Settings, "uiSize", "standard") == "large", display.Dpi);
        panel.KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) panel.Close(); };
        return panel;
    }

    private Control BuildFieldNotes(BirdhouseView view)
    {
        var scroll = PixelUi.ScrollPage(out var page, 0);
        scroll.BackColor = PixelPaper.Cream;
        var text = new List<Label>();
        Card(T("小小鸟团子，陪在你身边。", "小小鳥糰子，陪在你身邊。", "Little blobs by your side."),
            T("挑一件小事试试，或者就一起坐一会儿。", "挑一件小事試試，或者就一起坐一會兒。", "Try a little activity, or just sit together."), banner: true);
        Card(T("打个招呼，顺便喂点零食", "打個招呼，順便餵點零食", "Say hello and share a snack"),
            T("左键轻点打招呼，按住就能拖动。快点三下可以摸摸；点到第六下，小鸟会在原地俏皮地回一句。小黑和小鸥都爱薯条：在「喂食」里拿一根，拖给它们追，看谁先抢到。",
              "左鍵輕點打招呼，按住就能拖動。快點三下可以摸摸；點到第六下，小鳥會在原地俏皮地回一句。小黑和小鷗都愛薯條：在「餵食」裡拿一根，拖給牠們追，看誰先搶到。",
              "Click to say hello or hold to drag. Three quick taps pet a bird; on the sixth it stays put and makes a playful remark. Crow and Gull love fries: pick one up under Feed and let them race for it."));
        Card(T("把亮晶晶和听过的话留下", "把亮晶晶和聽過的話留下", "Keep the shinies and the things they say"),
            T("小黑捡到的宝物会放进收藏。在图鉴里点一条听过的话，小鸟就会再说一次。切到「全部台词」，也可以点还没听过的话让小鸟预演。预演不解锁台词、不加亲密度，也不改问候记录。",
              "小黑撿到的寶物會放進收藏。在圖鑑裡點一條聽過的話，小鳥就會再說一次。切到「全部台詞」，也可以點還沒聽過的話讓小鳥預演。預演不解鎖台詞、不加親密度，也不改問候記錄。",
              "Find Crow’s treasures on its shelf. Click a heard line to hear your bird say it again. In All lines, click an unheard line to let the bird preview it. Previews don’t unlock lines, earn affection, or change greeting history."), links: true);
        Card(T("没空回应也没关系", "沒空回應也沒關係", "Company at your pace"),
            T("小鸟偶尔会提醒你喝水、走走或放松眼睛。想听它说想做什么，可以开启「小鸟意愿」；没空回应也没关系。",
              "小鳥偶爾會提醒你喝水、走走或放鬆眼睛。想聽牠說想做什麼，可以開啟「小鳥意願」；沒空回應也沒關係。",
              "The birds sometimes remind you to get water, stretch or rest your eyes. Turn on Bird intentions if you’d like to hear what they want to do. It’s okay to leave a request unanswered."));
        scroll.ClientSizeChanged += (_, _) => Fit();
        scroll.HandleCreated += (_, _) => Fit();
        return scroll;

        void Card(string title, string body, bool banner = false, bool links = false)
        {
            var card = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new(12, 6, 12, 5), Margin = new(0, 0, 3, 7), BackColor = banner ? PixelPaper.Sage : PixelPaper.Sheet };
            card.ColumnStyles.Add(new(SizeType.Percent, 100));
            card.Paint += (_, e) => PixelPaper.Card(e.Graphics, card.ClientRectangle, card.BackColor, PixelPaper.Line, 1);
            var heading = PixelUi.TextLine(title, heading: true);
            var note = PixelUi.TextLine(body);
            note.ForeColor = PixelPaper.Muted;
            text.Add(heading); text.Add(note);
            PixelUi.Stack(card, heading); PixelUi.Stack(card, note);
            if (links)
            {
                var row = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = new(0) };
                AddLink(T("看小黑的收藏", "看小黑的收藏", "Crow’s collection"), PaperIcon.Shelf, BirdhouseView.Page.Collection);
                AddLink(T("打开气泡图鉴", "開啟氣泡圖鑑", "Open bubble guide"), PaperIcon.Book, BirdhouseView.Page.Bubbles);
                PixelUi.Stack(card, row);
                void AddLink(string label, PaperIcon icon, BirdhouseView.Page destination)
                {
                    var button = new PaperButton(icon, PaperButton.Kind.Accent) { Text = label, UseMnemonic = false, Margin = new(0, 1, 6, 2) };
                    void SizeButton() => button.Size = new(button.DesignWidth(), PixelUi.Px(button, 29));
                    button.Click += (_, _) => view.ShowPage(destination);
                    button.HandleCreated += (_, _) => SizeButton(); button.DpiChangedAfterParent += (_, _) => SizeButton();
                    SizeButton(); row.Controls.Add(button);
                }
            }
            PixelUi.Stack(page, card);
        }
        void Fit()
        {
            if (scroll.ClientSize.Width < PixelUi.Px(scroll, 180)) return;
            var available = scroll.ClientSize.Width - PixelUi.Px(scroll, 32);
            page.MaximumSize = new(scroll.ClientSize.Width, 0);
            foreach (var label in text) label.MaximumSize = new(available, 0);
        }
    }

    private bool ConfirmResetProgress(Form owner)
    {
        var target = DisplayTarget.From(Screen.FromControl(owner));
        using var dialog = PixelUi.Window(T("重置进度", "重置進度", "Reset progress"), new(440, 165), target, LargeUi, new(320, 155));
        dialog.Icon = icon;
        dialog.MaximizeBox = false;
        dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
        var scroll = PixelUi.ScrollPage(out var body);
        var prompt = PixelUi.TextLine(storage.SparrowPreview ? T(
            "清空此预览的进度，从小黑、夜师傅和栗栗重新开始？语言、声音和显示等设置会保留。此操作无法撤销。",
            "清空此預覽的進度，從小黑、夜師傅和栗栗重新開始？語言、聲音和顯示等設定會保留。此操作無法復原。",
            "Clear this preview’s progress and start again with Crow, Master Heron and Chestnut? Your preferences will stay. This can’t be undone.") : T(
            "清空当前的鸟、落脚点、昵称、收藏、气泡图鉴、爱心和见面记录，从小黑和夜师傅重新开始？语言、声音和显示等设置会保留。此操作无法撤销。",
            "清空目前的小鳥、落腳點、暱稱、收藏、氣泡圖鑑、愛心和見面記錄，從小黑和夜師傅重新開始？語言、聲音和顯示等設定會保留。此操作無法復原。",
            "Clear your current birds, perches, nicknames, collection, bubble guide, hearts and greeting history? You’ll start again with Crow and Master Heron. Your preferences will stay. This can’t be undone."));
        void FitPrompt() => prompt.MaximumSize = new(Math.Max(1, scroll.ClientSize.Width - body.Padding.Horizontal - PixelUi.Px(scroll, 22)), 0);
        PixelUi.Stack(body, prompt);
        var actions = Row();
        var cancel = Button(actions, T("取消", "取消", "Cancel"), () => dialog.DialogResult = DialogResult.Cancel);
        var confirm = Button(actions, T("清空并重新开始", "清空並重新開始", "Clear and start over"), () => dialog.DialogResult = DialogResult.OK);
        PixelUi.Stack(body, actions);
        dialog.AcceptButton = dialog.CancelButton = cancel;
        dialog.Controls.Add(scroll);
        PixelUi.Style(dialog);
        confirm.ForeColor = PixelUi.RemoveInk;
        scroll.ClientSizeChanged += (_, _) => FitPrompt();
        dialog.Shown += (_, _) => { FitPrompt(); cancel.Focus(); };
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }

    private static FlowLayoutPanel Row() => new() { AutoSize = true, Dock = DockStyle.Top, Margin = new(0, 3, 0, 3) };
    private static Button Button(Control parent, string label, Action action)
    {
        var button = new Button { AutoSize = true, Text = label };
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
        return button;
    }

    private void SetRoaming(BirdSpriteWindow bird, string roaming, bool persist = true)
    {
        if (bird.Motion.Roaming != roaming) { bird.FinishGesture(true); Interrupt(bird); bird.Motion.ChangeRoaming(roaming); }
        if (persist) Save();
    }

    private void GreetBird(BirdSpriteWindow bird)
    {
        bird.FinishGesture(true);
        if (bird.Motion.Species == "heron") Command(bird, "neck_extend");
        else InteractClick(bird, realClick: false);
    }

    private void DropShiny()
    {
        var bird = birds.Find(b => b.Motion.Species == "crow");
        if (bird is null && CanInvite) { Add("crow"); bird = birds.Find(b => b.Motion.Species == "crow"); }
        if (bird is not null) DropNear(bird, ItemCatalog.Shared.PickTreasure(Collection, itemRandom.NextDouble(), favorNew: false));
    }

    private void Recall(BirdSpriteWindow bird, bool persist = true)
    {
        bird.FinishGesture(true); Interrupt(bird); bird.Motion.Recall();
        if (persist) Save();
    }

    private void ChangeSpecies(BirdSpriteWindow bird, string species)
    {
        var index = birds.IndexOf(bird);
        if (index < 0 || bird.Motion.Species == species) return;
        foreach (var current in birds) { current.FinishGesture(true); current.Motion.Remember(); }
        var profile = Profiles[index]!.AsObject();
        var copy = profile.DeepClone();
        var previous = bird.Motion.Species;
        profile["species"] = species;
        profile["welcomePending"] = true;
        profile[CompanionCalendar.Joined] = CompanionCalendar.Key(Today());
        BirdNeeds.Write(profile, BirdNeeds.Base(species));
        var list = Settings["birds"]!.AsArray();
        list[index] = species;
        if (!Save()) { Profiles[index] = copy; list[index] = previous; RebuildWindows(); return; }
        Interrupt(bird);
        items.Forget(bird.Motion, activeTime);
        company.Forget(bird.Motion.Id); ambient.Forget(bird.Motion.Id); dialogueHistory.Remove(bird.Motion.Id);
        clickBursts.Remove(bird.Motion.Id);
        RebuildWindows();
    }

    private void Rename(BirdSpriteWindow bird, string value)
    {
        if (!birds.Contains(bird)) return;
        var profile = bird.Motion.Profile;
        value = SaveFile.CleanNickname(value);
        if (value == SaveFile.Read(profile, "nickname", "")) return;
        var old = profile["nickname"]?.DeepClone();
        if (value.Length == 0) profile.Remove("nickname"); else profile["nickname"] = value;
        if (!Save()) { if (old is null) profile.Remove("nickname"); else profile["nickname"] = old; return; }
        var name = BirdName(bird.Motion);
        bird.AccessibleName = name;
        bird.Text = "Birdblob Preview · " + name;
        RefreshBirdhouse();
    }

    private void ToggleMute()
    {
        var old = SaveFile.Read(Settings, "muted", false);
        Settings["muted"] = !old;
        if (!Save()) Settings["muted"] = old;
        else if (!old) audio.Stop();
    }

    private void Restart()
    {
        if (diagnostics is not null) return;
        foreach (var bird in birds) { bird.FinishGesture(true); bird.Motion.Remember(); }
        if (!Save()) return;
        try
        {
            using var process = Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, Arguments = "--restart-wait" });
            if (process is not null) ExitThread();
        }
        catch (System.ComponentModel.Win32Exception error) { MessageBox.Show(error.Message, "Birdblob"); }
    }

    private Control BuildVoicePreview(Form owner, PercentSlider volume, CheckBox mute)
    {
        const string previewOwner = "settings-preview";
        var row = Row();
        var choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 125 };
        choice.Items.AddRange(SaveFile.Species.Select(s => (object)SpeciesName(s)).ToArray());
        choice.SelectedIndex = 0;
        PixelUi.SizePicker(choice, 150);
        row.Controls.Add(choice);
        var preview = new Timer { Interval = 25 };
        var next = 0; var started = 0d;
        Button(row, T("播放", "播放", "Play"), () =>
        {
            preview.Stop(); audio.Cancel(previewOwner);
            var species = SaveFile.Species[choice.SelectedIndex];
            if (mute.Checked) return;
            if (species != "dove") Sample(species, species + "-call-1");
            else { Sample("dove", "dove-call-1"); started = clock.Elapsed.TotalSeconds; next = 1; preview.Start(); }
        });
        preview.Tick += (_, _) =>
        {
            audio.Reap();
            if (mute.Checked || next > 2) { preview.Stop(); return; }
            if (clock.Elapsed.TotalSeconds - started < next * .28) return;
            Sample("dove", next++ == 2 ? "dove-coo-long" : "dove-call-1");
        };
        owner.Disposed += (_, _) => { preview.Dispose(); audio.Cancel(previewOwner); };
        return row;
        void Sample(string species, string sample)
        {
            audio.Reap();
            audio.Play(sample, species, previewOwner, clock.Elapsed.TotalSeconds, (double)volume.Value / 100, voiceRandom);
        }
    }

    private const int FallPreviewHeight = 280;

    private sealed class FallPreviewCanvas : Panel
    {
        internal Timer Animation { get; } = new() { Interval = 16 };

        public FallPreviewCanvas() => DoubleBuffered = true;

        protected override void Dispose(bool disposing)
        {
            if (disposing) Animation.Dispose();
            base.Dispose(disposing);
        }
    }

    private Control BuildFallPreview(Control section, PercentSlider strength, PercentSlider bounce)
    {
        var stack = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1 };
        stack.ColumnStyles.Add(new(SizeType.Percent, 100));
        var preview = new FallPreviewCanvas { Height = 254, BackColor = PixelUi.Wash, AccessibleName = T("下落预览", "試落預覽", "Drop preview") };
        BirdFall? fall = null;
        var animation = preview.Animation;
        var lastPreview = 0d;
        var dropStrength = 0d;
        var dropBounce = 0d;
        var controls = Row();
        Button(controls, T("试落", "試落", "Try drop"), () =>
        {
            fall = new(FallPreviewHeight);
            dropStrength = strength.Value / 100d;
            dropBounce = bounce.Value / 100d;
            lastPreview = clock.Elapsed.TotalSeconds;
            preview.Invalidate();
            animation.Start();
        });
        Button(controls, T("恢复默认", "恢復預設", "Defaults"), () =>
        {
            strength.Value = 50;
            bounce.Value = (int)(100 * BirdMotion.DefaultFallBounce);
            ResetPreview();
        });
        PixelUi.Stack(stack, controls);
        PixelUi.Stack(stack, preview);
        preview.HandleCreated += (_, _) => FitCanvas();
        preview.DpiChangedAfterParent += (_, _) => FitCanvas();
        preview.Paint += (_, e) =>
        {
            var g = e.Graphics;
            var padding = PixelUi.Px(preview, 14);
            var ground = preview.Height - PixelUi.Px(preview, 36);
            var center = preview.Width / 2;
            var scale = Math.Max(1, PixelUi.Px(preview, 2));
            var travel = Math.Max(1, ground - Math.Max(PixelUi.Px(preview, 110), 52 * scale));
            int At(double height) => ground - (int)Math.Round(travel * height / FallPreviewHeight);
            using var floor = new Pen(PixelUi.Line, Math.Max(1, PixelUi.Px(preview, 1)));
            g.DrawLine(floor, padding, ground, preview.Width - padding, ground);
            if (fall is { FirstReboundPeak: > 0 } played)
            {
                using var marker = new Pen(PixelUi.Soft) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
                g.DrawLine(marker, padding, At(played.FirstReboundPeak), Math.Max(padding, center - PixelUi.Px(preview, 45)), At(played.FirstReboundPeak));
            }
            var clip = sprites.Definition("heron", fall is { Settled: false } ? "land" : "idle");
            sprites.Draw(g, clip, 0, scale, center, At(fall?.Height ?? 0), 1, lastPreview);
            var caption = fall is { Impacts: > 0 } result
                ? T($"首次回弹：{result.FirstReboundPeak:0.#} px", $"首次回彈：{result.FirstReboundPeak:0.#} px", $"First bounce: {result.FirstReboundPeak:0.#} px")
                : T("地面", "地面", "Ground");
            TextRenderer.DrawText(g, caption, preview.Font,
                new Rectangle(padding, ground + 1, Math.Max(1, preview.Width - 2 * padding), preview.Height - ground - 1),
                PixelUi.Soft, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
        animation.Tick += (_, _) =>
        {
            var now = clock.Elapsed.TotalSeconds;
            fall?.Advance(now - lastPreview, dropStrength, dropBounce);
            lastPreview = now; preview.Invalidate();
            if (fall?.Settled != false) animation.Stop();
        };
        section.VisibleChanged += SectionVisibilityChanged;
        preview.Disposed += (_, _) => section.VisibleChanged -= SectionVisibilityChanged;
        return stack;

        void FitCanvas() => preview.Height = PixelUi.Px(preview, 254);

        void SectionVisibilityChanged(object? sender, EventArgs args)
        {
            if (!section.Visible && !preview.Disposing && !preview.IsDisposed) ResetPreview();
        }

        void ResetPreview()
        {
            animation.Stop();
            fall = null;
            preview.Invalidate();
        }
    }

    private void ShowMeasurementForm(Form panel, bool reopening = false)
    {
        measurementForm = panel;
        if (reopening) { panel.Show(); return; }
        panel.ShowInTaskbar = false;
        panel.StartPosition = FormStartPosition.Manual;
        // The timed run keeps the real panel painted without taking focus.
        var handle = panel.Handle;
        SetWindowLongW(handle, -20, GetWindowLongW(handle, -20) | 0x08000000 | 0x00000080);
        if (!visualCheck) panel.Enabled = false;
        panel.Show();
        panel.FormClosed += (_, _) => { measurementForm = null; settingsVisible = false; };
    }

    [DllImport("user32.dll")] private static extern int GetWindowLongW(IntPtr handle, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLongW(IntPtr handle, int index, int value);

    private void SeedCollectionForMeasurement()
    {
        foreach (var treasure in ItemCatalog.Shared.Treasures)
            ItemCatalog.Shared.Collect(Collection, treasure.Id);
    }

    private void CaptureVisuals(double now)
    {
        if (diagnostics is null) return;
        if (measurementForm is { } form)
        {
            using var image = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
            image.Save(Path.Combine(diagnostics, measurementPanel + ".png"));
        }
        else if (birds.Count > 1)
        {
            birds[0].ClearSpeech(); birds[1].ClearSpeech();
            birds[0].Speak(T("嘘……我好像发现了一件亮晶晶。等等，那是我的倒影吗？",
                "噓……我好像發現了一件亮晶晶。等等，那是我的倒影嗎？",
                "Shh… I think I found a shiny. Wait, is that my reflection?"), 8);
            birds[1].Speak(T("我在这里站一会儿。", "我在這裡站一會兒。", "I’ll stand here for a little while."), 8);
            occupiedSpeech.Clear();
            foreach (var bird in birds.Take(2)) bird.PresentSpeech(now, occupiedSpeech);
            for (var i = 0; i < 2; i++) birds[i].SaveSpeechFrame(Path.Combine(diagnostics, $"bubble-{i + 1}.png"));
        }
    }
}
