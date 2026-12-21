using System.Diagnostics;
using Velopack.Locators;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private bool CanCheckPortableUpdates => !Program.LocalPreview && !storage.SparrowPreview && !StartupLoginQa.SuppressUpdates &&
        PortableUpdates.IsStableVersion(WindowsUpdates.BuildVersion) &&
        (!VelopackLocator.IsCurrentSet || VelopackLocator.Current is { IsPortable: true } or { CurrentlyInstalledVersion: null });

    private Control BuildPortableUpdateControls(
        Func<CancellationToken, Task<PortableUpdates.Result>>? checkRelease = null, Func<string, bool>? openPage = null)
    {
        checkRelease ??= token => PortableUpdates.CheckAsync(WindowsUpdates.BuildVersion, token);
        openPage ??= OpenPortableReleasePage;
        var stack = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1 };
        var status = PixelUi.TextLine("");
        var actions = Row();
        var page = PortableUpdates.ReleasesPage;
        CancellationTokenSource? pending = null;
        var check = new Button { AutoSize = true, Text = T("检查更新", "檢查更新", "Check for updates") };
        actions.Controls.Add(check);
        var releases = Button(actions, T("打开发布页", "開啟發布頁", "Open release page"), () =>
        {
            if (!openPage(page)) status.Text = T("未能打开浏览器。", "未能開啟瀏覽器。", "Couldn’t open the browser.");
        });
        check.Click += (_, _) => _ = CheckAsync();
        PixelUi.Stack(stack, actions);
        PixelUi.Stack(stack, status);
        stack.SizeChanged += (_, _) => status.MaximumSize = new(Math.Max(1, stack.ClientSize.Width - PixelUi.Px(stack, 12)), 0);
        stack.Disposed += (_, _) => pending?.Cancel();
        return stack;

        async Task CheckAsync()
        {
            if (pending is not null || exiting) return;
            using var request = new CancellationTokenSource();
            pending = request;
            check.Enabled = releases.Enabled = false;
            status.Text = T("正在检查更新…", "正在檢查更新…", "Checking for updates…");
            try
            {
                var result = await checkRelease(request.Token);
                if (request.IsCancellationRequested || stack.IsDisposed || exiting) return;
                page = result.Page ?? PortableUpdates.ReleasesPage;
                var version = result.Latest;
                status.Text = result.Status switch
                {
                    PortableUpdates.State.Current => T("已经是最新版本。", "已是最新版本。", "You’re up to date."),
                    PortableUpdates.State.NoZip => T($"发现新版 {version}，但尚无便携 ZIP。", $"發現新版 {version}，但尚無便攜 ZIP。",
                        $"Version {version} has no portable ZIP yet."),
                    PortableUpdates.State.Available when openPage(page) => T($"发现新版 {version}，已打开发布页。",
                        $"發現新版 {version}，已開啟發布頁。", $"Version {version} is available. Release page opened."),
                    PortableUpdates.State.Available => T($"发现新版 {version}，但未能打开浏览器。",
                        $"發現新版 {version}，但未能開啟瀏覽器。", $"Version {version} is available, but the browser couldn’t open."),
                    _ => T("暂时无法检查更新，可打开发布页查看。", "暫時無法檢查更新，可開啟發布頁查看。",
                        "Couldn’t check for updates. You can still open the release page.")
                };
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            finally
            {
                pending = null;
                if (!stack.IsDisposed) check.Enabled = releases.Enabled = true;
            }
        }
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
