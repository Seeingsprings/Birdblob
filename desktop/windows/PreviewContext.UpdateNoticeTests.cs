namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
#if BIRDBLOB_UPDATE_QA
    internal static void TestInstalledUpdateNotice(string profile, WindowsUpdates manager, Action<bool, string> check)
    {
        var store = new SaveFile(profile);
        store.Write(SaveFile.Parse("""{"version":2,"settings":{"birds":[],"language":"en"},"collection":[]}"""));
        using var context = new PreviewContext(store, profile, []);
        try
        {
            context.timer.Stop();
            context.updater = manager;
            var request = context.RunAutomaticUpdateCheckAsync();
            var wait = System.Diagnostics.Stopwatch.StartNew();
            while (!request.IsCompleted && wait.ElapsedMilliseconds < 10_000) { Application.DoEvents(); Thread.Sleep(8); }
            check(request.IsCompletedSuccessfully &&
                context.availableUpdate?.TargetFullRelease.Version.ToString() is { } version &&
                context.updateNoticeWindow is { Visible: true } && context.UpdateNoticeSeen(false, version),
                "The actual installed updater detects the isolated release and opens the new notice.");
            check(context.updateDownload is null && context.updateState == UpdateState.Available,
                "The installed reminder leaves the release available without downloading it.");
            context.updateNoticeWindow!.Close();
            using var panel = new Form { Opacity = 0, ShowInTaskbar = false };
            var controls = context.BuildUpdateControls(panel);
            panel.Controls.Add(controls);
            panel.Show();
            var notes = controls.Controls.OfType<TextBox>().Single(x => x.AccessibleName == "What's new");
            var expected = context.availableUpdate!.TargetFullRelease.NotesMarkdown?.Trim().ReplaceLineEndings("\r\n") ?? "";
            check(notes.Visible == (expected.Length != 0) && notes.Text == expected && notes.ReadOnly && context.updateDownload is null,
                "The installed update settings show the target package's release notes without downloading.");
        }
        finally { context.ExitThread(); }
    }
#endif

    internal static void TestUpdateNotices(string output, Action<bool, string> check)
    {
        var store = new SaveFile(Path.Combine(output, "update-notice-profile"));
        store.Write(SaveFile.Parse("""{"version":2,"settings":{"birds":[],"language":"en"},"collection":[]}"""));
        var same = new Version(0, 10, 8);
        var next = new Version(0, 10, 9);
        using (var context = new PreviewContext(store, output, []))
        {
            try
            {
                context.timer.Stop();
                check(context.AutoCheckEnabled, "Automatic checks are on for an existing save with no preference.");
                var requests = 0;
                var result = new PortableUpdates.Result(PortableUpdates.State.Unavailable);
                Task<PortableUpdates.Result> Feed(CancellationToken _)
                {
                    requests++;
                    return Task.FromResult(result);
                }

                Run();
                check(requests == 1 && context.updateNoticeWindow is null, "An unavailable background feed stays quiet.");
                result = new(PortableUpdates.State.Current);
                Run();
                check(requests == 2 && context.updateNoticeWindow is null, "The current build does not show a notice.");
                result = Available(same);
                context.focusMode = true;
                Run();
                check(context.updateNoticeWindow is null && !context.UpdateNoticeSeen(true, same.ToString()),
                    "A notice deferred in Focus mode has not been recorded as seen.");
                context.focusMode = false;
                context.RunAutomaticUpdateCheckAsync(Feed).GetAwaiter().GetResult();
                var window = context.updateNoticeWindow!;
                check(requests == 3 && window is { Visible: true } && context.portableResult?.Update?.Version == same &&
                    !context.UpdateNoticeSeen(false, same.ToString()), "A later tick opens the portable notice without another request.");
                using (var frame = new Bitmap(window.ClientSize.Width, window.ClientSize.Height))
                {
                    window.Controls[0].DrawToBitmap(frame, new(Point.Empty, frame.Size));
                    frame.Save(Path.Combine(output, "update-notice.png"));
                }
                var buttons = window.Controls[0].Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>().ToArray();
                check(buttons.Length == 2 && buttons.Any(button => button.Text == "View update") &&
                    buttons.All(button => button.Parent!.ClientRectangle.Contains(button.Bounds)),
                    "The popup offers View update and Later, with both buttons inside their bounds.");
                buttons.Single(button => button.Text == "Later").PerformClick();
                check(context.updateNoticeWindow is null && !context.portableDownloading && context.UpdateNoticeSeen(true, same.ToString()),
                    "Later closes without downloading and remembers the version.");
                Run();
                check(context.updateNoticeWindow is null, "The same version is not shown twice.");

                var outstanding = new TaskCompletionSource<PortableUpdates.Result>();
                context.Settings[PortableLastCheckKey] = 0L;
                var inFlight = context.RunAutomaticUpdateCheckAsync(_ => outstanding.Task);
                context.Settings[AutoCheckKey] = false;
                context.ClearUpdateNotice();
                outstanding.SetResult(Available(next));
                var wait = System.Diagnostics.Stopwatch.StartNew();
                while (!inFlight.IsCompleted && wait.ElapsedMilliseconds < 3000) { Application.DoEvents(); Thread.Sleep(5); }
                check(inFlight.IsCompletedSuccessfully && context.updateNoticeWindow is null && !context.UpdateNoticeSeen(true, next.ToString()),
                    "Closing the preference during a request suppresses its notice.");
                Run();
                check(requests == 4, "A disabled background check makes no request.");
                context.CheckPortableUpdatesAsync(automatic: false, checkRelease: Feed).GetAwaiter().GetResult();
                check(requests == 5 && context.portableResult?.Update?.Version == same && context.updateNoticeWindow is null,
                    "Manual checks still find releases with automatic checks disabled.");
                context.SaveCheckpoint();

                void Run()
                {
                    context.Settings[PortableLastCheckKey] = 0L;
                    context.RunAutomaticUpdateCheckAsync(Feed).GetAwaiter().GetResult();
                }
            }
            finally { context.ExitThread(); }
        }
        using var reopened = new PreviewContext(store, output, []);
        try
        {
            reopened.timer.Stop();
            check(!reopened.AutoCheckEnabled && reopened.UpdateNoticeSeen(true, same.ToString()),
                "Both opting out and portable notice history survive reopening.");
            reopened.Settings[AutoCheckKey] = true;
            reopened.Settings[LegacyInstalledNotice] = "0.10.7";
            reopened.UpdateNoticeResult(true, portable: false, "0.10.7", reopened.updateNoticeGeneration);
            check(reopened.updateNoticeWindow is null, "The installed channel respects an old tray notice.");
            reopened.UpdateNoticeResult(true, portable: false, same.ToString(), reopened.updateNoticeGeneration);
            check(reopened.updateNoticeWindow is { Visible: true } && reopened.UpdateNoticeSeen(false, same.ToString()),
                "The installed channel uses the same window and has independent notice history.");
            reopened.updateNoticeWindow!.Close();
            reopened.UpdateNoticeResult(true, portable: false, same.ToString(), reopened.updateNoticeGeneration);
            check(reopened.updateNoticeWindow is null, "Closing the window is equivalent to Later for installed notices.");
            reopened.Settings[PortableLastCheckKey] = 0L;
            reopened.RunAutomaticUpdateCheckAsync(_ => Task.FromResult(Available(next))).GetAwaiter().GetResult();
            check(reopened.updateNoticeWindow is { Visible: true } && reopened.UpdateNoticeSeen(true, next.ToString()),
                "An even newer version can still notify after restarting.");
        }
        finally { reopened.ExitThread(); }

        static PortableUpdates.Result Available(Version version) => new(PortableUpdates.State.Available, new(version, 200, new('A', 64)));
    }

    internal static void TestFallPreviewPhysics(Action<bool, string> check)
    {
        var peaks = new List<double>();
        foreach (var bounce in new[] { 0d, .15d, 1d })
        {
            var fall = new BirdFall(FallPreviewHeight);
            for (var i = 0; i < 180 && !fall.Settled; i++) fall.Advance(1d / 60, .5, bounce);
            check(fall.Settled && fall.Height == 0, $"The preview settles on its ground at {bounce:P0} bounce.");
            peaks.Add(fall.FirstReboundPeak);
        }
        check(peaks[0] == 0 && peaks[1] > 0 && peaks[2] > 10 * peaks[1],
            "The preview height shows a real rebound at 15% and separates it from zero and maximum bounce.");
    }
}
