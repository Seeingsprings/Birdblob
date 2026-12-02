using System.Runtime.InteropServices;

namespace Birdblob.Windows;

internal sealed record MenuChoice(string? Text, Action? Run = null, IReadOnlyList<MenuChoice>? Children = null,
    bool Enabled = true, bool Checked = false, PaperIcon Icon = PaperIcon.None, bool Heading = false)
{
    internal static readonly MenuChoice Divider = new(Text: null);
}

internal sealed class DesktopMenu : IDisposable
{
    private const uint TrackRightButton = 0x0002, NoNotify = 0x0080, ReturnCommand = 0x0100;
    private const uint Disabled = 0x0003, Checked = 0x0008, Submenu = 0x0010, Separator = 0x0800;
    private MenuAnchor? anchor;
    private bool disposed;
    internal bool IsOpen { get; private set; }

    // The moving bird window never owns a menu. Windows tracks the popup against a
    // stationary foreground window and handles keys, submenus, and outside clicks.
    internal Action? Choose(IReadOnlyList<MenuChoice> entries, Point screen, Form? owner = null)
    {
        if (disposed || IsOpen || entries.Count == 0) return null;
        var handlers = new Dictionary<uint, Action>();
        var target = DisplayTarget.From(Screen.FromPoint(screen));
        using var paper = SystemInformation.HighContrast ? null : new PaperPopup(target.Dpi, target.Area.Height);
        var themed = paper is not null;
        var menu = Build(entries, handlers, paper);
        if (menu == 0 && themed)
        {
            themed = false;
            handlers.Clear();
            menu = Build(entries, handlers, null);
        }
        if (menu == 0) return null;

        var previous = Native.GetForegroundWindow();
        nint hwnd = 0;
        var useAnchor = owner is null || owner.IsDisposed || !owner.Visible;
        IsOpen = true;
        try
        {
            if (useAnchor)
            {
                anchor ??= new MenuAnchor();
                hwnd = anchor.OpenAt(screen);
                if (hwnd == 0) return null;
                Native.SetForegroundWindow(hwnd);
            }
            else hwnd = owner!.Handle;

            if (themed) paper!.Connect(hwnd);
            uint selection = Native.TrackPopupMenuEx(menu, ReturnCommand | TrackRightButton | (themed ? 0 : NoNotify),
                screen.X, screen.Y, hwnd, 0);
            // The posted no-op completes the foreground transition before the next popup.
            Native.PostMessage(hwnd, 0, 0, 0);
            return handlers.GetValueOrDefault(selection);
        }
        finally
        {
            if (useAnchor && hwnd != 0)
            {
                // Restore the previous app after Esc or a selection. An outside
                // click may already have activated some other window.
                if (previous != 0 && previous != hwnd && Native.GetForegroundWindow() == hwnd && Native.IsWindow(previous))
                    Native.SetForegroundWindow(previous);
                if (anchor is { IsDisposed: false }) anchor.Hide();
            }
            Native.DestroyMenu(menu);
            IsOpen = false;
            if (disposed) DisposeAnchor();
        }
    }

    private static nint Build(IReadOnlyList<MenuChoice> entries, Dictionary<uint, Action> handlers, PaperPopup? paper)
    {
        var menu = Native.CreatePopupMenu();
        if (menu == 0) return 0;
        paper?.Prepare(menu);
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (entry.Text is null)
            {
                if (paper?.Insert(menu, (uint)i, entry, 0, 0, 0) ?? Native.AppendMenu(menu, Separator, 0, null)) continue;
                Native.DestroyMenu(menu);
                return 0;
            }
            var flags = (entry.Enabled ? 0u : Disabled) | (entry.Checked ? Checked : 0);
            var label = entry.Text.Replace("&", "&&", StringComparison.Ordinal);
            if (entry.Children is { Count: > 0 } children)
            {
                var child = Build(children, handlers, paper);
                if (child != 0 && (paper?.Insert(menu, (uint)i, entry, 0, flags, child)
                    ?? Native.AppendMenu(menu, flags | Submenu, unchecked((nuint)child), label))) continue;
                if (child != 0) Native.DestroyMenu(child);
                Native.DestroyMenu(menu);
                return 0;
            }
            var id = 0u;
            if (entry.Enabled && entry.Run is { } action)
            {
                id = (uint)(handlers.Count + 1);
                handlers.Add(id, action);
            }
            var state = id == 0 ? flags | Disabled : flags;
            if (paper?.Insert(menu, (uint)i, entry, id, state, 0) ?? Native.AppendMenu(menu, state, id, label)) continue;
            Native.DestroyMenu(menu);
            return 0;
        }
        return menu;
    }

    internal void Close()
    {
        if (IsOpen) Native.EndMenu();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (IsOpen) Close();
        else DisposeAnchor();
    }

    private void DisposeAnchor() { anchor?.Dispose(); anchor = null; }

    // A transparent one-pixel activation target, created only on the first menu click.
    private sealed class MenuAnchor : Form
    {
        public MenuAnchor()
        {
            Text = "Birdblob menu owner";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            ClientSize = new(1, 1);
            Opacity = 0;
        }
        protected override CreateParams CreateParams
        {
            get { var settings = base.CreateParams; settings.ExStyle |= 0x80; return settings; }
        }
        internal nint OpenAt(Point screen)
        {
            Location = screen;
            Show();
            return IsDisposed ? 0 : Handle;
        }
    }

    private static class Native
    {
        [DllImport("user32.dll")] internal static extern nint CreatePopupMenu();
        [DllImport("user32.dll", EntryPoint = "AppendMenuW", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool AppendMenu(nint menu, uint flags, nuint id, string? text);
        [DllImport("user32.dll")] internal static extern uint TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint owner, nint parameters);
        [DllImport("user32.dll")] internal static extern bool DestroyMenu(nint menu);
        [DllImport("user32.dll")] internal static extern bool EndMenu();
        [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(nint window);
        [DllImport("user32.dll")] internal static extern bool IsWindow(nint window);
        [DllImport("user32.dll", EntryPoint = "PostMessageW")] internal static extern bool PostMessage(nint window, uint message, nint wParam, nint lParam);
    }
}
