using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace Birdblob.Windows;

internal readonly record struct CaretIdentity(nint Window, nint Control, nint NativeCaret, string? RuntimeId);
internal readonly record struct CaretSample(Rectangle Bounds, CaretIdentity Identity);

internal sealed class DesktopCaret : IDisposable
{
    private const int PollInterval = 120, MaxAge = 300;
    private Focus current;
    private int generation;
    private long nextAttempt;
    private nint nativeOwner;
    private AutomationWorker? worker;

    internal CaretSample? Poll(bool enabled)
    {
        if (!enabled) { Clear(); return null; }
        var foreground = ReadFocus();
        if (foreground.Focus != current)
        {
            Clear();
            current = foreground.Focus;
        }
        if (current == default) return null;
        var info = foreground.Info;
        if (info.CaretWindow != 0 && NativeBounds(info) is { } native && WithinWindow(current.Window, native))
        {
            if (nativeOwner != info.CaretWindow)
            {
                Interlocked.Increment(ref generation);
                nativeOwner = info.CaretWindow;
            }
            return new(native, new(current.Window, current.Control, nativeOwner, null));
        }
        if (nativeOwner != 0)
        {
            Interlocked.Increment(ref generation);
            nativeOwner = 0;
            nextAttempt = 0;
        }

        var now = Environment.TickCount64;
        var ticket = Volatile.Read(ref generation);
        worker ??= new(this);
        if (now >= nextAttempt)
        {
            worker.Request(current, ticket);
            nextAttempt = now + PollInterval;
        }
        if (worker.Latest is { } result && result.Generation == ticket && result.Focus == current &&
            Fresh(result.ObservedAt, now) && result.Sample is { } sample && WithinWindow(current.Window, sample.Bounds))
            return sample;
        return null;
    }

    internal void Clear()
    {
        if (current == default) return;
        Interlocked.Increment(ref generation);
        current = default;
        nativeOwner = 0;
        nextAttempt = 0;
    }

    public void Dispose()
    {
        Clear();
        worker?.Dispose();
    }

    internal static bool Fresh(long observed, long now) => now >= observed && now - observed <= MaxAge;

    private readonly record struct Focus(nint Window, nint Control, uint Process);
    private readonly record struct Observation(Focus Focus, int Generation);
    private sealed record Result(Focus Focus, int Generation, long ObservedAt, CaretSample? Sample);

    private sealed class AutomationWorker : IDisposable
    {
        private readonly BlockingCollection<Observation> queue = new(1);
        private Result? latest;
        private bool busy;
        private readonly object gate = new();
        internal Result? Latest => Volatile.Read(ref latest);

        internal AutomationWorker(DesktopCaret owner)
        {
            var thread = new Thread(() => Run(owner)) { IsBackground = true, Name = "Birdblob caret geometry" };
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        internal void Request(Focus focus, int generation)
        {
            lock (gate)
            {
                if (busy) return;
                busy = true;
                queue.Add(new(focus, generation));
            }
        }

        private void Run(DesktopCaret owner)
        {
            using var automation = new CaretAutomation();
            foreach (var request in queue.GetConsumingEnumerable())
            {
                try
                {
                    if (request.Generation != Volatile.Read(ref owner.generation) || ReadFocus().Focus != request.Focus) continue;
                    var observedAt = Environment.TickCount64;
                    var geometry = automation.Read(request.Focus.Process);
                    if (request.Generation != Volatile.Read(ref owner.generation) || ReadFocus().Focus != request.Focus) continue;
                    CaretSample? sample = geometry is { } value
                        ? new(value.Bounds, new(request.Focus.Window, request.Focus.Control, 0, value.RuntimeId)) : null;
                    Volatile.Write(ref latest, new(request.Focus, request.Generation, observedAt, sample));
                }
                finally { lock (gate) busy = false; }
            }
            queue.Dispose();
        }

        public void Dispose() => queue.CompleteAdding();
    }

    private static (Focus Focus, GuiInfo Info) ReadFocus()
    {
        var window = GetForegroundWindow();
        if (window == 0) return default;
        var thread = GetWindowThreadProcessId(window, out var process);
        if (thread == 0 || process == Environment.ProcessId) return default;
        var info = new GuiInfo { Size = (uint)Marshal.SizeOf<GuiInfo>() };
        if (!GetGUIThreadInfo(thread, ref info) || info.Focus == 0 || (info.Flags & 0x1e) != 0) return default;
        return (new(window, info.Focus, process), info);
    }

    private static bool WithinWindow(nint window, Rectangle bounds) =>
        GetWindowRect(window, out var rect) && rect.Left < rect.Right && rect.Top < rect.Bottom &&
        Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom).IntersectsWith(bounds);

    private static Rectangle? NativeBounds(GuiInfo info)
    {
        var box = info.Caret;
        if (box.Right < box.Left || box.Bottom <= box.Top) return null;
        // GUITHREADINFO uses the caret owner's logical client coordinates regardless of our DPI mode.
        var awareness = GetWindowDpiAwarenessContext(info.CaretWindow);
        var previous = awareness == 0 ? 0 : SetThreadDpiAwarenessContext(awareness);
        if (previous == 0) return null;
        var origin = new NativePoint { X = box.Left, Y = box.Top };
        var extent = new NativePoint { X = box.Right, Y = box.Bottom };
        try
        {
            if (!ClientToScreen(info.CaretWindow, ref origin) || !ClientToScreen(info.CaretWindow, ref extent) ||
                !LogicalToPhysicalPointForPerMonitorDPI(info.CaretWindow, ref origin) ||
                !LogicalToPhysicalPointForPerMonitorDPI(info.CaretWindow, ref extent)) return null;
        }
        finally { SetThreadDpiAwarenessContext(previous); }
        return Bounds(origin.X, origin.Y, (double)extent.X - origin.X, (double)extent.Y - origin.Y);
    }

    internal static Rectangle? Bounds(double x, double y, double width, double height)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(width) || !double.IsFinite(height) ||
            x < int.MinValue || y < int.MinValue || x + width >= int.MaxValue - 1 || y + height >= int.MaxValue - 1 ||
            width is < 0 or > 96 || height is <= 0 or > 300) return null;
        return Rectangle.FromLTRB((int)Math.Floor(x), (int)Math.Floor(y),
            (int)Math.Ceiling(x + Math.Max(1, width)), (int)Math.Ceiling(y + height));
    }

    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct GuiInfo
    {
        public uint Size, Flags;
        public nint Active, Focus, Capture, MenuOwner, MoveSize, CaretWindow;
        public NativeRect Caret;
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref GuiInfo info);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint window, ref NativePoint point);
    [DllImport("user32.dll")] private static extern nint GetWindowDpiAwarenessContext(nint window);
    [DllImport("user32.dll")] private static extern nint SetThreadDpiAwarenessContext(nint awareness);
    [DllImport("user32.dll")] private static extern bool LogicalToPhysicalPointForPerMonitorDPI(nint window, ref NativePoint point);
}
