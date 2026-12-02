namespace Birdblob.Windows;

// The active game clock drives the dove's puff animation and audio together.
internal sealed class CooPhrase
{
    private double[]? taps;
    private double[] beats = [];
    private double ready, end;
    private int next;
    public bool Started { get; private set; }
    public bool Echo { get; private set; }
    public bool Automatic { get; }
    internal static double Duration(bool longNote) => longNote ? .85 : .18;

    private CooPhrase(bool automatic) => Automatic = automatic;

    public static CooPhrase Call(double now, bool automatic) => new(automatic)
    {
        ready = now, beats = [now, now + .28, now + .56], end = now + .56 + Duration(true) + .12
    };

    public static CooPhrase Tap(double now, CooPhrase? previous)
    {
        var old = previous?.taps;
        double[] history = old is not null && now - old[^1] < .7 && now - old[0] <= 3
            ? [.. old.TakeLast(5), now] : [now];
        return new(false) { taps = history, ready = now + .7, Echo = history.Length >= 2 };
    }

    public bool Advance(double now, Action<bool> start, Action<bool> note)
    {
        if (now < ready) return false;
        if (taps is { } rhythm)
        {
            beats = new double[rhythm.Length];
            beats[0] = now;
            for (var i = 1; i < beats.Length; i++)
                beats[i] = beats[i - 1] + Math.Clamp(rhythm[i] - rhythm[i - 1], .16, .8);
            end = beats[^1] + Duration(true) + .12;
            taps = null;
        }
        if (!Started) { Started = true; start(Echo); }
        while (next < beats.Length && now >= beats[next]) note(++next == beats.Length);
        return now >= end;
    }

    public static int Frame(double elapsed, bool longNote)
    {
        elapsed = Math.Max(0, elapsed);
        if (!longNote) return Math.Min(5, (int)(elapsed / Duration(false) * 6));
        return elapsed < .15 ? Math.Min(3, (int)(elapsed / .15 * 4)) : elapsed < .70 ? 3 : elapsed < .79 ? 4 : 5;
    }
}

internal sealed class AmbientVoice(Random random)
{
    private readonly Dictionary<string, double> due = [];
    private double globalAt;
    private double Delay() => 90 + random.NextDouble() * 90;

    public void Forget(string id) => due.Remove(id);
    public void Clear() => due.Clear();

    public string? Advance(double now, IEnumerable<string> ids, Func<string, bool> available)
    {
        string? selected = null;
        foreach (var id in ids)
        {
            if (!due.ContainsKey(id)) due[id] = now + Delay();
            if (selected is null && now >= globalAt && now >= due[id] && available(id))
                selected = id;
        }
        if (selected is null) return null;
        due[selected] = now + Delay();
        globalAt = now + 15;
        return selected;
    }
}
