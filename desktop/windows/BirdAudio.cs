using System.Runtime.InteropServices;

namespace Birdblob.Windows;

internal sealed class BirdAudio : IDisposable
{
    private readonly Dictionary<string, short[]> samples = [];
    private readonly List<Playback> active = [];
    private double lastCall = double.NegativeInfinity, lastPet = double.NegativeInfinity;

    internal static short[] ReadSamples(string name)
    {
        using var reader = new BinaryReader(Sprites.Open($"audio/{name}.wav"));
        if (reader.ReadUInt32() != 0x46464952) throw new InvalidDataException("Missing RIFF header.");
        reader.ReadUInt32();
        if (reader.ReadUInt32() != 0x45564157) throw new InvalidDataException("Missing WAVE header.");
        var formatSeen = false;
        while (true)
        {
            var chunk = reader.ReadUInt32();
            var size = reader.ReadUInt32();
            var end = reader.BaseStream.Position + size + (size & 1);
            if (end > reader.BaseStream.Length) throw new InvalidDataException("Incomplete WAV chunk.");
            if (chunk == 0x20746d66)
            {
                if (size < 16 || reader.ReadUInt16() != 1 || reader.ReadUInt16() != 1 ||
                    reader.ReadUInt32() != 22050 || reader.ReadUInt32() != 44100 ||
                    reader.ReadUInt16() != 2 || reader.ReadUInt16() != 16)
                    throw new InvalidDataException("Expected mono 22050 Hz PCM16.");
                formatSeen = true;
            }
            else if (chunk == 0x61746164 && formatSeen && size > 0 && size % 2 == 0)
            {
                var result = new short[size / 2];
                for (var i = 0; i < result.Length; i++) result[i] = reader.ReadInt16();
                return result;
            }
            reader.BaseStream.Position = end;
        }
    }

    internal static short[] CreatePetHum(string species)
    {
        const int rate = 22050;
        var pitch = species switch
        {
            "heron" => 235, "crow" => 265, "dove" => 300, "gull" => 385, "sparrow" => 440, _ => 300
        };
        var pcm = new short[(int)(rate * .32)];
        var phase = 0d;
        for (var i = 0; i < pcm.Length; i++)
        {
            var progress = (double)i / (pcm.Length - 1);
            var swell = Math.Sin(Math.PI * progress);
            // A rounded, voiced tone that lifts slightly and trails off.
            var bend = 1 + .055 * Math.Sin(2 * Math.PI * progress) - .09 * progress;
            phase += 2 * Math.PI * pitch * bend / rate;
            var tone = Math.Sin(phase) + .32 * Math.Sin(2 * phase) + .10 * Math.Sin(3 * phase);
            pcm[i] = (short)Math.Round(4400 * swell * swell * tone);
        }
        return pcm;
    }

    public void Play(string name, string bird, string owner, double time, double volume, Random random)
    {
        if (volume <= 0) return;
        if (name == "call")
        {
            if (time - lastCall < 2) return;
            lastCall = time;
            name = $"{bird}-call-{random.Next(1, 4)}";
        }
        if (name == "pet")
        {
            if (time - lastPet < .12) return;
            lastPet = time;
        }
        try
        {
            var hum = name == "pet-hum";
            var key = hum ? $"{name}/{bird}" : name;
            if (!samples.TryGetValue(key, out var pcm)) samples.Add(key, pcm = hum ? CreatePetHum(bird) : ReadSamples(name));
            var playback = Playback.Start(owner, pcm, Math.Clamp(volume, 0, 1));
            if (playback is not null) active.Add(playback);
        }
        catch (IOException) { /* Playback is optional when audio assets cannot be read. */ }
    }

    public void Reap() => Remove(null, finishedOnly: true);
    public void Cancel(string owner) => Remove(owner, finishedOnly: false);
    public void Stop() => Remove(null, finishedOnly: false);
    public void Dispose() => Stop();

    private void Remove(string? owner, bool finishedOnly)
    {
        for (var i = active.Count - 1; i >= 0; i--)
        {
            var voice = active[i];
            if ((owner is null || voice.Owner == owner) && (!finishedOnly || voice.Finished) && voice.Close(!finishedOnly))
                active.RemoveAt(i);
        }
    }

    private sealed class Playback(string owner)
    {
        private IntPtr device, header, data;
        private bool prepared;
        public string Owner => owner;
        private const uint Done = 1;
        private static readonly uint HeaderSize = (uint)Marshal.SizeOf<WaveHeader>();
        public bool Finished => (Marshal.PtrToStructure<WaveHeader>(header).Flags & Done) != 0;

        public static Playback? Start(string owner, short[] pcm, double gain)
        {
            var output = new Playback(owner);
            var format = new WaveFormat { Tag = 1, Channels = 1, Rate = 22050, BytesPerSecond = 44100, Align = 2, Bits = 16 };
            if (waveOutOpen(out output.device, uint.MaxValue, ref format, 0, 0, 0) != 0) return null;
            var active = false;
            try
            {
                var scaled = new short[pcm.Length];
                for (var i = 0; i < pcm.Length; i++) scaled[i] = (short)Math.Round(pcm[i] * gain);
                output.data = Marshal.AllocHGlobal(scaled.Length * 2);
                Marshal.Copy(scaled, 0, output.data, scaled.Length);
                output.header = Marshal.AllocHGlobal((int)HeaderSize);
                Marshal.StructureToPtr(new WaveHeader { Data = output.data, Length = (uint)(scaled.Length * 2) }, output.header, false);
                if (waveOutPrepareHeader(output.device, output.header, HeaderSize) != 0) return null;
                output.prepared = true;
                active = waveOutWrite(output.device, output.header, HeaderSize) == 0;
                return active ? output : null;
            }
            finally { if (!active) output.Close(true); }
        }

        public bool Close(bool reset)
        {
            if (prepared)
            {
                if (reset) waveOutReset(device);
                if (waveOutUnprepareHeader(device, header, HeaderSize) != 0) return false;
                prepared = false;
            }
            if (waveOutClose(device) != 0) return false;
            Marshal.FreeHGlobal(header);
            Marshal.FreeHGlobal(data);
            return true;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        public ushort Tag, Channels;
        public uint Rate, BytesPerSecond;
        public ushort Align, Bits, Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        public IntPtr Data;
        public uint Length, Recorded;
        public nuint User;
        public uint Flags, Loops;
        public IntPtr Next;
        public nuint Reserved;
    }

    [DllImport("winmm.dll")] private static extern uint waveOutOpen(out IntPtr device, uint id, ref WaveFormat format, nuint callback, nuint instance, uint flags);
    [DllImport("winmm.dll")] private static extern uint waveOutPrepareHeader(IntPtr device, IntPtr header, uint size);
    [DllImport("winmm.dll")] private static extern uint waveOutWrite(IntPtr device, IntPtr header, uint size);
    [DllImport("winmm.dll")] private static extern uint waveOutUnprepareHeader(IntPtr device, IntPtr header, uint size);
    [DllImport("winmm.dll")] private static extern uint waveOutReset(IntPtr device);
    [DllImport("winmm.dll")] private static extern uint waveOutClose(IntPtr device);
}
