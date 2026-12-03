using System.Runtime.InteropServices;

namespace Birdblob.Windows;

internal static class DesktopActivity
{
    private const int SessionInfoEx = 25;
    private const uint CurrentSession = uint.MaxValue;
    private const int Active = 0, Unlocked = 1;

    internal static bool HasRecentInput()
    {
        var input = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
        return GetLastInputInfo(ref input) && Recent(GetTickCount(), input.Tick) && SessionIsUnlocked();
    }

    internal static bool Recent(uint now, uint last) => unchecked(now - last) < 120_000;

    private static bool SessionIsUnlocked()
    {
        if (!WTSQuerySessionInformationW(0, CurrentSession, SessionInfoEx, out var buffer, out var bytes)) return false;
        try
        {
            // WTSINFOEXW starts with a DWORD and an eight-byte-aligned union. Read only
            // the level-1 connection state and lock flag, leaving account names untouched.
            return buffer != 0 && bytes >= 20 && Marshal.ReadInt32(buffer) == 1 &&
                Marshal.ReadInt32(buffer, 12) == Active && Marshal.ReadInt32(buffer, 16) == Unlocked;
        }
        finally { if (buffer != 0) WTSFreeMemory(buffer); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInput { public uint Size, Tick; }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInput info);

    [DllImport("kernel32.dll")]
    private static extern uint GetTickCount();

    [DllImport("wtsapi32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSQuerySessionInformationW(nint server, uint session, int infoClass, out nint buffer, out int bytes);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(nint buffer);
}
