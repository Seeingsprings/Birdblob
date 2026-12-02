namespace Birdblob.Windows;

internal sealed class SettingsDeck : Panel
{
    private readonly Panel pages = new() { Dock = DockStyle.Fill };
    private readonly FlowLayoutPanel sidebar = new()
    {
        Dock = DockStyle.Left, FlowDirection = FlowDirection.TopDown, WrapContents = false,
        AutoScroll = true, Padding = new(9), BackColor = PixelUi.Wash
    };
    private readonly Panel top = new() { Dock = DockStyle.Top, Padding = new(12, 8, 12, 8), BackColor = PixelUi.Wash };
    private readonly ComboBox picker = new() { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly List<(Button Link, Panel Page)> sections = [];
    private readonly bool large;
    private int current = -1;

    public SettingsDeck(string category, bool large)
    {
        this.large = large;
        Dock = DockStyle.Fill;
        picker.AccessibleName = category;
        top.Controls.Add(picker);
        Controls.Add(pages); Controls.Add(top); Controls.Add(sidebar);
        picker.SelectionChangeCommitted += (_, _) => SelectSection(picker.SelectedIndex);
        Resize += (_, _) => FitNavigation();
        FontChanged += (_, _) => FitNavigation();
        DpiChangedAfterParent += (_, _) => FitNavigation();
    }

    public TableLayoutPanel AddSection(string title, string note)
    {
        var index = sections.Count;
        var page = PixelUi.ScrollPage(out var stack, 16);
        page.BackColor = PixelUi.Surface;
        page.Visible = false;
        page.AccessibleName = title;
        pages.Controls.Add(page);
        var heading = new Label { Text = title, AutoSize = true, Margin = new(0, 2, 0, 7) };
        var headingFont = new Font("Microsoft YaHei UI", large ? 15.5f : 14.5f, FontStyle.Bold);
        heading.Font = headingFont;
        heading.Disposed += (_, _) => headingFont.Dispose();
        PixelUi.Stack(stack, heading);
        var summary = PixelUi.TextLine(note);
        summary.ForeColor = PixelUi.Soft;
        summary.Margin = new(0, 0, 0, 11);
        PixelUi.Stack(stack, summary);
        var button = new Button { Text = title, AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new(0, 0, 0, 5) };
        button.Click += (_, _) => SelectSection(index);
        sidebar.Controls.Add(button);
        picker.Items.Add(title);
        sections.Add((button, page));
        return stack;
    }

    public void OpenSection(int index)
    {
        SelectSection(index);
        FitNavigation();
    }

    private void SelectSection(int index)
    {
        if (index < 0 || index >= sections.Count) return;
        current = index;
        picker.SelectedIndex = index;
        for (var i = 0; i < sections.Count; i++)
        {
            var (link, page) = sections[i];
            page.Visible = i == current;
            link.FlatAppearance.BorderSize = i == current ? 1 : 0;
            link.BackColor = i == current ? PixelUi.Sage : PixelUi.Wash;
        }
        sections[index].Page.BringToFront();
    }

    private void FitNavigation()
    {
        var wide = Width >= PixelUi.Px(this, 555);
        SuspendLayout();
        sidebar.Visible = wide;
        top.Visible = !wide;
        if (wide)
        {
            var linkWidth = sections.Select(x => TextRenderer.MeasureText(x.Link.Text, x.Link.Font).Width).DefaultIfEmpty(0).Max();
            sidebar.Width = Math.Max(PixelUi.Px(this, 160), linkWidth + sidebar.Padding.Horizontal + PixelUi.Px(this, 24));
            foreach (var (link, _) in sections)
                link.MinimumSize = new(sidebar.Width - sidebar.Padding.Horizontal - PixelUi.Px(this, 4), PixelUi.Px(this, 33));
        }
        top.Height = Math.Max(PixelUi.Px(this, 40), picker.PreferredHeight + top.Padding.Vertical);
        ResumeLayout(true);
    }
}
