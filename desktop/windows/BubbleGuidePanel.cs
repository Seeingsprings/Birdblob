namespace Birdblob.Windows;

internal sealed class BubbleGuidePanel : Panel
{
    private const TextFormatFlags Wrapped = TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
    private sealed record Row(string Id, string Title, string Note, bool Heard, string Group = "")
    {
        public override string ToString() => $"{Title}. {Note}";
    }

    private readonly Func<string, string, string, string> t;
    private readonly Func<BubbleProgress> progress;
    private readonly Func<string, bool> seasonalHeard;
    private readonly Func<string, string, string?> replay;
    private readonly Func<IReadOnlyList<string>> recent;
    private readonly string language;
    private readonly ComboBox species = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox category = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private static readonly string[] Groups = ["", "pet", "everyday", "habits", "company", "intentions"];
    private readonly CheckBox onlyMissing = new() { AutoSize = true };
    private readonly Label count = new() { AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label empty = new() { AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter, Visible = false };
    private readonly Label replayNote = new() { AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Panel header = new(), paper = new();
    private readonly ListBox lines = new() { DrawMode = DrawMode.OwnerDrawVariable, IntegralHeight = false, BorderStyle = BorderStyle.None };
    private Font? noteFont;
    private string? pressedRow;
    private int measuredWidth;
    private int total, heard;

    public BubbleGuidePanel(Func<string, string, string, string> translate, string language, Func<string, string> speciesName,
        Func<BubbleProgress> progress, Func<string, bool> seasonalHeard, Func<string, string, string?> replay, string? initialSpecies,
        Func<IReadOnlyList<string>> recent)
    {
        t = translate; this.language = language; this.progress = progress; this.seasonalHeard = seasonalHeard; this.replay = replay; this.recent = recent;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = PixelPaper.Cream;
        species.AccessibleName = t("选择鸟种或节令", "選擇鳥種或節令", "Choose a bird or seasonal greetings");
        species.Items.AddRange(SaveFile.Species.Select(speciesName).Cast<object>().ToArray());
        species.Items.Add(t("节气与节日", "節氣與節日", "Seasons and holidays"));
        PixelUi.SizePicker(species, 140);
        category.AccessibleName = t("台词分类", "台詞分類", "Dialogue category");
        category.Items.AddRange(Groups.Select(GroupName).Cast<object>().ToArray());
        category.SelectedIndex = 0;
        PixelUi.SizePicker(category, 132);
        onlyMissing.Text = t("未听到", "未聽到", "Unheard");
        onlyMissing.ForeColor = PixelPaper.Ink;
        lines.AccessibleName = t("气泡条目", "氣泡條目", "Speech entries");
        lines.BackColor = empty.BackColor = PixelPaper.Sheet;
        lines.ForeColor = PixelPaper.Ink;
        lines.DrawItem += DrawLine;
        lines.MeasureItem += MeasureLine;
        lines.MouseDown += (_, e) => pressedRow = e.Button == MouseButtons.Left ? RowAt(e.Location)?.Id : null;
        lines.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && RowAt(e.Location) is { } row && row.Id == pressedRow) Replay(row);
            pressedRow = null;
        };
        lines.MouseMove += (_, e) => lines.Cursor = RowAt(e.Location)?.Heard == true ? Cursors.Hand : Cursors.Default;
        lines.MouseLeave += (_, _) => lines.Cursor = Cursors.Default;
        lines.PreviewKeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) e.IsInputKey = true; };
        lines.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.Handled = true; e.SuppressKeyPress = true;
            Replay(lines.SelectedItem as Row);
        };
        count.ForeColor = PixelPaper.Ink;
        count.BackColor = Color.Transparent;
        empty.ForeColor = PixelPaper.Muted;
        empty.Text = t("这只鸟的气泡都听到啦。", "這隻鳥的氣泡都聽到啦。", "You’ve heard every bubble from this bird.");
        SetReplayNote();
        header.Paint += (_, e) =>
        {
            PixelPaper.Card(e.Graphics, header.ClientRectangle, PixelPaper.Sage, PixelPaper.Outline, P(1), raised: true);
            var affection = !Seasonal && progress().Affection(Species);
            PixelPaper.Glyph(e.Graphics, affection ? PaperIcon.Pet : PaperIcon.Book,
                P(10), (header.Height - P(10)) / 2, P(1), affection ? PixelPaper.Rust : PixelPaper.Ink);
            if (!ShowMeter) return;
            var track = new Rectangle(header.Width - P(121), (header.Height - P(8)) / 2, P(104), P(8));
            PixelPaper.Card(e.Graphics, track, PixelPaper.Sheet, PixelPaper.Line, P(1));
            track.Inflate(-P(1), -P(1));
            track.Width = total == 0 ? 0 : (int)Math.Round(track.Width * (double)heard / total);
            PixelPaper.Fill(e.Graphics, track, PixelPaper.DarkSage);
        };
        paper.Paint += (_, e) => PixelPaper.Card(e.Graphics, paper.ClientRectangle, PixelPaper.Sheet, PixelPaper.Line, P(1), raised: true);
        header.Controls.Add(count);
        paper.Controls.AddRange([lines, empty]);
        Controls.AddRange([header, species, category, onlyMissing, replayNote, paper]);
        species.SelectedIndex = Math.Max(0, Array.IndexOf(SaveFile.Species, initialSpecies));
        species.SelectedIndexChanged += (_, _) => { PerformLayout(); SetReplayNote(); RefreshProgress(reset: true); };
        category.SelectedIndexChanged += (_, _) => RefreshProgress(reset: true);
        onlyMissing.CheckedChanged += (_, _) => { SetReplayNote(); RefreshProgress(reset: true); };
        RefreshProgress();
    }

    private bool Seasonal => species.SelectedIndex == SaveFile.Species.Length;
    private string Species => Seasonal ? ContextGreetings.GuideKey : SaveFile.Species[Math.Max(0, species.SelectedIndex)];
    private int P(int value) => PixelUi.Px(this, value);
    private bool ShowMeter => Width >= P(420);
    private Font NoteFont => noteFont ??= new Font(Font.FontFamily, Math.Max(8.5f, Font.Size - .75f));

    private Row? RowAt(Point point)
    {
        var index = lines.IndexFromPoint(point);
        return index >= 0 && index < lines.Items.Count && lines.GetItemRectangle(index).Contains(point) ? (Row)lines.Items[index] : null;
    }

    private void Replay(Row? row)
    {
        if (row?.Heard != true) return;
        SetReplayNote(replay(Species, row.Id));
    }

    private void SetReplayNote(string? notice = null)
    {
        replayNote.ForeColor = notice is null ? PixelPaper.Muted : PixelPaper.Rust;
        replayNote.Text = notice ?? (onlyMissing.Checked
            ? t("看看怎么听到这些台词。", "看看怎麼聽到這些台詞。", "Find out how to hear these lines.")
            : t("已听到 · 点击在桌面重放", "已聽到 · 點擊在桌面重放", "Heard · Click a line to replay it"));
    }

    public void RefreshProgress(bool reset = false)
    {
        var kind = Species;
        pressedRow = null;
        var rows = (Seasonal ? SeasonalRows() : BirdRows(kind)).ToArray();
        heard = rows.Count(row => row.Heard); total = rows.Length;
        count.Text = t($"已听到 {heard} / {total}", $"已聽到 {heard} / {total}", $"Heard {heard} / {total}");
        if (!Seasonal && progress().Affection(kind)) count.Text += t("  ·  它很喜欢你", "  ·  牠很喜歡你", "  ·  This bird likes you");
        empty.Text = onlyMissing.Checked ? t("这里没有还没听到的台词。", "這裡沒有還沒聽到的台詞。", "No unheard lines here.")
            : t("还没有听到这里的台词。", "還沒有聽到這裡的台詞。", "No lines heard here yet.");
        header.Invalidate();

        var earlierSelected = !reset ? (lines.SelectedItem as Row)?.Id : null;
        var earlierTop = !reset && lines.Items.Count > 0 ? (lines.Items[Math.Clamp(lines.TopIndex, 0, lines.Items.Count - 1)] as Row)?.Id : null;
        lines.BeginUpdate();
        try
        {
            lines.Items.Clear();
            var selected = -1; var top = 0;
            var selectedGroup = Seasonal ? "" : Groups[Math.Max(0, category.SelectedIndex)];
            var matching = rows.Where(row => row.Heard != onlyMissing.Checked && (selectedGroup == "" || row.Group == selectedGroup));
            var latest = recent();
            int Rank(Row row)
            {
                for (var i = 0; i < latest.Count; i++) if (latest[i] == row.Id) return i;
                return latest.Count;
            }
            foreach (var row in matching.OrderBy(Rank))
            {
                var index = lines.Items.Add(row.Heard && Rank(row) < latest.Count
                    ? row with { Note = $"{t("本次新听到", "本次新聽到", "New this session")} · {row.Note}" } : row);
                if (row.Id == earlierSelected) selected = index;
                if (row.Id == earlierTop) top = index;
            }
            if (lines.Items.Count > 0) { lines.SelectedIndex = selected; lines.TopIndex = top; }
        }
        finally { lines.EndUpdate(); }
        lines.Visible = !(empty.Visible = lines.Items.Count == 0);
    }

    private IEnumerable<Row> BirdRows(string kind)
    {
        var state = progress();
        var catalog = ItemCatalog.Shared;
        foreach (var entry in catalog.BubbleEntries(kind))
        {
            var heard = state.Heard(kind, entry.Id);
            var group = entry.Hint is "pet" or "scritches" or "scritches_content" or "pet_request" ? "pet" : entry.Group;
            yield return new(entry.Id, heard ? ItemCatalog.Localize(language, entry.Text) : GroupName(group),
                heard ? $"{GroupName(group)} · {t("点按重放", "點按重放", "Replay")}" : catalog.Hint(language, entry), heard, group);
        }
    }

    private IEnumerable<Row> SeasonalRows()
    {
        foreach (var entry in ContextGreetings.Guide(language))
        {
            var heard = seasonalHeard(entry.Id);
            var name = entry.Name(language);
            yield return new(entry.Id, heard ? entry.Line(language) : name,
                heard ? $"{name} · {t("点按重放", "點按重放", "Replay")}"
                    : t("开启「节日和节气问候」，在这一天听小鸟打招呼。", "開啟「節日和節氣問候」，在這一天聽小鳥打招呼。",
                        "Enable Holiday greetings and listen for a bird to greet you on the day."), heard);
        }
    }

    private string GroupName(string group) => group switch
    {
        "" => t("全部分类", "全部分類", "All categories"),
        "pet" => t("摸摸", "摸摸", "Scritches"),
        "habits" => t("小鸟习惯", "小鳥習慣", "Bird habits"),
        "company" => t("日常陪伴", "日常陪伴", "Keeping company"),
        "intentions" => t("小鸟意愿", "小鳥意願", "Bird intentions"),
        _ => t("平常互动", "平常互動", "Everyday interactions")
    };

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (header is null || Width == 0 || Height == 0) return;
        header.SetBounds(0, 0, Width, P(37));
        count.SetBounds(P(28), 0, Math.Max(1, Width - P(ShowMeter ? 155 : 36)), header.Height - P(2));
        var top = header.Bottom + P(8);
        species.Location = new(0, top);
        category.Visible = !Seasonal;
        if (!Seasonal) category.Location = species.Right + P(8) + category.Width <= Width
            ? new(species.Right + P(8), top) : new(0, species.Bottom + P(4));
        var last = Seasonal ? species : category;
        onlyMissing.Location = last.Right + P(10) + onlyMissing.PreferredSize.Width <= Width
            ? new(last.Right + P(10), last.Top + P(2)) : new(0, last.Bottom + P(4));
        replayNote.SetBounds(P(2), Math.Max(last.Bottom, onlyMissing.Bottom) + P(4), Math.Max(1, Width - P(4)), P(19));
        var rulesBottom = replayNote.Bottom + P(4);
        paper.SetBounds(0, rulesBottom, Width, Math.Max(1, Height - rulesBottom));
        var inner = Rectangle.Inflate(paper.ClientRectangle, -P(3), -P(3));
        if (inner.Width <= 0 || inner.Height <= 0) return;
        lines.Bounds = empty.Bounds = inner;
        if (measuredWidth == inner.Width || !lines.IsHandleCreated || lines.Items.Count == 0) return;
        measuredWidth = inner.Width;
        RefreshProgress(); // The list asks for a row's height when it adds it.
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        noteFont?.Dispose(); noteFont = null;
        measuredWidth = 0;
        PerformLayout(); lines?.Invalidate();
    }

    private void MeasureLine(object? sender, MeasureItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= lines.Items.Count || lines.Items[e.Index] is not Row row)
        { e.ItemHeight = Math.Min(P(43), 254); return; }
        var width = Math.Max(P(72), lines.Width - SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi) - P(33));
        var title = HeightOf(e.Graphics, row.Title, Font, width, 2);
        var note = HeightOf(e.Graphics, row.Note, NoteFont, width, 3);
        e.ItemHeight = Math.Min(254, Math.Max(P(39), title + note + P(11)));
    }

    private static int HeightOf(Graphics g, string value, Font font, int width, int maxLines) =>
        Math.Min(font.Height * maxLines, TextRenderer.MeasureText(g, value, font, new(width, int.MaxValue), Wrapped).Height);

    private void DrawLine(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= lines.Items.Count || lines.Items[e.Index] is not Row row) return;
        var selected = e.State.HasFlag(DrawItemState.Selected);
        var area = e.Bounds;
        var g = e.Graphics;
        PixelPaper.Fill(g, area, selected ? PixelPaper.Sage : e.Index % 2 == 0 ? PixelPaper.Sheet : PixelPaper.Cream);
        PixelPaper.Rule(g, area.X + P(8), area.Bottom - P(1), area.Width - P(16), P(1), PixelPaper.Line);
        var tone = row.Heard ? PixelPaper.Ink : Color.FromArgb(105, 105, 101);
        PixelPaper.Glyph(g, row.Heard ? PaperIcon.Check : PaperIcon.More, area.X + P(8), area.Y + P(7), P(1), tone);
        var textWidth = Math.Max(1, area.Width - P(33));
        var height = HeightOf(g, row.Title, Font, textWidth, 2);
        var at = new Rectangle(area.X + P(25), area.Y + P(4), textWidth, height);
        TextRenderer.DrawText(g, row.Title, Font, at, tone, Wrapped);
        var note = new Rectangle(at.X, at.Bottom + P(2), at.Width, Math.Max(1, area.Bottom - at.Bottom - P(5)));
        TextRenderer.DrawText(g, row.Note, NoteFont, note, row.Heard ? PixelPaper.Muted : tone, Wrapped);
        if (selected && e.State.HasFlag(DrawItemState.Focus)) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(area, -P(2), -P(2)));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) noteFont?.Dispose();
        base.Dispose(disposing);
    }
}
