using System.Drawing.Imaging;

namespace Birdblob.Windows;

// A Windows-only pixel pose derived from the crow's closed-eye pet sprite.
internal static class ScritchPose
{
    internal const string Key = "scritch_content";
    internal const int Frames = 6;
    internal const double Fps = 10, Duration = Frames / Fps;

    internal static Bitmap DrawSheet(Bitmap original, Sprites.Clip basis)
    {
        var result = new Bitmap(basis.Width * Frames, basis.Height, PixelFormat.Format32bppPArgb);
        ReadOnlySpan<double> amount = [.35, .75, 1, 1, .5, .1];
        var offset = (basis.Frames - 1) * basis.Width;
        for (var frame = 0; frame < Frames; frame++)
        for (var y = 0; y < basis.Height; y++)
        for (var x = 0; x < basis.Width; x++)
        {
            var upper = Math.Clamp((79d - y) / 33, 0, 1);
            var strength = amount[frame];
            var head = upper * Math.Clamp((x - 35d) / 17, 0, 1);
            var sx = x - strength * head * 7;
            var sy = y - strength * head * 9;
            var ix = (int)Math.Round(sx);
            var iy = (int)Math.Round(sy);
            if ((uint)ix >= (uint)basis.Width || (uint)iy >= (uint)basis.Height) continue;
            var pixel = original.GetPixel(offset + ix, iy);
            if (pixel.A != 0) result.SetPixel(frame * basis.Width + x, y, pixel);
        }
        return result;
    }
}
