using System.Diagnostics;
using Velopack.Locators;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private bool CanCheckPortableUpdates => !Program.LocalPreview && !storage.SparrowPreview && !StartupLoginQa.SuppressUpdates &&
        PortableUpdates.StableVersion(WindowsUpdates.BuildVersion) is not null &&
        (!VelopackLocator.IsCurrentSet || VelopackLocator.Current is { IsPortable: true } or { CurrentlyInstalledVersion: null });

    private Control BuildPortableUpdateControls(
        Func<CancellationToken, Task<PortableUpdates.Result>>? checkRelease = null, Func<string, bool>? openPage = null,
        Func<PortableUpdates.Release, bool>? confirmUpdate = null,
        Func<PortableUpdates.Release, IProgress<int>, CancellationToken, Task>? applyUpdate = null)
    {
        checkRelease ??= token => PortableUpdates.CheckAsync(WindowsUpdates.BuildVersion, token);
        openPage ??= OpenPortableReleasePage;
        applyUpdate ??= ApplyPortableUpdateAsync;
        var stack = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1 };
        var status = PixelUi.TextLine("");
        var actions = Row();
        PortableUpdates.Release? update = null;
        CancellationTokenSource? pending = null;
        var check = new Button { AutoSize = true, Text = T("检查更新", "檢查更新", "Check for updates") };
        actions.Controls.Add(check);
        var install = new Button { AutoSize = true, Text = T("下载并更新", "Download and update"), Visible = false };
        actions.Controls.Add(install);
        var progress = new ProgressBar { Width = 180, Visible = false };
        var releases = Button(actions, T("打开发布页", "開啟發布頁", "Open release page"), () =>
        {
            if (!openPage(update?.Page ?? PortableUpdates.ReleasesPage))
                status.Text = T("未能打开浏览器。", "未能開啟瀏覽器。", "Couldn’t open the browser.");
        });
        check.Click += (_, _) => _ = CheckAsync();
        install.Click += (_, _) => _ = InstallAsync();
        PixelUi.Stack(stack, actions);
        PixelUi.Stack(stack, status);
        PixelUi.Stack(stack, progress);
        stack.SizeChanged += (_, _) => status.MaximumSize = new(Math.Max(1, stack.ClientSize.Width - PixelUi.Px(stack, 12)), 0);
        stack.Disposed += (_, _) => pending?.Cancel();
        return stack;

        async Task CheckAsync()
        {
            if (pending is not null || exiting) return;
            using var request = new CancellationTokenSource();
            pending = request;
            check.Enabled = releases.Enabled = install.Enabled = false;
            install.Visible = false;
            update = null;
            status.Text = T("正在检查更新…", "正在檢查更新…", "Checking for updates…");
            try
            {
                var result = await checkRelease(request.Token);
                if (request.IsCancellationRequested || stack.IsDisposed || exiting) return;
                update = result.Update;
                install.Visible = update is not null;
                var version = update?.Version;
                status.Text = result.Status switch
                {
                    PortableUpdates.State.Current => T("已经是最新版本。", "已是最新版本。", "You’re up to date."),
                    PortableUpdates.State.Available => T($"发现新版 {version}。", $"Version {version} is available."),
                    _ => T("暂时无法检查更新，可打开发布页查看。", "暫時無法檢查更新，可開啟發布頁查看。",
                        "Couldn’t check for updates. You can still open the release page.")
                };
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            finally
            {
                pending = null;
                if (!stack.IsDisposed) check.Enabled = releases.Enabled = install.Enabled = true;
            }
        }

        async Task InstallAsync()
        {
            if (pending is not null || exiting || update is not { } selected) return;
            var approved = confirmUpdate?.Invoke(selected) ?? MessageBox.Show(stack.FindForm(),
                T($"下载 {selected.Version} 并在验证通过后重启 Birdblob？",
                    $"Download {selected.Version} and restart Birdblob after verification?"),
                T("下载并更新", "Download and update"), MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            if (!approved || stack.IsDisposed || exiting) return;
            using var request = new CancellationTokenSource();
            pending = request;
            check.Enabled = releases.Enabled = install.Enabled = false;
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
                pending = null;
                if (!stack.IsDisposed)
                {
                    progress.Visible = false;
                    check.Enabled = releases.Enabled = install.Enabled = true;
                }
            }
        }
    }

    private async Task ApplyPortableUpdateAsync(PortableUpdates.Release update, IProgress<int> progress,
        CancellationToken token)
    {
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
