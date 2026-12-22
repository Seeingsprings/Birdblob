using System.Diagnostics;
using Velopack.Locators;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private PortableUpdates.Result? portableResult;
    private CancellationTokenSource? portableCheck;
    private bool portableDownloading;
    private Action? refreshPortableUpdateControls;

    private bool CanCheckPortableUpdates => LocalReminderPreview.Enabled || !Program.LocalPreview && !storage.SparrowPreview && !StartupLoginQa.SuppressUpdates &&
        PortableUpdates.StableVersion(WindowsUpdates.BuildVersion) is not null &&
        (!VelopackLocator.IsCurrentSet || VelopackLocator.Current is { IsPortable: true } or { CurrentlyInstalledVersion: null });

    private async Task CheckPortableUpdatesAsync(bool automatic, CancellationToken cancellation = default,
        Func<CancellationToken, Task<PortableUpdates.Result>>? checkRelease = null)
    {
        if (exiting || portableCheck is not null || portableDownloading || (automatic && !AutoCheckEnabled)) return;
        using var request = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        portableCheck = request;
        var noticeGeneration = updateNoticeGeneration;
        RecordUpdateCheck(PortableLastCheckKey);
        refreshPortableUpdateControls?.Invoke();
        try
        {
            var result = await (checkRelease ?? ReadPortableReleaseAsync)(request.Token);
            if (request.IsCancellationRequested || exiting) return;
            if (result.Status != PortableUpdates.State.Unavailable || !automatic)
            {
                portableResult = result;
                UpdateNoticeResult(automatic, portable: true, result.Update?.Version.ToString(), noticeGeneration);
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        finally
        {
            portableCheck = null;
            if (!exiting) refreshPortableUpdateControls?.Invoke();
        }
    }

    private static Task<PortableUpdates.Result> ReadPortableReleaseAsync(CancellationToken token) =>
        LocalReminderPreview.Enabled ? LocalReminderPreview.CheckAsync(token) : PortableUpdates.CheckAsync(WindowsUpdates.BuildVersion, token);

    private Control BuildPortableUpdateControls(
        Func<CancellationToken, Task<PortableUpdates.Result>>? checkRelease = null, Func<string, bool>? openPage = null,
        Func<PortableUpdates.Release, bool>? confirmUpdate = null,
        Func<PortableUpdates.Release, IProgress<int>, CancellationToken, Task>? applyUpdate = null)
    {
        var simulated = LocalReminderPreview.Enabled && checkRelease is null;
        openPage ??= OpenPortableReleasePage;
        applyUpdate ??= ApplyPortableUpdateAsync;
        var stack = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1 };
        var status = PixelUi.TextLine("");
        var actions = Row();
        CancellationTokenSource? pending = null;
        var check = new Button { AutoSize = true, Text = T("检查更新", "檢查更新", "Check for updates") };
        actions.Controls.Add(check);
        var install = new Button { AutoSize = true, Text = T("下载并更新", "Download and update"), Visible = false };
        actions.Controls.Add(install);
        var progress = new ProgressBar { Width = 180, Visible = false };
        var releases = simulated ? null : Button(actions, T("打开发布页", "開啟發布頁", "Open release page"), () =>
        {
            if (!openPage(portableResult?.Update?.Page ?? PortableUpdates.ReleasesPage))
                status.Text = T("未能打开浏览器。", "未能開啟瀏覽器。", "Couldn’t open the browser.");
        });
        check.Click += (_, _) => _ = CheckAsync();
        install.Click += (_, _) => _ = InstallAsync();
        PixelUi.Stack(stack, actions);
        PixelUi.Stack(stack, status);
        if (simulated) PixelUi.Stack(stack, PixelUi.TextLine(T("本地模拟 · 不下载或安装", "Local simulation · No download or installation")));
        PixelUi.Stack(stack, progress);
        var showNotes = AddReleaseNotes(stack);
        stack.SizeChanged += (_, _) => status.MaximumSize = new(Math.Max(1, stack.ClientSize.Width - PixelUi.Px(stack, 12)), 0);
        refreshPortableUpdateControls = Refresh;
        stack.Disposed += (_, _) =>
        {
            if (refreshPortableUpdateControls == Refresh) refreshPortableUpdateControls = null;
            pending?.Cancel();
        };
        Refresh();
        return stack;

        async Task CheckAsync()
        {
            if (pending is not null || portableCheck is not null || exiting) return;
            using var request = new CancellationTokenSource();
            pending = request;
            try { await CheckPortableUpdatesAsync(automatic: false, request.Token, checkRelease); }
            finally
            {
                pending = null;
                if (!stack.IsDisposed) RefreshActions();
            }
        }

        void RefreshActions()
        {
            check.Enabled = install.Enabled = pending is null && portableCheck is null && !portableDownloading;
            if (releases is not null) releases.Enabled = check.Enabled;
            install.Visible = !simulated && portableCheck is null && portableResult?.Update is not null;
        }

        void Refresh()
        {
            RefreshActions();
            var release = portableCheck is null ? portableResult?.Update : null;
            var version = release?.Version.ToString();
            status.Text = portableCheck is not null
                ? T("正在检查更新…", "正在檢查更新…", "Checking for updates…")
                : portableResult?.Status switch
                {
                    PortableUpdates.State.Current => T("已经是最新版本。", "已是最新版本。", "You’re up to date."),
                    PortableUpdates.State.Available => simulated
                        ? T($"本地测试源提供模拟新版 {version}。", $"The local feed offers simulated version {version}.")
                        : T($"发现新版 {version}。", $"Version {version} is available."),
                    PortableUpdates.State.Unavailable when simulated => T("无法读取本地测试源。", "Couldn’t read the local test feed."),
                    PortableUpdates.State.Unavailable => T("暂时无法检查更新，可打开发布页查看。", "暫時無法檢查更新，可開啟發布頁查看。",
                        "Couldn’t check for updates. You can still open the release page."),
                    _ => ""
                };
            showNotes(version, release?.NotesFor(Language));
        }

        async Task InstallAsync()
        {
            if (simulated || pending is not null || portableCheck is not null || portableDownloading || exiting ||
                portableResult?.Update is not { } selected) return;
            var approved = confirmUpdate?.Invoke(selected) ?? MessageBox.Show(stack.FindForm(),
                T($"下载 {selected.Version} 并在验证通过后重启 Birdblob？",
                    $"Download {selected.Version} and restart Birdblob after verification?"),
                T("下载并更新", "Download and update"), MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            if (!approved || stack.IsDisposed || exiting || portableCheck is not null || portableResult?.Update != selected) return;
            using var request = new CancellationTokenSource();
            pending = request;
            portableDownloading = true;
            RefreshActions();
            progress.Value = 0;
            progress.Visible = true;
            status.Text = T("正在下载和校验更新…", "Downloading and verifying the update…");
            try
            {
                await applyUpdate(selected, new Progress<int>(percent =>
                {
                    if (!stack.IsDisposed && pending == request) progress.Value = percent;
                }), request.Token);
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            catch (Exception error) when (PortableUpdates.IsFailure(error))
            {
                Trace.WriteLine(error);
                if (!stack.IsDisposed)
                    status.Text = T("更新未完成，当前版本未更改。", "Update failed. The current version is unchanged.");
            }
            finally
            {
                portableDownloading = false;
                pending = null;
                if (!stack.IsDisposed)
                {
                    progress.Visible = false;
                    RefreshActions();
                }
            }
        }
    }

    private async Task ApplyPortableUpdateAsync(PortableUpdates.Release update, IProgress<int> progress,
        CancellationToken token)
    {
        if (Program.LocalPreview) throw new InvalidOperationException("Local previews cannot apply updates.");
        var executable = Environment.ProcessPath!;
        using var staged = await Task.Run(() => PortableUpdateApply.StageAsync(executable, update, progress, token), token);
        token.ThrowIfCancellationRequested();
        if (exiting) return;
        foreach (var bird in birds) bird.FinishGesture(true);
        if (!SaveCheckpoint()) throw new IOException("Could not save progress before restarting.");
        staged.Start(executable, update, Language == "en");
        if (settingsPanel is { } panel) panel.DialogResult = DialogResult.Cancel;
        ExitThread();
    }

    private static bool OpenPortableReleasePage(string page)
    {
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(page) { UseShellExecute = true });
            return true;
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            Trace.WriteLine(error);
            return false;
        }
    }
}
