using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Birdblob.Windows;

internal sealed class BirdhouseView : Panel
{
    internal enum Page { Residents, Collection, Bubbles, Outfits, Guide }

    internal sealed record Resident(string Id, string Species, string Name, string Kind, string Role, string Intro,
        bool Affection = false, int CompanionDay = 0, bool ChristmasHat = false)
    {
        public override string ToString() => Name == Kind ? Name : $"{Name} · {Kind}";
    }

    private readonly Func<string, string, string, string> t;
    private readonly Action<Graphics, string, int, int, int> drawSprite;
    private readonly Dictionary<string, (Bitmap Image, Rectangle Ink)> portraits = [];
    private readonly Font titleFont, smallFont, boldFont, metaFont;
    private readonly ToolTip introHint = new();
    private readonly Panel stage = new(), residents = new(), rail = new(), detail = new(), preview = new();
    private readonly Panel detailScroll = new() { AutoScroll = true };
    private readonly ListBox roster = new()
    {
        DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false, BorderStyle = BorderStyle.None
    };
    private readonly ComboBox compact = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label title, masthead, count, railTitle, residentName, residentKind, residentRole, residentDay, emptyTitle, emptyHint;
    private readonly FolioIntro residentIntro;
    private readonly PaperButton add, birdsView, collectionView, bubblesView, outfitsView, flock, recall, help, manage;
    private readonly (Label Title, (ResidentActionSpec Spec, PaperButton Button)[] Buttons)[] actionGroups;
    private readonly Rectangle[] actionRules = new Rectangle[3];
    private Control? collection, bubbles, outfits, guide;
    private Resident? selected;
    private Rectangle badge, folio, capacityMarks, emptyStamp;
    private int occupancy, footerY, dividerY;
    private bool arranging, syncing, hasGift;

    internal event Action<Button>? AddRequested, FlockRequested, ManageRequested;
    internal event Action? RecallRequested, SelectionChanged, PageChanged;
    internal event Action<Resident, ResidentActionSpec, Button>? ActionRequested;
    internal Resident? Selected => selected;
    internal IReadOnlyList<Resident> Flock { get; private set; } = [];
    internal Page CurrentPage { get; private set; }
    internal bool CollectionShown => CurrentPage == Page.Collection;
    internal bool HasGuide => guide is not null;

    internal BirdhouseView(Func<string, string, string, string> translate, bool large,
        Action<Graphics, string, int, int, int> drawSprite)
    {
        t = translate;
        this.drawSprite = drawSprite;
        Dock = DockStyle.Fill;
        BackColor = PixelPaper.Cream;
        ForeColor = PixelPaper.Ink;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        titleFont = new Font("Microsoft YaHei UI", large ? 16f : 15f, FontStyle.Bold);
        smallFont = new Font("Microsoft YaHei UI", large ? 10.5f : 9.5f);
        boldFont = new Font("Microsoft YaHei UI", large ? 12.25f : 11f, FontStyle.Bold);
        metaFont = new Font("Consolas", large ? 9.5f : 8.5f, FontStyle.Bold);

        masthead = TextLabel("BIRDBLOB", metaFont, secondary: true);
        title = TextLabel(t("鸟舍", "鳥舍", "Birdhouse"), titleFont);
        count = TextLabel("", smallFont, secondary: true);
        railTitle = TextLabel(t("在桌面的小鸟", "在桌面的小鳥", "ON YOUR DESKTOP"), smallFont, secondary: true);
        residentName = TextLabel("", titleFont);
        residentKind = TextLabel("", smallFont, secondary: true);
        residentDay = TextLabel("", smallFont, secondary: true);
        residentRole = TextLabel("", smallFont);
        residentRole.Padding = new Padding(5, 0, 5, 0);
        residentIntro = new FolioIntro { BackColor = Color.Transparent, ForeColor = PixelPaper.Muted, UseMnemonic = false };
        emptyTitle = TextLabel(t("鸟舍空着呢", "鳥舍空著呢", "The birdhouse is empty"), titleFont);
        emptyHint = TextLabel(t("点「添加小鸟」，请一位小伙伴来。", "點「新增小鳥」，請一位小夥伴來。", "Choose Add a bird to invite a little companion."), smallFont, secondary: true);
        emptyTitle.TextAlign = emptyHint.TextAlign = ContentAlignment.MiddleCenter;

        add = MakeButton(t("添加小鸟 ▾", "新增小鳥 ▾", "Add a bird ▾"), PaperIcon.Add, b => AddRequested?.Invoke(b), PaperButton.Kind.Primary);
        add.Font = boldFont;
        birdsView = MakeButton(t("小鸟", "小鳥", "Birds"), PaperIcon.Bird, _ => ShowPage(Page.Residents), PaperButton.Kind.Tab);
        collectionView = MakeButton(t("小黑的收藏", "小黑的收藏", "Crow’s collection"), PaperIcon.Shelf, _ => ShowPage(Page.Collection), PaperButton.Kind.Tab);
        collectionView.AccessibleName = collectionView.Text;
        bubblesView = MakeButton(t("气泡图鉴", "氣泡圖鑑", "Bubble guide"), PaperIcon.Book, _ => ShowPage(Page.Bubbles), PaperButton.Kind.Tab);
        outfitsView = MakeButton(t("装束", "裝束", "Outfits"), PaperIcon.Hat, _ => ShowPage(Page.Outfits), PaperButton.Kind.Tab);
        recall = MakeButton(t("全体召回", "全體召回", "Recall all"), PaperIcon.Recall, _ => RecallRequested?.Invoke());
        flock = MakeButton(t("全体操作 ▾", "全體操作 ▾", "Flock actions ▾"), PaperIcon.More, b => FlockRequested?.Invoke(b));
        help = MakeButton(t("相处指南", "相處指南", "Field notes"), PaperIcon.Book, _ => ShowPage(Page.Guide));
        manage = MakeButton(t("管理 ▾", "管理 ▾", "Manage ▾"), PaperIcon.More, b => ManageRequested?.Invoke(b));
        actionGroups =
        [
            MakeGroup(t("和它互动", "和牠互動", "INTERACTIONS"), ResidentActions.Interaction),
            MakeGroup(t("活动与落脚", "活動與落腳", "MOVEMENT & PERCHING"), ResidentActions.Movement)
        ];

        stage.BackColor = residents.BackColor = detailScroll.BackColor = detail.BackColor = rail.BackColor = BackColor;
        railTitle.BackColor = roster.BackColor = PixelPaper.Rail;
        rail.AccessibleName = roster.AccessibleName = compact.AccessibleName = railTitle.Text;
        compact.BackColor = PixelPaper.Sheet;
        compact.ForeColor = PixelPaper.Ink;
        preview.BackColor = PixelPaper.Sheet;
        preview.Paint += PaintPreview;
        detail.Paint += PaintFolio;
        rail.Paint += (sender, e) => PixelPaper.Card(e.Graphics, new(0, 0, rail.Width - P(4), rail.Height - P(5)),
            PixelPaper.Rail, PixelPaper.Line, P(1), raised: true);
        residents.Paint += (sender, e) =>
        {
            if (selected is not null) return;
            PixelPaper.Card(e.Graphics, emptyStamp, PixelPaper.Sage, PixelPaper.Outline, P(1), raised: true);
            PixelPaper.Glyph(e.Graphics, PaperIcon.House, emptyStamp.X + P(15), emptyStamp.Y + P(15), P(2), PixelPaper.Muted);
        };
        roster.DrawItem += DrawRoster;
        roster.SelectedIndexChanged += (_, _) => SetSelection(roster.SelectedIndex);
        compact.SelectedIndexChanged += (_, _) => SetSelection(compact.SelectedIndex);
        detailScroll.SizeChanged += (_, _) => Arrange();

        detail.Controls.AddRange([preview, residentKind, residentName, residentDay, residentRole, residentIntro, manage]);
        foreach (var group in actionGroups)
        {
            detail.Controls.Add(group.Title);
            foreach (var (_, button) in group.Buttons) detail.Controls.Add(button);
        }
        detailScroll.Controls.Add(detail);
        rail.Controls.AddRange([railTitle, roster]);
        residents.Controls.AddRange([rail, compact, detailScroll, emptyTitle, emptyHint]);
        stage.Controls.Add(residents);
        Controls.AddRange([add, birdsView, collectionView, bubblesView, outfitsView, stage, recall, flock, help, title, masthead, count]);
        SetNavigation();
    }

    internal void ShowPage(Page page)
    {
        if (CurrentPage == page) return;
        CurrentPage = page;
        residents.Visible = page == Page.Residents;
        if (collection is not null) collection.Visible = page == Page.Collection;
        if (bubbles is not null) bubbles.Visible = page == Page.Bubbles;
        if (outfits is not null) outfits.Visible = page == Page.Outfits;
        if (guide is not null) guide.Visible = page == Page.Guide;
        SetNavigation();
        PageChanged?.Invoke();
        Arrange();
    }

    internal void AttachPage(Page page, Control view)
    {
        if (page == Page.Collection) collection = view;
        else if (page == Page.Bubbles) bubbles = view;
        else if (page == Page.Outfits) outfits = view;
        else if (page == Page.Guide) guide = view;
        else throw new ArgumentOutOfRangeException(nameof(page));
        view.Dock = DockStyle.Fill;
        view.Visible = CurrentPage == page;
        stage.Controls.Add(view);
    }

    internal void UpdateFlock(IReadOnlyList<Resident> entries, string? preferredId = null)
    {
        Flock = entries;
        var id = preferredId ?? selected?.Id;
        var fallback = Math.Clamp(roster.SelectedIndex, 0, Math.Max(0, entries.Count - 1));
        var index = entries.Select((bird, i) => (bird.Id, i)).Where(x => x.Id == id).Select(x => x.i).FirstOrDefault(fallback);
        var values = entries.Cast<object>().ToArray();
        syncing = true;
        roster.BeginUpdate(); compact.BeginUpdate();
        try
        {
            roster.Items.Clear(); compact.Items.Clear();
            roster.Items.AddRange(values); compact.Items.AddRange(values);
            roster.SelectedIndex = compact.SelectedIndex = entries.Count == 0 ? -1 : index;
        }
        finally { compact.EndUpdate(); roster.EndUpdate(); syncing = false; }

        occupancy = entries.Count;
        add.Enabled = occupancy < SaveFile.MaxBirds;
        add.AccessibleDescription = add.Enabled ? "" : t("鸟舍已满", "鳥舍已滿", "Birdhouse is full");
        recall.Enabled = occupancy > 0;
        count.Text = t($"{occupancy} / {SaveFile.MaxBirds} 只小鸟", $"{occupancy} / {SaveFile.MaxBirds} 隻小鳥",
            $"{occupancy} / {SaveFile.MaxBirds} birds");
        Invalidate(capacityMarks);
        SetSelection(roster.SelectedIndex);
    }

    internal void SelectBird(string id)
    {
        for (var i = 0; i < roster.Items.Count; i++)
            if (((Resident)roster.Items[i]).Id == id) { SetSelection(i); return; }
    }

    internal void ShowGift(bool value)
    {
        if (value == hasGift) return;
        hasGift = value;
        UpdateActionVisibility();
        Arrange();
    }

    private void SetSelection(int index)
    {
        if (syncing) return;
        syncing = true;
        try { roster.SelectedIndex = compact.SelectedIndex = index; }
        finally { syncing = false; }
        var oldId = selected?.Id;
        selected = index >= 0 ? (Resident)roster.Items[index] : null;
        if (oldId != selected?.Id) detailScroll.AutoScrollPosition = Point.Empty;
        residentName.Text = selected?.Name ?? "";
        residentDay.Text = selected is { CompanionDay: > 0 } companion
            ? t($"陪伴第 {companion.CompanionDay} 天", $"陪伴第 {companion.CompanionDay} 天", $"Day {companion.CompanionDay} together") : "";
        residentKind.Text = selected is { } bird ? bird.Kind + (bird.Affection ? "   ♥" : "") : "";
        residentKind.AccessibleDescription = selected?.Affection == true ? t("它很喜欢你", "牠很喜歡你", "This bird likes you") : "";
        residentRole.Text = selected?.Role ?? "";
        residentIntro.Text = selected?.Intro ?? "";
        introHint.SetToolTip(residentIntro, residentIntro.Text);
        manage.Visible = selected is not null;
        UpdateActionVisibility();
        preview.Invalidate();
        residents.Invalidate();
        SelectionChanged?.Invoke();
        Arrange();
    }

    private void SetNavigation()
    {
        birdsView.Selected = CurrentPage == Page.Residents;
        collectionView.Selected = CollectionShown;
        bubblesView.Selected = CurrentPage == Page.Bubbles;
        outfitsView.Selected = CurrentPage == Page.Outfits;
        help.Selected = CurrentPage == Page.Guide;
    }

    private static Label TextLabel(string text, Font? font, bool secondary = false)
    {
        var label = new Label { Text = text, AutoEllipsis = true, UseMnemonic = false, BackColor = Color.Transparent,
            ForeColor = secondary ? PixelPaper.Muted : PixelPaper.Ink, TextAlign = ContentAlignment.MiddleLeft };
        if (font is not null) label.Font = font;
        return label;
    }

    private static PaperButton MakeButton(string text, PaperIcon icon, Action<Button> click, PaperButton.Kind kind = PaperButton.Kind.Quiet)
    {
        var button = new PaperButton(icon, kind) { Text = text, UseMnemonic = false, FlatStyle = FlatStyle.Flat,
            ForeColor = PixelPaper.Ink, UseVisualStyleBackColor = false };
        if (kind == PaperButton.Kind.Tab) button.AccessibleRole = AccessibleRole.PageTab;
        button.Click += (_, _) => click(button);
        return button;
    }

    private (Label, (ResidentActionSpec, PaperButton)[]) MakeGroup(string title, ResidentActionSpec[] specs) =>
        (TextLabel(title, smallFont, secondary: true), specs.Select(spec =>
        {
            var kind = spec.Action switch
            {
                ResidentAction.Feed or ResidentAction.Gift => PaperButton.Kind.Accent,
                ResidentAction.Remove => PaperButton.Kind.Destructive,
                _ => PaperButton.Kind.Quiet
            };
            var label = spec.Label(t);
            var button = MakeButton(label + (spec.Picker ? " ▾" : ""), spec.Icon,
                b => { if (selected is { } bird) ActionRequested?.Invoke(bird, spec, b); }, kind);
            button.AccessibleName = label;
            return (spec, button);
        }).ToArray());

    private bool ShowAction(ResidentActionSpec spec) => selected is { } bird && spec.Includes(bird.Species) &&
        (spec.Action != ResidentAction.Gift || hasGift);

    private void UpdateActionVisibility()
    {
        foreach (var group in actionGroups)
            foreach (var (spec, button) in group.Buttons) button.Visible = ShowAction(spec);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        Arrange();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        residentRole.Padding = new Padding(P(5), 0, P(5), 0);
        Arrange(); roster.Invalidate(); preview.Invalidate();
    }

    private int P(int value) => PixelUi.Px(this, value);

    private void Arrange()
    {
        if (arranging || add is null || Width < 1 || Height < 1) return;
        arranging = true;
        try
        {
            var margin = P(18);
            var right = Math.Max(margin, Width - margin);
            var addWidth = add.DesignWidth(130);
            badge = new(margin, P(20), P(43), P(43));
            var headX = badge.Right + P(13);
            masthead.SetBounds(headX, P(20), P(104), P(13));
            var titleWidth = Math.Max(P(90), TextRenderer.MeasureText(title.Text, title.Font).Width + P(3));
            title.SetBounds(headX, P(34), titleWidth, P(29));
            add.SetBounds(right - addWidth, P(23), addWidth, P(40));
            var tabGap = P(5);
            var tabRoom = Math.Max(4, right - margin - 3 * tabGap);
            var fullCollection = t("小黑的收藏", "小黑的收藏", "Crow’s collection");
            collectionView.Text = fullCollection;
            var birdsWidth = birdsView.DesignWidth(64);
            var bubblesWidth = bubblesView.DesignWidth();
            var outfitsWidth = outfitsView.DesignWidth();
            var labelsWidth = birdsWidth + bubblesWidth + outfitsWidth;
            if (labelsWidth + collectionView.DesignWidth() > tabRoom)
                collectionView.Text = t("收藏", "收藏", "Collection");
            var tabs = new[] { birdsView, collectionView, bubblesView, outfitsView };
            int[] tabWidths = [birdsWidth, collectionView.DesignWidth(), bubblesWidth, outfitsWidth];
            var totalWidth = tabWidths.Sum();
            if (totalWidth > tabRoom)
            {
                for (var i = 0; i < tabWidths.Length; i++)
                    tabWidths[i] = Math.Max(1, tabWidths[i] * tabRoom / totalWidth);
            }
            var tabX = margin;
            for (var i = 0; i < tabs.Length; i++)
            {
                tabs[i].SetBounds(tabX, P(81), tabWidths[i], P(31));
                tabX = tabs[i].Right + tabGap;
            }
            var countWidth = TextRenderer.MeasureText(count.Text, count.Font).Width + P(3);
            var below = right - countWidth < outfitsView.Right + P(7);
            count.SetBounds(right - countWidth, P(below ? 114 : 81), countWidth, P(below ? 21 : 31));
            count.TextAlign = ContentAlignment.MiddleRight;
            var markWidth = P((SaveFile.MaxBirds - 1) * 9 + 6);
            capacityMarks = new(count.Left - P(7) - markWidth, P(below ? 119 : 91), markWidth, P(10));
            if (capacityMarks.Left < (below ? margin : outfitsView.Right + P(7))) capacityMarks = Rectangle.Empty;
            dividerY = P(below ? 138 : 113);

            footerY = Math.Max(P(122), Height - P(50));
            var footerX = margin;
            var helpWidth = help.DesignWidth();
            var recallWidth = recall.DesignWidth();
            flock.Text = Width < P(480) ? t("全体操作 ▾", "全體操作 ▾", "Flock ▾")
                : t("全体操作 ▾", "全體操作 ▾", "Flock actions ▾");
            var flockWidth = flock.DesignWidth();
            var gap = P(7);
            var room = Math.Max(3, right - margin - 2 * gap);
            if (recallWidth + flockWidth + helpWidth > room)
            {
                recallWidth = Math.Min(recallWidth, room / 3);
                helpWidth = Math.Min(helpWidth, room / 3);
                flockWidth = Math.Min(flockWidth, room - recallWidth - helpWidth);
            }
            recall.SetBounds(footerX, footerY + P(9), recallWidth, P(30));
            footerX += recallWidth + gap;
            flock.SetBounds(footerX, footerY + P(9), flockWidth, P(30));
            help.SetBounds(right - helpWidth, footerY + P(9), helpWidth, P(30));
            stage.SetBounds(margin, dividerY + P(12), Math.Max(1, right - margin), Math.Max(1, footerY - dividerY - P(20)));
            residents.Bounds = stage.ClientRectangle;
            Invalidate();
            if (CurrentPage != Page.Residents) return;

            var any = selected is not null;
            var wide = Width >= P(532);
            var railWidth = P(Width >= P(660) ? 204 : 160);
            rail.Visible = any && wide;
            compact.Visible = any && !wide;
            detailScroll.Visible = any;
            emptyTitle.Visible = emptyHint.Visible = !any;
            if (!any)
            {
                var emptyY = Math.Max(P(6), (stage.Height - P(120)) / 2);
                emptyStamp = new((stage.Width - P(51)) / 2, emptyY, P(51), P(51));
                emptyTitle.SetBounds(0, emptyY + P(62), stage.Width, P(25));
                emptyHint.SetBounds(0, emptyY + P(90), stage.Width, P(26));
                return;
            }

            if (wide)
            {
                rail.SetBounds(0, 0, railWidth, stage.Height);
                railTitle.SetBounds(P(14), P(4), Math.Max(1, railWidth - P(31)), P(27));
                roster.ItemHeight = P(40);
                roster.SetBounds(P(8), P(31), Math.Max(1, railWidth - P(20)), Math.Max(1, stage.Height - P(41)));
                detailScroll.SetBounds(railWidth + P(9), 0, Math.Max(1, stage.Width - railWidth - P(9)), stage.Height);
            }
            else
            {
                compact.SetBounds(0, 0, stage.Width, compact.PreferredHeight);
                var y = compact.Bottom + P(10);
                detailScroll.SetBounds(0, y, stage.Width, Math.Max(1, stage.Height - y));
            }
            LayoutDetails(wide);
        }
        finally { arranging = false; }
    }

    private void LayoutDetails(bool wide)
    {
        var width = Math.Max(1, detailScroll.Width);
        var bottom = ArrangeAtWidth();
        if (bottom > detailScroll.ClientSize.Height)
        {
            width = Math.Max(1, width - SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi));
            bottom = ArrangeAtWidth();
        }
        detail.SetBounds(0, detailScroll.AutoScrollPosition.Y, width, bottom);
        var scrollSize = new Size(0, bottom <= detailScroll.ClientSize.Height ? 0 : bottom);
        if (detailScroll.AutoScrollMinSize != scrollSize) detailScroll.AutoScrollMinSize = scrollSize;
        detail.Invalidate();

        int ArrangeAtWidth()
        {
            var inset = P(12);
            var portraitWidth = P(wide && width >= P(403) ? 160 : wide ? 125 : 112);
            var portraitHeight = P(wide ? 118 : 90);
            var bioX = inset + portraitWidth + P(wide ? 16 : 12);
            var textWidth = Math.Max(1, width - inset - P(6) - bioX);
            var roleWidth = Math.Min(textWidth, PixelPaper.TextWidth(residentRole.Text, residentRole.Font) + P(14));
            var dayHeight = selected is { CompanionDay: > 0 } ? P(20) : 0;
            var introTop = P(wide ? 86 : 72) + dayHeight;
            var introHeight = residentIntro.Font.Height + P(5);
            var folioBottom = Math.Max(inset * 2 + portraitHeight, introTop + introHeight + inset);
            folio = new(0, 0, Math.Max(1, width - P(4)), folioBottom);
            preview.SetBounds(inset, inset, portraitWidth, folioBottom - 2 * inset);
            residentKind.SetBounds(bioX, P(wide ? 15 : 12), textWidth, P(19));
            residentName.SetBounds(bioX, P(wide ? 37 : 29), textWidth, P(26));
            residentDay.SetBounds(bioX, P(wide ? 65 : 55), textWidth, dayHeight);
            residentRole.SetBounds(bioX, P(wide ? 65 : 52) + dayHeight, roleWidth, P(wide ? 20 : 19));
            residentIntro.SetBounds(bioX, introTop, textWidth, Math.Max(1, Math.Min(introHeight, folioBottom - introTop - P(4))));
            var atY = folioBottom + P(10);
            for (var i = 0; i < actionGroups.Length; i++)
            {
                var (heading, buttons) = actionGroups[i];
                var headingWidth = Math.Min(width, PixelPaper.TextWidth(heading.Text, heading.Font) + P(8));
                heading.SetBounds(P(2), atY, headingWidth, P(21));
                var ruleStart = Math.Min(width, P(7) + headingWidth);
                actionRules[i] = new(ruleStart, heading.Top + P(11), Math.Max(0, width - P(4) - ruleStart), P(1));
                atY += P(25);
                var x = 0;
                foreach (var (spec, button) in buttons)
                {
                    if (!ShowAction(spec)) continue;
                    var buttonWidth = Math.Min(Math.Max(1, width - P(4)), button.DesignWidth());
                    if (x > 0 && x + buttonWidth > width - P(4)) { x = 0; atY += P(38); }
                    button.SetBounds(x, atY, buttonWidth, P(31));
                    x += buttonWidth + P(6);
                }
                atY += P(43);
            }
            manage.SetBounds(0, atY, manage.DesignWidth(), P(31));
            return atY + P(39);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (add is null) return;
        var g = e.Graphics;
        var px = P(1);
        PixelPaper.Card(g, badge, PixelPaper.Sage, PixelPaper.Outline, px, raised: true);
        PixelPaper.Glyph(g, PaperIcon.House, badge.X + P(10), badge.Y + P(10), P(2), PixelPaper.Ink);
        PixelPaper.Fill(g, new(badge.Right - P(10), badge.Y + P(8), P(2), P(2)), PixelPaper.Warm);
        PixelPaper.Rule(g, badge.Right + P(13), P(68), Math.Max(1, Width - badge.Right - P(31)), px, PixelPaper.Line);
        PixelPaper.Rule(g, P(18), dividerY, Math.Max(1, Width - P(36)), px, PixelPaper.Outline);
        PixelPaper.Rule(g, P(18), footerY, Math.Max(1, Width - P(36)), px, PixelPaper.Line);

        if (capacityMarks.IsEmpty) return;
        for (var i = 0; i < SaveFile.MaxBirds; i++)
        {
            var dot = new Rectangle(capacityMarks.X + P(i * 9), capacityMarks.Y + P(2), P(6), P(6));
            PixelPaper.Card(g, dot, i < occupancy ? PixelPaper.DarkSage : PixelPaper.Sheet, PixelPaper.Outline, px);
        }
    }

    private void PaintFolio(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        var px = P(1);
        PixelPaper.Card(g, folio, PixelPaper.Sheet, PixelPaper.Line, px, raised: true);
        PixelPaper.Card(g, residentRole.Bounds, PixelPaper.Sage, PixelPaper.Line, px);
        foreach (var rule in actionRules) PixelPaper.Fill(g, rule, PixelPaper.Line);
    }

    private void DrawRoster(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= roster.Items.Count) return;
        var bird = (Resident)roster.Items[e.Index];
        var isSelected = e.State.HasFlag(DrawItemState.Selected);
        var g = e.Graphics;
        var area = e.Bounds;
        var px = P(1);
        PixelPaper.Fill(g, area, PixelPaper.Rail);
        var row = new Rectangle(area.X, area.Y + px, area.Width, area.Height - 2 * px);
        if (isSelected)
        {
            PixelPaper.Card(g, row, PixelPaper.Sage, PixelPaper.Outline, px);
            PixelPaper.Fill(g, new(row.Left + px, row.Top + P(6), P(2), row.Height - P(12)), PixelPaper.DarkSage);
        }
        else PixelPaper.Rule(g, row.Left + P(6), row.Bottom, row.Width - P(10), px, PixelPaper.Line);
        var stamp = new Rectangle(area.X + P(7), area.Y + P(5), P(30), area.Height - P(10));
        PixelPaper.Card(g, stamp, PixelPaper.Sheet, PixelPaper.Line, px);
        DrawPortrait(g, bird.Species, Rectangle.Inflate(stamp, -P(4), -P(4)));
        var left = area.X + P(45);
        var textWidth = Math.Max(1, area.Right - left - P(bird.Affection ? 21 : 6));
        var name = new Rectangle(left, area.Y + P(3), textWidth, P(18));
        var kind = new Rectangle(left, area.Y + P(21), textWidth, P(15));
        TextRenderer.DrawText(g, bird.Name, isSelected ? boldFont : Font, name, PixelPaper.Ink, PixelPaper.OneLine);
        TextRenderer.DrawText(g, bird.Kind, smallFont, kind, PixelPaper.Muted, PixelPaper.OneLine);
        if (bird.Affection) PixelPaper.Glyph(g, PaperIcon.Pet, area.Right - P(16), area.Y + P(14), px, PixelPaper.Rust);
        if (isSelected && roster.Focused && e.State.HasFlag(DrawItemState.Focus))
            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(row, -P(4), -P(3)));
    }

    private sealed class FolioIntro : Label
    {
        protected override void OnPaint(PaintEventArgs e) =>
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, PixelPaper.OneLine);
    }

    private void PaintPreview(object? sender, PaintEventArgs e)
    {
        if (selected is not { } bird) return;
        var g = e.Graphics;
        var wide = preview.Width;
        var high = preview.Height;
        var px = P(1);
        var (sky, pale, plant, ground) = bird.Species switch
        {
            "heron" => (Color.FromArgb(218, 226, 216), Color.FromArgb(243, 241, 214), Color.FromArgb(137, 159, 139), Color.FromArgb(181, 198, 171)),
            "gull" => (Color.FromArgb(223, 235, 224), Color.FromArgb(251, 242, 199), Color.FromArgb(153, 175, 164), Color.FromArgb(197, 211, 185)),
            "dove" => (Color.FromArgb(233, 234, 210), Color.FromArgb(250, 240, 212), Color.FromArgb(151, 166, 123), Color.FromArgb(197, 204, 160)),
            _ => (Color.FromArgb(224, 235, 211), Color.FromArgb(250, 237, 185), Color.FromArgb(146, 170, 126), Color.FromArgb(190, 205, 163))
        };
        PixelPaper.Card(g, new(0, 0, wide, high), sky, PixelPaper.Outline, px);
        var sunX = P(16);
        var sunY = P(15);
        var sunSize = P(19);
        PixelPaper.Fill(g, new(sunX + P(3), sunY, sunSize - P(6), sunSize), pale);
        PixelPaper.Fill(g, new(sunX, sunY + P(3), sunSize, sunSize - P(6)), pale);
        if (bird.Species == "heron")
            PixelPaper.Fill(g, new(sunX + P(9), sunY - px, P(13), P(13)), sky);
        PixelPaper.Glyph(g, PaperIcon.Sparkle, wide - P(26), P(26), px, plant);
        PixelPaper.Rule(g, P(21), P(45), P(14), px, pale);
        PixelPaper.Rule(g, wide - P(40), P(55), P(16), px, pale);
        var bank = high - P(29);
        PixelPaper.Fill(g, new(px, bank + P(5), wide - 2 * px, P(11)), ground);
        PixelPaper.Rule(g, P(8), bank + P(4), wide - P(16), px, plant);
        PixelPaper.Rule(g, P(11), bank + P(20), P(24), px, ground);
        PixelPaper.Rule(g, wide - P(33), bank + P(17), P(20), px, ground);
        PixelPaper.Glyph(g, PaperIcon.Leaf, P(8), bank - P(5), px, plant);
        PixelPaper.Glyph(g, PaperIcon.Leaf, wide - P(19), bank - P(3), px, plant);
        DrawPortrait(g, bird.Species, new(P(16), P(21), wide - P(32), bank - P(18)));
    }

    private void DrawPortrait(Graphics graphics, string species, Rectangle area)
    {
        if (area.Width < 1 || area.Height < 1) return;
        if (!portraits.TryGetValue(species, out var portrait))
        {
            var tile = new Bitmap(96, 96, PixelFormat.Format32bppPArgb);
            using (var canvas = Graphics.FromImage(tile)) drawSprite(canvas, species, 48, 86, 1);
            var (left, top, right, bottom) = (tile.Width, tile.Height, -1, -1);
            for (var y = 0; y < tile.Height; y++)
            for (var x = 0; x < tile.Width; x++)
            {
                if (tile.GetPixel(x, y).A == 0) continue;
                left = Math.Min(left, x); top = Math.Min(top, y);
                right = Math.Max(right, x); bottom = Math.Max(bottom, y);
            }
            if (right < left) { tile.Dispose(); return; }
            portrait = (tile, Rectangle.FromLTRB(left, top, right + 1, bottom + 1));
            portraits.Add(species, portrait);
        }
        var scale = Math.Min(area.Width / (double)portrait.Ink.Width, area.Height / (double)portrait.Ink.Height);
        if (scale >= 2) scale = Math.Floor(scale); // Prefer whole pixel multiples where they fit.
        var width = Math.Max(1, (int)Math.Round(portrait.Ink.Width * scale));
        var height = Math.Max(1, (int)Math.Round(portrait.Ink.Height * scale));
        var at = new Rectangle(area.X + (area.Width - width) / 2, area.Bottom - height, width, height);
        var state = graphics.Save();
        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.DrawImage(portrait.Image, at, portrait.Ink, GraphicsUnit.Pixel);
        graphics.Restore(state);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        introHint.Dispose();
        titleFont.Dispose(); smallFont.Dispose(); boldFont.Dispose(); metaFont.Dispose();
        foreach (var portrait in portraits.Values) portrait.Image.Dispose();
        portraits.Clear();
    }
}
