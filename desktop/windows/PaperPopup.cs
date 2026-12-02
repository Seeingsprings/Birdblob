using System.Runtime.InteropServices;

namespace Birdblob.Windows;

// Styles HMENU rows while Windows retains ownership of keyboard input, focus, submenus and dismissal.
internal sealed class PaperPopup(float dpi, int workingHeight) : NativeWindow, IDisposable
{
    private readonly List<MenuChoice> choices = [];
    private readonly Font font = new("Microsoft YaHei UI", 14 * dpi, GraphicsUnit.Pixel);
    private readonly nint brush = CreateSolidBrush(ColorTranslator.ToWin32(PixelPaper.Sheet));
    private int P(int n) => Math.Max(1, (int)Math.Round(n * dpi));

    internal void Connect(nint owner) => AssignHandle(owner);

    internal void Prepare(nint menu)
    {
        var info = new MenuInfo { Size = (uint)Marshal.SizeOf<MenuInfo>(), Mask = 0x02 | 0x01,
            Background = brush, MaximumHeight = (uint)Math.Max(1, workingHeight - P(16)) };
        SetMenuInfo(menu, in info);
    }

    internal bool Insert(nint menu, uint position, MenuChoice choice, uint id, uint state, nint submenu)
    {
        choices.Add(choice);
        var type = 0x100u | (choice.Text is null ? 0x800u : 0); // MFT_OWNERDRAW | optional MFT_SEPARATOR
        var info = new MenuItemInfo
        {
            Size = (uint)Marshal.SizeOf<MenuItemInfo>(), Mask = 0x100 | 0x20 | 0x02 | 0x01,
            Type = type, State = state, Id = id, Data = (nuint)choices.Count,
        };
        if (submenu != 0) { info.Mask |= 0x04; info.Submenu = submenu; }
        if (choice.Text is { } text) { info.Mask |= 0x40; info.Text = text.Replace("&", "&&", StringComparison.Ordinal); }
        return InsertMenuItem(menu, position, true, in info);
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x002C && message.WParam == 0) // WM_MEASUREITEM
        {
            var measure = Marshal.PtrToStructure<MeasureItem>(message.LParam);
            if (measure.Type == 1 && TryChoice(measure.Data, out var item))
            {
                measure.Height = (uint)P(item.Text is null ? 9 : item.Heading ? 38 : 30);
                measure.Width = item.Text is null ? 1u : (uint)Math.Max(P(164),
                    PixelPaper.TextWidth(item.Text, font) + P(65));
                Marshal.StructureToPtr(measure, message.LParam, false);
                message.Result = 1;
                return;
            }
        }
        else if (message.Msg == 0x002B && message.WParam == 0) // WM_DRAWITEM
        {
            var draw = Marshal.PtrToStructure<DrawItem>(message.LParam);
            if (draw.Type == 1 && TryChoice(draw.Data, out var item))
            {
                Paint(draw, item);
                message.Result = 1;
                return;
            }
        }
        else if (message.Msg == 0x0120) // WM_MENUCHAR: Win32 asks owner-drawn menus to handle letter keys.
        {
            var initial = (char)(message.WParam.ToInt64() & 0xffff);
            var matching = new List<(int Index, bool Submenu)>();
            var selected = -1;
            var count = GetMenuItemCount(message.LParam);
            for (var i = 0; i < count; i++)
            {
                var info = new MenuItemInfo { Size = (uint)Marshal.SizeOf<MenuItemInfo>(), Mask = 0x20 | 0x01 | 0x04 };
                if (!GetMenuItemInfo(message.LParam, (uint)i, true, ref info)) continue;
                if ((info.State & 0x80) != 0) selected = i;
                if ((info.State & 0x03) == 0 && TryChoice(info.Data, out var item) && item.Text is { Length: > 0 } text
                    && char.ToUpperInvariant(text[0]) == char.ToUpperInvariant(initial))
                    matching.Add((i, info.Submenu != 0));
            }
            if (matching.Count > 0)
            {
                var next = matching.FindIndex(x => x.Index > selected);
                var (index, submenu) = matching[next < 0 ? 0 : next];
                message.Result = index | ((matching.Count == 1 && !submenu ? 2 : 3) << 16); // MNC_EXECUTE / MNC_SELECT
                return;
            }
        }
        base.WndProc(ref message);
    }

    private bool TryChoice(nuint data, out MenuChoice item)
    {
        if (data > 0 && data <= (nuint)choices.Count) { item = choices[(int)data - 1]; return true; }
        item = null!;
        return false;
    }

    private void Paint(DrawItem row, MenuChoice item)
    {
        using var g = Graphics.FromHdc(row.Dc);
        var rect = Rectangle.FromLTRB(row.Left, row.Top, row.Right, row.Bottom);
        var px = P(1);
        PixelPaper.Fill(g, rect, PixelPaper.Sheet);
        if (item.Text is null)
        {
            PixelPaper.Rule(g, rect.Left + P(13), rect.Top + rect.Height / 2, rect.Width - P(26), px, PixelPaper.Line);
            return;
        }
        var selected = (row.State & 0x0001) != 0;
        var disabled = !item.Enabled || (row.State & 0x0006) != 0;
        var add = item.Icon == PaperIcon.Add;
        var highlight = Rectangle.Inflate(rect, -P(4), -P(2));
        if (item.Heading || selected || add && !disabled)
        {
            PixelPaper.Card(g, highlight, selected && !item.Heading ? PixelPaper.Active : PixelPaper.Sage, PixelPaper.Outline, px, raised: true);
            if (selected && !item.Heading)
                PixelPaper.Rule(g, highlight.Left + px, highlight.Bottom - 2 * px, highlight.Width - 2 * px, px, PixelPaper.DarkSage);
        }
        var accent = disabled && !item.Heading ? PixelPaper.Disabled : item.Icon == PaperIcon.Remove ? PixelPaper.Rust : PixelPaper.Ink;
        var center = rect.Top + rect.Height / 2;
        if (item.Icon != PaperIcon.None || item.Checked)
        {
            var tile = new Rectangle(rect.Left + P(10), center - P(10), P(21), P(21));
            PixelPaper.Card(g, tile, selected || add ? PixelPaper.Sheet : PixelPaper.Rail, PixelPaper.Line, px);
            PixelPaper.Glyph(g, item.Checked ? PaperIcon.Check : item.Icon, tile.Left + P(5), center - 5 * px, px, accent);
        }
        var left = rect.Left + P(40);
        var area = Rectangle.FromLTRB(left, rect.Top, Math.Max(left, rect.Right - P(23)), rect.Bottom);
        TextRenderer.DrawText(g, item.Text, font, area, accent, PixelPaper.OneLine);
        // Windows draws the submenu arrow after WM_DRAWITEM.
    }

    public void Dispose()
    {
        if (Handle != 0) ReleaseHandle();
        font.Dispose();
        if (brush != 0) DeleteObject(brush);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MenuItemInfo
    {
        public uint Size, Mask, Type, State, Id;
        public nint Submenu, CheckedBitmap, UncheckedBitmap;
        public nuint Data;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Text;
        public uint TextLength;
        public nint Bitmap;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MenuInfo
    {
        public uint Size, Mask, Style, MaximumHeight;
        public nint Background;
        public uint HelpId;
        public nuint Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MeasureItem
    {
        public uint Type, ControlId, ItemId, Width, Height;
        public nuint Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DrawItem
    {
        public uint Type, ControlId, ItemId, Action, State;
        public nint Item, Dc;
        public int Left, Top, Right, Bottom;
        public nuint Data;
    }

    [DllImport("user32.dll")] private static extern bool SetMenuInfo(nint menu, in MenuInfo info);
    [DllImport("user32.dll", EntryPoint = "InsertMenuItemW")]
    private static extern bool InsertMenuItem(nint menu, uint item, bool byPosition, in MenuItemInfo info);
    [DllImport("user32.dll", EntryPoint = "GetMenuItemInfoW")]
    private static extern bool GetMenuItemInfo(nint menu, uint item, bool byPosition, ref MenuItemInfo info);
    [DllImport("user32.dll")] private static extern int GetMenuItemCount(nint menu);
    [DllImport("gdi32.dll")] private static extern nint CreateSolidBrush(int color);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint item);
}
