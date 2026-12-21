using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static int TestCaretDesktop(string output, nint window, bool stationary)
    {
        var result = new Dictionary<string, object>();
        var store = new SaveFile(Path.Combine(output, "profile"));
        store.Write(SaveFile.Defaults());
        using var context = new PreviewContext(store, output, []);
        context.timer.Stop();
        var source = new DesktopCaret();
        try
        {
            var first = WaitForCaret(null) ?? throw new InvalidOperationException("The test window didn't report a usable caret.");
            result["source"] = first.Identity.NativeCaret != 0 ? "win32" : "ui-automation";
            File.WriteAllText(Path.Combine(output, "caret-smoke-ready.json"), JsonSerializer.Serialize(result));
            var caret = stationary ? first :
                WaitForCaret(first.Bounds) ?? throw new InvalidOperationException("The caret did not move while the test window was focused.");
            if (!stationary) result["keyboardMovement"] = true;

            var screen = Screen.FromRectangle(caret.Bounds);
            context.ChangeDisplay(screen);
            var bird = context.birds[0];
            var motion = bird.Motion;
            motion.ChangeRoaming("desktop");
            motion.Activity = 0;
            context.Settings[AvoidPointerKey] = false;
            context.Settings["bubbles"] = false;
            context.data["introTipPending"] = false;
            context.nextWelcomeCheck = double.PositiveInfinity;
            var start = motion.FitRoaming(new(caret.Bounds.Left,
                caret.Bounds.Top + caret.Bounds.Height / 2 + 24 * motion.Scale));
            Place(bird, start);
            bird.Render(context.clock.Elapsed.TotalSeconds);
            if (!CaretNearBody(bird, caret.Bounds, (int)Math.Ceiling(18 * motion.Dpi)))
                throw new InvalidOperationException("The test window's caret is outside the bird's reachable torso.");

            context.Settings[AvoidCaretKey] = false;
            if (Advance(TimeSpan.FromMilliseconds(700))) throw new InvalidOperationException("Disabled caret avoidance moved the bird.");
            result["offDoesNotTrigger"] = true;
            context.Settings[AvoidCaretKey] = true;
            context.Settings["bubbles"] = true;
            if (!Advance(TimeSpan.FromSeconds(3))) throw new InvalidOperationException("Enabled caret avoidance did not trigger.");
            result["onTriggers"] = true;
            result["moved"] = motion.Position != start;
            result["silentWhileWalking"] = !bird.InSpeechChannel(CaretSpeech);
            var settle = Stopwatch.StartNew();
            while (motion.State == BirdMotion.PointerAvoidanceState && settle.Elapsed < TimeSpan.FromSeconds(3))
            {
                TickOnce();
                Thread.Sleep(16);
            }
            var clearance = CaretClearance(motion, motion.Position, caret.Bounds);
            result["gapInBodyWidths"] = Math.Round(clearance / bird.BodyWidth - .5, 2);
            result["speechShown"] = context.nextCaretSpeechAt > context.activeTime;
            result["focusUnchanged"] = GetForegroundWindow() == window;
            result["passed"] = (bool)result["moved"] && (bool)result["focusUnchanged"] &&
                (bool)result["silentWhileWalking"] && motion.State == "idle";

            bool Advance(TimeSpan duration)
            {
                var clock = Stopwatch.StartNew();
                while (clock.Elapsed < duration)
                {
                    TickOnce();
                    if (motion.State == BirdMotion.PointerAvoidanceState && motion.Position != start) return true;
                    Thread.Sleep(16);
                }
                return false;
            }

            void TickOnce()
            {
                Application.DoEvents();
                if (GetForegroundWindow() != window) throw new InvalidOperationException("The test window lost foreground focus.");
                context.Tick();
            }
        }
        catch (InvalidOperationException error)
        {
            result["passed"] = false;
            result["reason"] = error.Message;
        }
        finally
        {
            source.Dispose();
            context.ExitThread();
            File.WriteAllText(Path.Combine(output, "caret-smoke.json"), JsonSerializer.Serialize(result));
        }
        return (bool)result["passed"] ? 0 : 1;

        CaretSample? WaitForCaret(Rectangle? previous)
        {
            var clock = Stopwatch.StartNew();
            CaretSample? pending = null;
            long stableSince = 0, lastFocused = 0;
            while (clock.Elapsed < TimeSpan.FromSeconds(60))
            {
                Application.DoEvents();
                if (GetForegroundWindow() == window)
                {
                    lastFocused = clock.ElapsedMilliseconds;
                    if (source.Poll(true) is { } sample && sample.Bounds.Location != previous?.Location)
                    {
                        if (pending?.Bounds.Location != sample.Bounds.Location)
                        {
                            pending = sample;
                            stableSince = lastFocused;
                        }
                        if (lastFocused - stableSince >= 100) return sample;
                    }
                    else pending = null;
                }
                else
                {
                    source.Clear();
                    pending = null;
                    if (previous is not null && clock.ElapsedMilliseconds - lastFocused >= 1000) return null;
                }
                Thread.Sleep(25);
            }
            return null;
        }
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
}
