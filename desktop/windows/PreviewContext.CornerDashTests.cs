using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private static void TestCornerDash(string output, Action<bool, string> check)
    {
        using var art = new Sprites();
        var up = art.Definition("heron", BirdTricks.Roach);
        var down = art.Definition("heron", BirdTricks.RoachDown);
        TestRear();

        var scales = new[] { 1f, 1.5f, 2f };
        foreach (var dpi in scales)
        {
            var area = new Rectangle(-1600, 40, (int)(1120 * dpi), (int)(850 * dpi));
            var monitor = new DisplayTarget("side", area, dpi);
            foreach (var (origin, left, top) in new[]
            {
                (new PointF(.72f, .74f), true, true), (new PointF(.28f, .74f), false, true),
                (new PointF(.72f, .29f), true, false), (new PointF(.28f, .29f), false, false)
            })
            {
                TestPath(NewHeron("desktop", origin), left, top);
                var nearby = NewHeron("nearby", origin);
                var oldHome = nearby.Home;
                TestPath(nearby, left, top);
                var corner = nearby.Position;
                nearby.Start("walk");
                nearby.Tick(.01);
                check(BirdMotion.Distance(oldHome, nearby.Home) > 220 * dpi &&
                    BirdMotion.Distance(corner, nearby.Position) is > 0 and < 3 && nearby.Reachable(nearby.Position),
                    $"At {dpi:P0} the next nearby walk starts from the new corner without jumping or using the old home.");
            }
            foreach (var left in new[] { true, false })
            {
                var bottom = NewHeron("bottom", new(left ? .8f : .2f, 1));
                TestPath(bottom, left, true);
                var upperCorner = bottom.Position;
                bottom.Start("walk");
                bottom.Start("fly");
                bottom.Follow(bottom.Home, 140, 1);
                for (var i = 0; i < 500; i++) bottom.Tick(.1);
                check(bottom.RoachBottomParked && !bottom.ReturnToRoaming() && bottom.Position == upperCorner,
                    $"At {dpi:P0} bottom mode stays at the upper corner through autonomous movement and following.");

                bottom.Start("idle"); // Leave any stationary animation before the second explicit dash.
                TestPath(bottom, !left, false);
                bottom.Recall();
                for (var i = 0; i < 200 && bottom.Airborne; i++) bottom.Tick(.02);
                check(!bottom.RoachBottomParked && bottom.Reachable(bottom.Position),
                    $"At {dpi:P0} Recall releases the corner and returns the bottom-mode heron to its usual height.");
            }
            TestPalm(dpi);

            BirdMotion NewHeron(string mode, PointF initial) => new(
                new JsonObject { ["species"] = "heron", ["roaming"] = mode }, monitor, 3, initial, new(1), art.RoachFootprints);

            void TestPath(BirdMotion motion, bool towardLeft, bool towardTop)
            {
                var profile = motion.Profile;
                var mode = motion.Roaming;
                motion.Remember();
                var savedPerch = SaveFile.Point(profile, "perch");
                var savedHome = SaveFile.Point(profile, "anchor");
                var perch = motion.Position;
                motion.Start(BirdTricks.Roach, user: true);
                var clip = towardTop ? up : down;
                var correctPose = motion.SpriteState == clip.Key && motion.Facing == (towardLeft ? -1 : 1) &&
                    motion.Position == perch;
                var relativeInk = RelativeInk(clip, motion);
                var footprint = towardTop ? art.RoachFootprints.Up : art.RoachFootprints.Down;
                var envelope = Rectangle.FromLTRB(
                    (towardLeft ? -footprint.Right : footprint.Left) * motion.Scale, footprint.Top * motion.Scale,
                    (towardLeft ? -footprint.Left : footprint.Right) * motion.Scale, footprint.Bottom * motion.Scale);

                int holdFrames = 0;
                PointF contact = default, firstMove = default;
                var stayedInside = true;
                var stableHold = true;
                var keptPerch = true;
                var diagonal = true;
                var deltaX = (towardLeft ? area.Left - relativeInk.Left : area.Right - relativeInk.Right) - perch.X;
                var deltaY = (towardTop ? area.Top - relativeInk.Top : area.Bottom - relativeInk.Bottom) - perch.Y;
                var lastProgress = 0f;
                var secondsToContact = 0d;
                for (var step = 1; step <= 360 && motion.TrickInProgress; step++)
                {
                    motion.Tick(.01, autonomous: false);
                    if (!motion.TrickInProgress) break;
                    if (step == 1) firstMove = motion.Position;
                    var visible = relativeInk;
                    visible.Offset(Point.Round(motion.Position));
                    var allFrames = envelope;
                    allFrames.Offset(Point.Round(motion.Position));
                    stayedInside &= area.Contains(allFrames);
                    motion.Remember();
                    keptPerch &= motion.SpriteState == clip.Key &&
                        SaveFile.Point(profile, "perch") == savedPerch && SaveFile.Point(profile, "anchor") == savedHome;
                    if (motion.AtRoachCorner)
                    {
                        if (holdFrames == 0) { contact = motion.Position; secondsToContact = step * .01; }
                        stableHold &= motion.Position == contact && (towardLeft ? visible.Left == area.Left : visible.Right == area.Right) &&
                            (towardTop ? visible.Top == area.Top : visible.Bottom == area.Bottom);
                        holdFrames++;
                    }
                    else if (holdFrames == 0)
                    {
                        var progress = (motion.Position.X - perch.X) / deltaX;
                        diagonal &= progress > lastProgress &&
                            MathF.Abs(progress - (motion.Position.Y - perch.Y) / deltaY) < .001f;
                        lastProgress = progress;
                    }
                }
                var corner = $"{(towardTop ? "top" : "bottom")} {(towardLeft ? "left" : "right")}";
                check(correctPose && diagonal && firstMove.X != perch.X && firstMove.Y != perch.Y && stayedInside && stableHold &&
                    holdFrames is >= 19 and <= 21 && BirdMotion.Distance(perch, contact) / secondsToContact >= 1000 * dpi,
                    $"At {dpi:P0} the {mode} heron uses the correct rear pose, contacts the {corner}, and pauses for .2 seconds.");
                var idleInk = RelativeInk(art.Definition("heron", "idle"), motion);
                idleInk.Offset(Point.Round(contact));
                check(keptPerch && motion.State == "idle" && motion.Position == contact && area.Contains(idleInk) &&
                    motion.Home == motion.FitLure(contact),
                    $"At {dpi:P0} the {mode} heron becomes idle at the {corner}, keeping its feet there and its old perch until arrival.");
                var reopened = new BirdMotion(profile.DeepClone().AsObject(), monitor, 3, new(.5f, 1), new(1), art.RoachFootprints);
                check(reopened.Roaming == mode && !reopened.RoachBottomParked &&
                    BirdMotion.Distance(reopened.Position, motion.FitLure(contact)) < .01f &&
                    BirdMotion.Distance(reopened.Home, motion.Home) < .01f,
                    $"At {dpi:P0} reopening keeps the {mode} setting and the destination's safe perch.");
            }
        }

        SaveVisual("light", Color.FromArgb(240, 238, 230));
        SaveVisual("dark", Color.FromArgb(39, 44, 57));

        void TestRear()
        {
            var atlas = art.Get(up, 0);
            var mirrored = art.Get(down, 0);
            var bounds = up.VisibleBounds;
            check(down.VisibleBounds == bounds && (up.Width, up.Height, up.Frames, up.X, up.Y, up.Fps) ==
                (down.Width, down.Height, down.Frames, down.X, down.Y, down.Fps),
                "Both rear clips share their footprint, anchor and gait timing.");
            var colors = new HashSet<int>();
            var matchesMirror = true;
            var matchesBounds = true;
            var twoPlumes = true;
            var feetMove = false;
            var crisp = true;
            for (var frame = 0; frame < up.Frames; frame++)
            {
                var area = new Rectangle(up.Width * frame, 0, up.Width, up.Height);
                var ink = InkBounds(atlas, area);
                ink.Offset(-area.Left, 0);
                matchesBounds &= ink == bounds;
                var leftPlume = false;
                var rightPlume = false;
                for (var y = 0; y < up.Height; y++)
                    for (var x = 0; x < up.Width; x++)
                    {
                        var pixel = atlas.GetPixel(area.Left + x, y);
                        crisp &= pixel.A is 0 or 255;
                        if (pixel.A != 0) colors.Add(pixel.ToArgb());
                        if (pixel.ToArgb() == unchecked((int)0xFFF9F9F7))
                        {
                            leftPlume |= x < 49 && y < 33;
                            rightPlume |= x > 65 && y < 33;
                        }
                        if (y > 74) feetMove |= pixel.ToArgb() != atlas.GetPixel(x, y).ToArgb();
                        matchesMirror &= y >= bounds.Top && y < bounds.Bottom
                            ? mirrored.GetPixel(area.Left + x, bounds.Top + bounds.Bottom - 1 - y).ToArgb() == pixel.ToArgb()
                            : mirrored.GetPixel(area.Left + x, y).A == 0;
                    }
                twoPlumes &= leftPlume && rightPlume;
            }
            check(matchesMirror, "Every downward running frame is an exact vertical mirror of its upward frame.");
            check(matchesBounds && crisp && twoPlumes && feetMove && colors.Count <= 6,
                "The rear frames keep hard pixels, two white plumes, moving feet and steady corner contact edges.");
        }

        Rectangle RelativeInk(Sprites.Clip clip, BirdMotion motion)
        {
            var side = motion.Scale * 96;
            var area = new Rectangle(0, 0, side, side);
            using var canvas = new Bitmap(side, side, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(canvas))
                art.Draw(g, clip, 0, motion.Scale, 48 * motion.Scale, 86 * motion.Scale, motion.Facing, 0);
            var relative = InkBounds(canvas, area);
            relative.Offset(-48 * motion.Scale, -86 * motion.Scale);
            return relative;
        }

        void TestPalm(float dpi)
        {
            var size = (int)(32 * dpi);
            using var reader = new BinaryReader(Sprites.Open($"cursor/palm-{size}.cur"));
            reader.BaseStream.Position = 10;
            var hot = new Point(reader.ReadUInt16(), reader.ReadUInt16());
            using var palm = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            reader.BaseStream.Position = 62;
            for (var y = size - 1; y >= 0; y--)
                for (var x = 0; x < size; x++)
                    palm.SetPixel(x, y, Color.FromArgb(reader.ReadInt32()));
            var ink = InkBounds(palm, new(0, 0, size, size));
            var contact = palm.GetPixel(hot.X, hot.Y);
            var nativeHotSpot = art.Palm(dpi).HotSpot;
            using var actual = new Bitmap(size, size, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(actual))
            {
                g.Clear(Color.Black);
                DrawPalm(g, art.Palm(dpi), Point.Empty);
            }
            var matches = true;
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var pixel = palm.GetPixel(x, y);
                    matches &= actual.GetPixel(x, y).ToArgb() == (pixel.A == 0 ? Color.Black.ToArgb() : pixel.ToArgb());
                }
            check(matches && nativeHotSpot == hot && ink.Width >= 16 * dpi && ink.Width <= 18 * dpi &&
                contact.ToArgb() == unchecked((int)0xFFFFCC4A) && Math.Abs(hot.X - (ink.Left + ink.Width / 2)) <= dpi &&
                Math.Abs(hot.Y - (ink.Top + ink.Height * .6)) <= 2 * dpi,
                $"At {dpi:P0} the cursor is a small golden palm, with its Windows hot spot in the palm " +
                $"(encoded {hot}, native {nativeHotSpot}, ink {ink}, color {contact.ToArgb():X8}).");
        }

        void SaveVisual(string name, Color background)
        {
            using var canvas = new Bitmap(1192, 1002);
            using var g = Graphics.FromImage(canvas);
            g.Clear(background);
            using var text = new SolidBrush(name == "dark" ? Color.WhiteSmoke : Color.FromArgb(43, 49, 60));
            using var soft = new SolidBrush(name == "dark" ? Color.FromArgb(183, 198, 218) : Color.FromArgb(71, 88, 112));
            using var rule = new Pen(Color.FromArgb(70, soft.Color));
            using var title = new Font("Microsoft YaHei UI", 16, FontStyle.Bold);
            using var subtitle = new Font("Microsoft YaHei UI", 10);
            using var type = new Font("Microsoft YaHei UI", 12);
            using var center = new StringFormat { Alignment = StringAlignment.Center };
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.DrawString("Birdblob  /  夜鹭冲角", title, text, 28, 19);
            g.DrawString("朝上与朝下，逐像素上下镜像", subtitle, soft, 30, 66);
            g.DrawLine(rule, 28, 104, 1164, 104);
            g.DrawLine(rule, 28, 512, 1164, 512);
            g.DrawString("↗ 向上", type, text, 30, 118);
            g.DrawString("↘ 向下", type, text, 30, 529);
            for (var i = 0; i < scales.Length; i++)
            {
                var dpi = scales[i];
                var scale = (int)Math.Round(3 * dpi);
                var x = 212 + i * 384;
                g.DrawString($"{dpi * 100:0}%", type, soft, new PointF(x, 953), center);
                DrawPose(up, 497);
                DrawPose(down, 934);

                void DrawPose(Sprites.Clip clip, int y)
                {
                    var centerOffset = (clip.VisibleBounds.Left + clip.VisibleBounds.Right) * .5f - clip.X;
                    art.Draw(g, clip, 0, scale, x - (int)Math.Round(centerOffset * scale), y, 1, 0);
                }
            }
            canvas.Save(Path.Combine(output, $"roach-poses-{name}.png"), ImageFormat.Png);
        }
    }

    private static void DrawPalm(Graphics graphics, Cursor cursor, Point location)
    {
        var dc = graphics.GetHdc();
        try
        {
            if (!DrawIconEx(dc, location.X, location.Y, cursor.Handle, 0, 0, 0, IntPtr.Zero, 3))
                throw new InvalidOperationException("The native cursor could not be drawn.");
        }
        finally { graphics.ReleaseHdc(dc); }
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int width, int height, uint frame,
        IntPtr background, uint flags);
}
