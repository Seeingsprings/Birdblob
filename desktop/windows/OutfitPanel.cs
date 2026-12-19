namespace Birdblob.Windows;

internal sealed class OutfitPanel : Panel
{
    internal sealed record Entry(string? ResidentId, string Species, string Label, bool ChristmasHat)
    {
        public override string ToString() => Label;
    }

    internal readonly record struct OutfitLayout(Rectangle Label, Rectangle Picker, Rectangle None, Rectangle Hat,
        Rectangle AllOn, Rectangle AllOff, Rectangle Portrait, int ContentHeight);

    private readonly ComboBox resident = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label label;
    private readonly PaperButton none, christmas, allOn, allOff;
    private readonly string selectedDescription;
    private readonly Panel portrait = new() { BackColor = PixelPaper.Sheet };
    private Entry[] choices = [];
    private string? linkedResidentId;
    private bool syncing, arranging;
    private Entry? Selected => resident.SelectedItem as Entry;

    internal OutfitPanel(Func<string, string, string, string> t, Action<string> select, Action<Entry, bool> wear,
        Action<bool> wearAll, Action<Graphics, Entry, int, int, int> draw)
    {
        BackColor = PixelPaper.Cream;
        ForeColor = PixelPaper.Ink;
        selectedDescription = t("当前装束", "目前裝束", "Current outfit");
        label = new() { Text = t("给谁换装？", "給誰換裝？", "Who’s dressing up?"), ForeColor = PixelPaper.Muted,
            TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true };
        resident.AccessibleName = t("选择小鸟", "選擇小鳥", "Choose a bird");
        resident.SelectedIndexChanged += (_, _) =>
        {
            if (syncing) return;
            UpdateChoice();
            if (Selected?.ResidentId is { } id) select(id);
        };
        none = Choice(t("不戴", "不戴", "None"), PaperIcon.Remove, false);
        christmas = Choice(t("圣诞帽", "聖誕帽", "Christmas hat"), PaperIcon.Hat, true);
        allOn = Bulk(t("全部戴帽", "全部戴帽", "All wear hats"), PaperIcon.Hat, true);
        allOff = Bulk(t("全部摘帽", "全部摘帽", "Remove all hats"), PaperIcon.Remove, false);
        portrait.Paint += (_, e) =>
        {
            PixelPaper.Card(e.Graphics, portrait.ClientRectangle, PixelPaper.Sheet, PixelPaper.Line, P(1));
            if (Selected is not { } bird) return;
            var scale = Math.Min(Math.Max(1, P(3)), Math.Min(portrait.Width / 70, portrait.Height / 74));
            if (scale > 0) draw(e.Graphics, bird, portrait.Width / 2, (portrait.Height + 50 * scale) / 2, scale);
        };
        Controls.AddRange([label, resident, none, christmas, allOn, allOff, portrait]);
        UpdateChoice();

        PaperButton Choice(string text, PaperIcon icon, bool hat)
        {
            var button = new PaperButton(icon, PaperButton.Kind.Tab) { Text = text, UseMnemonic = false };
            button.Click += (_, _) => { if (Selected is { } bird && bird.ChristmasHat != hat) wear(bird, hat); };
            return button;
        }
        PaperButton Bulk(string text, PaperIcon icon, bool hat)
        {
            var button = new PaperButton(icon, PaperButton.Kind.Quiet) { Text = text, UseMnemonic = false };
            button.Click += (_, _) => wearAll(hat);
            return button;
        }
    }

    internal void RefreshChoices(IReadOnlyList<Entry> entries, string? preferredResident)
    {
        var previous = Selected;
        var preferResident = preferredResident is not null && preferredResident != linkedResidentId;
        linkedResidentId = preferredResident;
        syncing = true;
        try
        {
            if (!choices.SequenceEqual(entries))
            {
                choices = entries.ToArray();
                resident.BeginUpdate();
                try { resident.Items.Clear(); resident.Items.AddRange(choices); }
                finally { resident.EndUpdate(); }
            }
            var index = preferResident ? Array.FindIndex(choices, item => item.ResidentId == preferredResident) : -1;
            if (index < 0 && previous is not null)
                index = Array.FindIndex(choices, item => previous.ResidentId is { } id
                    ? item.ResidentId == id : item.ResidentId is null && item.Species == previous.Species);
            if (index < 0 && previous is not null)
                index = Array.FindIndex(choices, item => item.Species == previous.Species);
            if (index < 0 && preferredResident is not null)
                index = Array.FindIndex(choices, item => item.ResidentId == preferredResident);
            resident.SelectedIndex = choices.Length == 0 ? -1 : Math.Max(0, index);
        }
        finally { syncing = false; }
        UpdateChoice();
        FitPickerMenu();
    }

    private void FitPickerMenu() => resident.DropDownWidth = Math.Max(resident.Width,
        choices.Select(entry => TextRenderer.MeasureText(entry.Label, resident.Font).Width).DefaultIfEmpty(0).Max() + P(26));

    private void UpdateChoice()
    {
        var bird = Selected;
        none.Enabled = christmas.Enabled = bird is not null;
        none.Selected = bird is { ChristmasHat: false };
        christmas.Selected = bird is { ChristmasHat: true };
        none.AccessibleDescription = none.Selected ? selectedDescription : "";
        christmas.AccessibleDescription = christmas.Selected ? selectedDescription : "";
        portrait.Invalidate();
    }

    private int P(int value) => PixelUi.Px(this, value);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (arranging || allOff is null || Width < 1 || Height < 1) return;
        arranging = true;
        try
        {
            var layout = Measure(Width);
            var scroll = layout.ContentHeight > Height;
            if (scroll) layout = Measure(Math.Max(1, Width - P(22)));
            AutoScrollMinSize = scroll ? new(0, layout.ContentHeight) : Size.Empty;
            AutoScroll = scroll;
            var offset = scroll ? AutoScrollPosition : Point.Empty;
            Move(label, layout.Label);
            Move(resident, layout.Picker);
            Move(none, layout.None);
            Move(christmas, layout.Hat);
            Move(allOn, layout.AllOn);
            Move(allOff, layout.AllOff);
            Move(portrait, layout.Portrait);
            FitPickerMenu();

            OutfitLayout Measure(int width) => MeasureLayout(new(width, Height), DeviceDpi, resident.PreferredHeight,
                new(none.DesignWidth(), christmas.DesignWidth()), new(allOn.DesignWidth(), allOff.DesignWidth()));
            void Move(Control control, Rectangle bounds) { bounds.Offset(offset); control.Bounds = bounds; }
        }
        finally { arranging = false; }
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        PerformLayout();
        portrait.Invalidate();
    }

    internal static OutfitLayout MeasureLayout(Size viewport, int dpi, int pickerHeight, Size single, Size bulk)
    {
        int Px(int n) => (n * dpi + 48) / 96;
        var side = viewport.Height < Px(246) && viewport.Width >= Px(284);
        var width = side ? Math.Min(Px(245), viewport.Width - Px(90)) : viewport.Width;
        var title = new Rectangle(0, 0, width, Px(23));
        var picker = new Rectangle(0, title.Bottom + Px(3), Math.Min(width, Px(280)), pickerHeight);
        var (none, hat) = Row(picker.Bottom + Px(7), single);
        var (on, off) = Row(hat.Bottom + Px(9), bulk);
        var x = side ? width + Px(10) : 0;
        var y = side ? 0 : off.Bottom + Px(10);
        var height = Math.Max(viewport.Height, Math.Max(off.Bottom, y + Px(74)));
        return new(title, picker, none, hat, on, off, new(x, y, viewport.Width - x, height - y), height);

        (Rectangle, Rectangle) Row(int top, Size widths)
        {
            var gap = Px(7);
            var h = Px(31);
            return widths.Width + gap + widths.Height <= width
                ? (new(0, top, widths.Width, h), new(widths.Width + gap, top, widths.Height, h))
                : (new(0, top, Math.Min(width, widths.Width), h), new(0, top + h + Px(4), Math.Min(width, widths.Height), h));
        }
    }
}
