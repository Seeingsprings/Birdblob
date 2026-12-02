using System.ComponentModel;

namespace Birdblob.Windows;

internal static class PixelUi
{
    internal static readonly Color Paper = Color.FromArgb(248, 246, 237), Ink = Color.FromArgb(65, 72, 62),
        Surface = Color.FromArgb(255, 253, 246), Sage = Color.FromArgb(221, 233, 211), Line = Color.FromArgb(188, 197, 178),
        Soft = Color.FromArgb(96, 108, 90), Wash = Color.FromArgb(239, 241, 229),
        RemoveInk = Color.FromArgb(128, 49, 41);

    internal static void Prepare(Form form, bool large, float displayScale = 1)
    {
        // The panel layouts use physical client coordinates, as do the desktop sprites.
        // Scale the text within that layout so high-DPI system fonts cannot clip labels.
        form.AutoScaleMode = AutoScaleMode.None;
        var font = new Font("Microsoft YaHei UI", (large ? 16 : 14) * Math.Clamp(displayScale, 1, 1.25f), GraphicsUnit.Pixel);
        form.Font = font;
        form.Disposed += (_, _) => font.Dispose();
    }

    internal static Form Window(string title, Size preferred, DisplayTarget target, bool large, Size? minimum = null)
    {
        var form = new Form
        {
            Text = title, StartPosition = FormStartPosition.Manual, Location = target.Area.Location + new Size(10, 10),
            AutoScaleDimensions = new(96, 96), AutoScaleMode = AutoScaleMode.Dpi,
            ClientSize = preferred, MinimizeBox = false, BackColor = Paper, ForeColor = Ink
        };
        // WinForms scales the layout when the form moves; point fonts track the receiving monitor.
        var font = new Font("Microsoft YaHei UI", large ? 12.25f : 11f);
        form.Font = font;
        form.Disposed += (_, _) => font.Dispose();
        var limits = minimum ?? new(380, 310);
        form.Load += (_, _) => FitWindow(form, preferred, target.Area, target.Dpi, limits, center: true);
        form.DpiChanged += (_, e) =>
        {
            var area = Screen.FromRectangle(e.SuggestedRectangle).WorkingArea;
            var dpi = e.DeviceDpiNew / 96f;
            form.MinimumSize = Size.Empty;
            form.BeginInvoke(() =>
            {
                if (!form.IsDisposed) FitWindow(form, preferred, area, dpi, limits, center: false);
            });
        };
        return form;
    }

    private static void FitWindow(Form form, Size preferred, Rectangle area, float dpi, Size minimum, bool center)
    {
        var width = Math.Max(1, area.Width - 16);
        var height = Math.Max(1, area.Height - 16);
        int Scale(int n) => (int)Math.Round(n * dpi);
        form.MinimumSize = new(Math.Min(width, Scale(minimum.Width)), Math.Min(height, Scale(minimum.Height)));
        var frame = form.Size - form.ClientSize;
        var target = center ? new Size(Scale(preferred.Width), Scale(preferred.Height)) + frame : form.Size;
        target = new(Math.Min(width, target.Width), Math.Min(height, target.Height));
        var x = center ? area.Left + (area.Width - target.Width) / 2 : Math.Clamp(form.Left, area.Left, area.Right - target.Width);
        var y = center ? area.Top + (area.Height - target.Height) / 2 : Math.Clamp(form.Top, area.Top, area.Bottom - target.Height);
        if (form.WindowState == FormWindowState.Normal) form.Bounds = new(new(x, y), target);
    }

    internal static int Px(Control control, int value) => (value * control.DeviceDpi + 48) / 96;

    internal static void SizePicker(ComboBox picker, int minimum = 118)
    {
        void Fit()
        {
            var widest = picker.Items.Cast<object>().Select(x => TextRenderer.MeasureText(picker.GetItemText(x), picker.Font).Width)
                .DefaultIfEmpty(0).Max();
            picker.Width = Math.Max(Px(picker, minimum), widest + Px(picker, 38));
            picker.DropDownWidth = picker.Width;
        }
        picker.FontChanged += (_, _) => Fit();
        picker.HandleCreated += (_, _) => Fit();
        picker.DpiChangedAfterParent += (_, _) => Fit();
        Fit();
    }

    internal static Panel ScrollPage(out TableLayoutPanel stack, int padding = 16)
    {
        stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, Padding = new(padding)
        };
        stack.ColumnStyles.Add(new(SizeType.Percent, 100));
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Paper };
        scroll.Controls.Add(stack);
        return scroll;
    }

    internal static void Stack(TableLayoutPanel stack, Control control)
    {
        control.Dock = DockStyle.Top;
        stack.Controls.Add(control, 0, stack.RowCount++);
    }

    internal static Label TextLine(string value, bool heading = false)
    {
        var label = new Label { Text = value, AutoSize = true, Margin = new(0, 2, 0, 6) };
        if (heading)
        {
            label.FontChanged += (_, _) => label.Invalidate();
            label.Paint += (_, e) =>
            {
                // Headings have their own bold, roomier type without keeping a GDI font per card.
                e.Graphics.Clear(label.Parent?.BackColor ?? Paper);
                using var font = new Font(label.Font.FontFamily, label.Font.Size, FontStyle.Bold, label.Font.Unit);
                TextRenderer.DrawText(e.Graphics, label.Text, font, label.ClientRectangle, Ink,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
        }
        return label;
    }

    public static void Style(Control control)
    {
        control.ForeColor = Ink;
        if (control is Button button)
        {
            button.UseVisualStyleBackColor = false; button.FlatStyle = FlatStyle.Flat; button.BackColor = Surface;
            button.FlatAppearance.BorderColor = Line; button.FlatAppearance.MouseOverBackColor = Wash;
            button.FlatAppearance.MouseDownBackColor = Sage;
            button.Padding = new(7, 3, 7, 3);
        }
        else if (control is Form) control.BackColor = Paper;
        else if (control is TextBox or ComboBox) control.BackColor = Surface;
        else if (control is CheckBox check && check.Appearance == Appearance.Button)
        {
            check.FlatStyle = FlatStyle.Flat; check.FlatAppearance.BorderColor = Line;
            check.FlatAppearance.CheckedBackColor = Sage; check.FlatAppearance.MouseOverBackColor = Wash;
            check.Padding = new(7, 2, 7, 2);
        }
        foreach (Control child in control.Controls) Style(child);
    }

}

internal sealed class PercentSlider : FlowLayoutPanel
{
    private readonly TrackBar track = new() { Minimum = 0, Maximum = 100, SmallChange = 1, LargeChange = 5, Width = 151, TickStyle = TickStyle.None, AutoSize = false, Height = 29 };
    private readonly Label number = new() { AutoSize = true, Margin = new(5, 8, 0, 0) };
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal int Value { get => track.Value; set => track.Value = Math.Clamp(value, 0, 100); }
    internal PercentSlider(int value, string name)
    {
        AutoSize = true; WrapContents = false; track.AccessibleName = name;
        Controls.AddRange([track, number]); track.ValueChanged += (_, _) => UpdateNumber();
        HandleCreated += (_, _) => FitTrack();
        DpiChangedAfterParent += (_, _) => FitTrack();
        Value = value; UpdateNumber();
        void FitTrack() => track.Width = PixelUi.Px(this, 180);
    }
    private void UpdateNumber() => number.Text = track.Value + "%";
}
