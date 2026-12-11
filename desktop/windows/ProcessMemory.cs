using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;

// A separate sampler loads this type; it is not part of the pet.
public static class BirdblobPreviewProcessMemory
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Counters
    {
        public uint Size, Faults;
        public UIntPtr PeakWorking, Working, PeakPaged, Paged, PeakNonPaged, NonPaged, PageFile, PeakPageFile, Private;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public uint Size, Usage, Id;
        public UIntPtr Heap;
        public uint Module, Threads, Parent;
        public int Priority;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
    }

    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr OpenProcess(uint access, bool inherit, int id);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint id);
    [DllImport("kernel32.dll", ExactSpelling = true)] private static extern bool Process32FirstW(IntPtr handle, ref ProcessEntry entry);
    [DllImport("kernel32.dll", ExactSpelling = true)] private static extern bool Process32NextW(IntPtr handle, ref ProcessEntry entry);
    [DllImport("psapi.dll", SetLastError = true)] private static extern bool QueryWorkingSet(IntPtr handle, IntPtr buffer, int size);
    [DllImport("psapi.dll", SetLastError = true)] private static extern bool GetProcessMemoryInfo(IntPtr handle, ref Counters counters, uint size);
    [DllImport("user32.dll")] private static extern uint GetGuiResources(IntPtr handle, uint flags);

    public static Dictionary<int, int> Parents()
    {
        var result = new Dictionary<int, int>();
        var handle = CreateToolhelp32Snapshot(2, 0);
        if (handle == new IntPtr(-1)) throw new Win32Exception();
        try
        {
            var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>() };
            if (!Process32FirstW(handle, ref entry)) throw new Win32Exception("Process snapshot is empty.");
            do { result[(int)entry.Id] = (int)entry.Parent; }
            while (Process32NextW(handle, ref entry));
            return result;
        }
        finally { CloseHandle(handle); }
    }

    public static long[] Read(int pid)
    {
        var handle = OpenProcess(0x410, false, pid);
        if (handle == IntPtr.Zero) throw new Win32Exception();
        try
        {
            var counters = new Counters { Size = (uint)Marshal.SizeOf<Counters>() };
            if (!GetProcessMemoryInfo(handle, ref counters, counters.Size)) throw new Win32Exception();
            for (var capacity = 1024 * 1024; capacity <= 64 * 1024 * 1024; capacity *= 2)
            {
                var buffer = Marshal.AllocHGlobal(capacity);
                try
                {
                    if (QueryWorkingSet(handle, buffer, capacity))
                    {
                        var count = Marshal.ReadInt64(buffer);
                        if (count < 0 || count > (capacity - 8) / 8) throw new InvalidOperationException("Invalid working-set count.");
                        long pages = 0;
                        for (var i = 0; i < count; i++) if ((Marshal.ReadInt64(buffer, 8 + i * 8) & 256) == 0) pages++;
                        return new[] { pages * Environment.SystemPageSize, (long)counters.Working.ToUInt64(),
                            (long)counters.Private.ToUInt64(), (long)GetGuiResources(handle, 0), GetGuiResources(handle, 1) };
                    }
                    var error = Marshal.GetLastWin32Error();
                    if (error != 24 && error != 122) throw new Win32Exception(error);
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
            throw new InvalidOperationException("Working-set buffer exceeded 64 MB.");
        }
        finally { CloseHandle(handle); }
    }
}
