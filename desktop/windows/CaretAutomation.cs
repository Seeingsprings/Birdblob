using System.Runtime.InteropServices;

namespace Birdblob.Windows;

// UIAutomationClient.idl defines these slots (including the three IUnknown slots).
// Keep the interop local: the desktop build does not need the WPF automation framework.
internal sealed unsafe class CaretAutomation : IDisposable
{
    private static readonly Guid Automation8 = new("e22ad333-b25f-460c-83d0-0581107395c9");
    private static readonly Guid Automation2 = new("34723aff-0c9d-49d0-9896-7ab52df8cd8a");
    private static readonly Guid Text2 = new("506a921a-fcc9-409f-b23b-37eb74106872");
    private static readonly Guid Text = new("32eba289-3583-42c9-9c59-3b6d9a1e9b6a");
    private const int CompareElements = 3, FocusedElement = 8, DisableAutoFocus = 59, ConnectionTimeout = 61, TransactionTimeout = 63;
    private const int RuntimeId = 4, CurrentPatternAs = 14, ProcessId = 20, ControlType = 21, HasKeyboardFocus = 26;
    private const int CaretRange = 10, Selection = 5, RangeArrayLength = 3, RangeArrayElement = 4;
    private const int CloneRange = 3, CompareEndpoints = 5, AttributeValue = 9, BoundingRectangles = 10, MoveEndpoint = 14;
    private const int TextPattern = 10014, TextPattern2 = 10024, Edit = 50004, Document = 50030, ReadOnlyAttribute = 40015;
    private const int Start = 0, End = 1, Character = 0;
    private readonly bool initialized;
    private readonly nint client;

    internal CaretAutomation()
    {
        initialized = CoInitializeEx(0, 0) >= 0;
        if (!initialized || CoCreateInstance(Automation8, 0, 1, Automation2, out client) < 0 || client == 0) return;
        SetInt(client, DisableAutoFocus, 0);
        SetInt(client, ConnectionTimeout, 150);
        SetInt(client, TransactionTimeout, 150);
    }

    internal (Rectangle Bounds, string RuntimeId)? Read(uint process)
    {
        var element = GetObject(client, FocusedElement);
        if (element == 0) return null;
        try
        {
            if (GetInt(element, ProcessId) != process || GetInt(element, HasKeyboardFocus) != 1) return null;
            var range = ActiveRange(element);
            if (range == 0) return null;
            try
            {
                if (!IsInsertionPoint(range) || Geometry(range) is not { } bounds || ReadRuntimeId(element) is not { } id)
                    return null;
                var current = GetObject(client, FocusedElement);
                try
                {
                    int same = 0;
                    return current != 0 &&
                        ((delegate* unmanaged[Stdcall]<nint, nint, nint, int*, int>)Slot(client, CompareElements))
                            (client, element, current, &same) >= 0 && same != 0 ? (bounds, id) : null;
                }
                finally { Release(current); }
            }
            finally { Release(range); }
        }
        finally { Release(element); }
    }

    private static nint ActiveRange(nint element)
    {
        var pattern = Pattern(element, TextPattern2, Text2);
        if (pattern != 0)
        {
            try
            {
                int active = 0;
                nint range = 0;
                var hr = ((delegate* unmanaged[Stdcall]<nint, int*, nint*, int>)Slot(pattern, CaretRange))(pattern, &active, &range);
                if (hr >= 0 && active != 0 && range != 0) return range;
                Release(range);
                if (hr >= 0) return 0;
            }
            finally { Release(pattern); }
        }

        // Some providers only implement TextPattern. A single collapsed editable selection is the safe fallback.
        if (GetInt(element, ControlType) is not (Edit or Document)) return 0;
        pattern = Pattern(element, TextPattern, Text);
        if (pattern == 0) return 0;
        try
        {
            var selection = GetObject(pattern, Selection);
            if (selection == 0) return 0;
            try
            {
                if (GetInt(selection, RangeArrayLength) != 1) return 0;
                nint range = 0;
                if (((delegate* unmanaged[Stdcall]<nint, int, nint*, int>)Slot(selection, RangeArrayElement))
                    (selection, 0, &range) >= 0 && range != 0 && IsInsertionPoint(range) && IsEditable(range)) return range;
                Release(range);
                return 0;
            }
            finally { Release(selection); }
        }
        finally { Release(pattern); }
    }

    private static bool IsInsertionPoint(nint range)
    {
        int comparison = 0;
        return ((delegate* unmanaged[Stdcall]<nint, int, nint, int, int*, int>)Slot(range, CompareEndpoints))
            (range, Start, range, End, &comparison) >= 0 && comparison == 0;
    }

    private static bool IsEditable(nint range)
    {
        // The only attribute read is a Boolean; no ValuePattern or text methods are called.
        var value = stackalloc long[3];
        new Span<long>(value, 3).Clear();
        try
        {
            return ((delegate* unmanaged[Stdcall]<nint, int, void*, int>)Slot(range, AttributeValue))
                (range, ReadOnlyAttribute, value) >= 0 && *(ushort*)value == 11 && *((short*)value + 4) == 0;
        }
        finally { VariantClear((nint)value); }
    }

    private static Rectangle? Geometry(nint range)
    {
        if (Rect(range) is { } direct && direct.Width <= 24) return direct;
        var before = Adjacent(range, Start, -1);
        var after = Adjacent(range, End, 1);
        return AdjacentEdge(before, after);
    }

    private static Rectangle? Adjacent(nint range, int endpoint, int direction)
    {
        var copy = GetObject(range, CloneRange);
        if (copy == 0) return null;
        try
        {
            int moved = 0;
            return ((delegate* unmanaged[Stdcall]<nint, int, int, int, int*, int>)Slot(copy, MoveEndpoint))
                (copy, endpoint, Character, direction, &moved) >= 0 && moved == direction ? Rect(copy) : null;
        }
        finally { Release(copy); }
    }

    internal static Rectangle? AdjacentEdge(Rectangle? before, Rectangle? after)
    {
        if (before is { } previous && after is { } next)
        {
            var top = Math.Max(previous.Top, next.Top);
            var bottom = Math.Min(previous.Bottom, next.Bottom);
            if (bottom <= top) return null; // Do not guess between different visual lines.
            if (Math.Abs((long)previous.Right - next.Left) <= 3) return new(next.Left, top, 1, bottom - top);
            if (Math.Abs((long)previous.Left - next.Right) <= 3) return new(next.Right, top, 1, bottom - top);
            return null;
        }
        if (after is { } following) return new(following.Left, following.Top, 1, following.Height);
        if (before is { } preceding) return new(preceding.Right, preceding.Top, 1, preceding.Height);
        return null;
    }

    private static Rectangle? Rect(nint range)
    {
        var array = GetObject(range, BoundingRectangles);
        if (array == 0) return null;
        try
        {
            if (Length(array) != 4 || SafeArrayAccessData(array, out var data) < 0) return null;
            try
            {
                var xywh = (double*)data;
                return DesktopCaret.Bounds(xywh[0], xywh[1], xywh[2], xywh[3]);
            }
            finally { SafeArrayUnaccessData(array); }
        }
        finally { SafeArrayDestroy(array); }
    }

    private static string? ReadRuntimeId(nint element)
    {
        var array = GetObject(element, RuntimeId);
        if (array == 0) return null;
        try
        {
            var length = Length(array);
            if (length is <= 0 or > 64 || SafeArrayAccessData(array, out var data) < 0) return null;
            try { return string.Join("/", new ReadOnlySpan<int>((void*)data, length).ToArray()); }
            finally { SafeArrayUnaccessData(array); }
        }
        finally { SafeArrayDestroy(array); }
    }

    private static int Length(nint array) => SafeArrayGetDim(array) == 1 &&
        SafeArrayGetLBound(array, 1, out var first) >= 0 && SafeArrayGetUBound(array, 1, out var last) >= 0 &&
        (long)last - first is >= 0 and < 64 ? last - first + 1 : 0;

    private static nint Pattern(nint element, int patternId, Guid iid)
    {
        nint result = 0;
        return ((delegate* unmanaged[Stdcall]<nint, int, Guid*, nint*, int>)Slot(element, CurrentPatternAs))
            (element, patternId, &iid, &result) >= 0 ? result : 0;
    }

    private static nint GetObject(nint instance, int method)
    {
        nint result = 0;
        return instance != 0 && ((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(instance, method))(instance, &result) >= 0
            ? result : 0;
    }

    private static int GetInt(nint instance, int method)
    {
        int result = 0;
        return ((delegate* unmanaged[Stdcall]<nint, int*, int>)Slot(instance, method))(instance, &result) >= 0 ? result : -1;
    }

    private static void SetInt(nint instance, int method, int value) =>
        ((delegate* unmanaged[Stdcall]<nint, int, int>)Slot(instance, method))(instance, value);

    private static nint Slot(nint instance, int method) => (*(nint**)instance)[method];

    private static void Release(nint instance)
    {
        if (instance != 0) Marshal.Release(instance);
    }

    public void Dispose()
    {
        Release(client);
        if (initialized) CoUninitialize();
    }

    [DllImport("ole32.dll")] private static extern int CoInitializeEx(nint reserved, uint flags);
    [DllImport("ole32.dll")] private static extern void CoUninitialize();
    [DllImport("ole32.dll")] private static extern int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint result);
    [DllImport("oleaut32.dll")] private static extern uint SafeArrayGetDim(nint array);
    [DllImport("oleaut32.dll")] private static extern int SafeArrayGetLBound(nint array, uint dim, out int bound);
    [DllImport("oleaut32.dll")] private static extern int SafeArrayGetUBound(nint array, uint dim, out int bound);
    [DllImport("oleaut32.dll")] private static extern int SafeArrayAccessData(nint array, out nint data);
    [DllImport("oleaut32.dll")] private static extern int SafeArrayUnaccessData(nint array);
    [DllImport("oleaut32.dll")] private static extern int SafeArrayDestroy(nint array);
    [DllImport("oleaut32.dll")] private static extern int VariantClear(nint variant);
}
