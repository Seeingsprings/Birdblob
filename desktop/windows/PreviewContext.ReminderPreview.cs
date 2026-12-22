namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private readonly Dictionary<(string Species, string Scene), bool> localDialogueTones = [];

    private MenuChoice[] ReminderPreviewMenu() =>
    [
        new(T("预览新气泡", "Preview new bubbles"), Children:
        [
            Scene("midday", T("午间问候", "Midday hello")),
            Scene("return_visit", T("重逢", "Welcome back")),
            Scene("pet", T("摸摸", "Scritches")),
            Scene("caret_yield", T("输入光标让路", "Giving the text cursor space")),
            Scene("food", T("喂食", "Feeding")),
            Scene("repeat", T("连点回应", "Repeated taps"))
        ], Enabled: GreetingPreviewSpeaker() is not null && !focusMode),
        new(T("重播更新提示（本地模拟）", "Replay update notice (local)"), () => _ = ReplayLocalUpdateNoticeAsync(),
            Enabled: AutoCheckEnabled)
    ];

    private MenuChoice Scene(string key, string label) => new(label, () =>
    {
        if (!LocalReminderPreview.Enabled || focusMode || GreetingPreviewSpeaker() is not { } bird) return;
        var species = bird.Motion.Species;
        var group = (species, key);
        var joke = localDialogueTones.GetValueOrDefault(group);
        var id = $"{species}/{key}/{(joke ? "joke" : "kind")}";
        if (ItemCatalog.Shared.ReplayLine(Language, species, id) is not { } line) return;
        bird.ClearSpeech();
        if (bird.Speak(line.Text, SpeechSeconds(line.Text), priority: 3)) localDialogueTones[group] = !joke;
    });

    private async Task ReplayLocalUpdateNoticeAsync()
    {
        if (!LocalReminderPreview.Enabled || !AutoCheckEnabled || exiting || portableCheck is not null) return;
        ClearUpdateNotice();
        Settings.Remove(PortableNotices);
        await CheckPortableUpdatesAsync(automatic: true);
    }

    internal static void TestReminderPreview(string output, Action<bool, string> check)
    {
        if (!LocalReminderPreview.Enabled) return;
        var store = new SaveFile(Path.Combine(output, "reminder-preview-profile"));
        store.Write(LocalReminderPreview.SeedProfile());
        using var context = new PreviewContext(store, output, []);
        try
        {
            context.timer.Stop();
            var bird = context.birds[0];
            var crow = bird.Motion.Species;
            var submenu = context.TrayMenu().Single(entry => entry.Text == "预览新气泡").Children!;
            check(context.birds.Count == 5 && context.CaretAvoidanceEnabled && submenu.Count == 6,
                "The local preview starts with five species, caret avoidance and six preview scenes.");
            var scene = submenu.Single(entry => entry.Text == "输入光标让路");
            var originalCount = context.bubbleProgress.Count(crow);
            foreach (var tone in new[] { "kind", "joke" })
            {
                scene.Run!();
                var expected = ItemCatalog.Shared.ReplayLine("zh-CN", crow, $"{crow}/caret_yield/{tone}")!.Text;
                check(bird.CurrentSpeech == expected && bird.PresentSpeech(context.clock.Elapsed.TotalSeconds, []) &&
                    context.bubbleProgress.Count(crow) == originalCount,
                    $"The preview can show the new {tone} line without unlocking it.");
            }
            var replay = context.ReplayLocalUpdateNoticeAsync();
            var wait = System.Diagnostics.Stopwatch.StartNew();
            while (!replay.IsCompleted && wait.ElapsedMilliseconds < 5000) { Application.DoEvents(); Thread.Sleep(5); }
            check(replay.IsCompletedSuccessfully && context.updateNoticeWindow is { Visible: true } &&
                context.portableResult?.Update is { } release && release.Version.ToString() == "99.0.0" &&
                release.NotesFor("zh-CN")?.Contains("100%") == true && !context.portableDownloading,
                "The local preview reads the simulated release notes and replays a real popup without downloading.");
        }
        finally { context.ExitThread(); }
    }
}
