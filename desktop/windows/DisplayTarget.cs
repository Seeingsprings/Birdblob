using System.Runtime.InteropServices;

namespace Birdblob.Windows;

internal readonly record struct DisplayTarget(string Name, Rectangle Area, float Dpi)
{
    public static DisplayTarget From(Screen screen)
    {
        var bounds = screen.Bounds;
        var monitor = MonitorFromPoint(new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2), 2);
        var dpi = monitor != 0 && GetDpiForMonitor(monitor, 0, out var x, out _) == 0 && x > 0 ? x / 96f : 1;
        return new(screen.DeviceName, screen.WorkingArea, dpi);
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativePoint(int x, int y) { public readonly int X = x, Y = y; }
    [DllImport("user32.dll")] private static extern nint MonitorFromPoint(NativePoint point, uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);
}
