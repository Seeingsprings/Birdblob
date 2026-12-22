using System.Diagnostics;
using Velopack;
using Timer = System.Windows.Forms.Timer;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private const int UpdateSection = 5;
    private const string AutoCheckKey = "autoCheckUpdates";
    private const string LastCheckKey = "lastUpdateCheckUtcTicks";
    private const string PortableLastCheckKey = "lastPortableUpdateCheckUtcTicks";
    private WindowsUpdates? updater;
    private Timer? updateTimer;
    private CancellationTokenSource? updateDownload;
    private UpdateInfo? availableUpdate;
    private Form? settingsPanel;
    private Action? refreshUpdateControls;
    private UpdateState updateState;
    private int updateProgress;

    private enum UpdateState { Idle, Checking, Current, Available, Downloading, CheckFailed, DownloadFailed, SaveFailed }

    private void StartUpdateChecks()
    {
        if (diagnostics is not null || storage.SparrowPreview || StartupLoginQa.SuppressUpdates) return;
        if (!Program.LocalPreview)
        {
            try { updater = WindowsUpdates.Open(); }
            catch (Exception error) { Trace.WriteLine(error); }
        }
        if (updater is null && !CanCheckPortableUpdates) return;
        updateTimer = new Timer { Interval = LocalReminderPreview.Enabled ? 8_000 : 60_000 };
        updateTimer.Tick += async (_, _) => await RunAutomaticUpdateCheckAsync();
        updateTimer.Start();
    }

    private bool AutoCheckEnabled => SaveFile.Read(Settings, AutoCheckKey, true);

    private async Task RunAutomaticUpdateCheckAsync(Func<CancellationToken, Task<PortableUpdates.Result>>? checkPortable = null)
    {
        if (exiting || !AutoCheckEnabled) return;
        var lastKey = updater is null ? PortableLastCheckKey : LastCheckKey;
        if (WindowsUpdates.AutoCheckDue(DateTimeOffset.UtcNow, SaveFile.Read(Settings, lastKey, 0L)))
        {
            if (updater is not null) await CheckUpdatesAsync(automatic: true);
            else if (CanCheckPortableUpdates || checkPortable is not null)
                await CheckPortableUpdatesAsync(automatic: true, checkRelease: checkPortable);
        }
        TryShowUpdateNotice();
    }

    private void RecordUpdateCheck(string key)
    {
        Settings[key] = DateTimeOffset.UtcNow.UtcTicks;
        Save(report: false);
    }

    private void StopUpdateChecks()
    {
        updateTimer?.Dispose();
        updateDownload?.Cancel();
        portableCheck?.Cancel();
        ClearUpdateNotice();
    }

    private void OpenUpdateSettings()
    {
        if (exiting) return;
        if (settingsPanel is { } panel)
        {
            panel.Controls.OfType<SettingsDeck>().Single().OpenSection(UpdateSection);
            panel.Activate();
        }
        else ShowSettings(UpdateSection);
    }

    private async Task CheckUpdatesAsync(bool automatic)
    {
        if (updater is null || exiting || (automatic && !AutoCheckEnabled) ||
            updateState is UpdateState.Checking or UpdateState.Downloading) return;
        var noticeGeneration = updateNoticeGeneration;
        RecordUpdateCheck(LastCheckKey);
        SetUpdateState(UpdateState.Checking);
        try
        {
            var update = await Task.Run(updater.CheckAsync);
            if (exiting) return;
            availableUpdate = update;
            SetUpdateState(update is null ? UpdateState.Current : UpdateState.Available);
            UpdateNoticeResult(automatic, portable: false, update?.TargetFullRelease.Version.ToString(), noticeGeneration);
        }
        catch (Exception error)
        {
            Trace.WriteLine(error);
            if (!exiting) SetUpdateState(automatic ? availableUpdate is null ? UpdateState.Idle : UpdateState.Available : UpdateState.CheckFailed);
        }
    }

    private async Task InstallUpdateAsync()
    {
        if (updater is null || availableUpdate is not { } update || exiting ||
            updateState is UpdateState.Checking or UpdateState.Downloading) return;
        using var download = updateDownload = new CancellationTokenSource();
        updateProgress = 0;
        SetUpdateState(UpdateState.Downloading);
        try
        {
            var progress = new Progress<int>(value =>
            {
                if (exiting || updateDownload != download || updateState != UpdateState.Downloading) return;
                updateProgress = Math.Clamp(value, 0, 100);
                refreshUpdateControls?.Invoke();
            });
            await Task.Run(() => updater.DownloadAsync(update, ((IProgress<int>)progress).Report, download.Token));
            if (exiting) return;
            foreach (var bird in birds) bird.FinishGesture(true);
            if (!updater.ApplyAfterSave(update, () => SaveCheckpoint()))
            {
                SetUpdateState(UpdateState.SaveFailed);
                return;
            }
            if (settingsPanel is { } panel) panel.DialogResult = DialogResult.Cancel;
            ExitThread();
        }
        catch (Exception error)
        {
            Trace.WriteLine(error);
            if (!exiting) SetUpdateState(UpdateState.DownloadFailed);
        }
        finally { updateDownload = null; }
    }

    private void SetUpdateState(UpdateState state)
    {
        updateState = state;
        refreshUpdateControls?.Invoke();
    }

    private Control BuildUpdateControls(Form panel)
    {
        var stack = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1 };
        var status = PixelUi.TextLine("");
        var progress = new ProgressBar { Width = 180, Visible = false };
        var actions = Row();
        var check = Button(actions, T("检查更新", "檢查更新", "Check for updates"), () => _ = CheckUpdatesAsync(automatic: false));
        var install = Button(actions, T("更新并重启", "更新並重新啟動", "Update and restart"), () => _ = InstallUpdateAsync());
        var details = Button(actions, T("查看更新说明", "查看更新說明", "Release notes"), () =>
        {
            if (availableUpdate is not { } update) return;
            try { Process.Start(new ProcessStartInfo(WindowsUpdates.ReleasePage(update.TargetFullRelease.Version.ToString())) { UseShellExecute = true })?.Dispose(); }
            catch (System.ComponentModel.Win32Exception error) { Trace.WriteLine(error); }
        });
        PixelUi.Stack(stack, status);
        PixelUi.Stack(stack, progress);
        PixelUi.Stack(stack, actions);
        var showNotes = AddReleaseNotes(stack);
        void Refresh()
        {
            var release = availableUpdate?.TargetFullRelease;
            var version = release?.Version.ToString();
            var downloading = updateState == UpdateState.Downloading;
            var busy = downloading || updateState == UpdateState.Checking;
            check.Enabled = !busy;
            install.Visible = details.Visible = version is not null;
            install.Enabled = !busy;
            progress.Visible = downloading;
            progress.Value = updateProgress;
            status.Text = updateState switch
            {
                UpdateState.Checking => T("正在检查更新…", "正在檢查更新…", "Checking for updates…"),
                UpdateState.Current => T("已经是最新版本。", "已是最新版本。", "You’re up to date."),
                UpdateState.Available => T($"发现新版本 {version}。", $"發現新版本 {version}。", $"Version {version} is available."),
                UpdateState.Downloading => T($"正在下载 {version}（{updateProgress}%）…", $"正在下載 {version}（{updateProgress}%）…",
                    $"Downloading {version} ({updateProgress}%)…"),
                UpdateState.CheckFailed => T("暂时无法检查更新，请稍后重试。", "暫時無法檢查更新，請稍後再試。", "Couldn’t check for updates. Try again later."),
                UpdateState.DownloadFailed => T("更新未完成，仍可继续使用当前版本。", "更新未完成，仍可繼續使用目前版本。", "Update could not finish. You can keep using this version."),
                UpdateState.SaveFailed => T("进度未能保存，暂未安装更新。", "進度未能儲存，尚未安裝更新。", "Progress could not be saved. The update was not installed."),
                _ => T("你可以随时检查有没有新版本。", "你可以隨時檢查有沒有新版本。", "You can check for a new version any time.")
            };
            showNotes(updateState is UpdateState.Checking or UpdateState.CheckFailed ? null : version, release?.NotesMarkdown);
        }
        void Fit() => status.MaximumSize = new(Math.Max(1, stack.ClientSize.Width - PixelUi.Px(stack, 12)), 0);
        stack.SizeChanged += (_, _) => Fit();
        refreshUpdateControls = Refresh;
        panel.Disposed += (_, _) => refreshUpdateControls = null;
        Refresh();
        return stack;
    }

    private Action<string?, string?> AddReleaseNotes(TableLayoutPanel stack)
    {
        var title = T("本次更新内容", "本次更新內容", "What's new");
        var heading = PixelUi.TextLine(title, heading: true);
        var missing = PixelUi.TextLine(T("此版本未提供更新说明，可打开发布页查看。",
            "此版本未提供更新說明，可開啟發布頁查看。", "No release notes were provided. You can open the release page for details."));
        var text = new TextBox
        {
            AccessibleName = title, ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle, Margin = new(0, 0, 0, 6)
        };
        text.HandleCreated += (_, _) => FitHeight();
        text.DpiChangedAfterParent += (_, _) => FitHeight();
        stack.SizeChanged += (_, _) => missing.MaximumSize = new(Math.Max(1, stack.ClientSize.Width - PixelUi.Px(stack, 12)), 0);
        PixelUi.Stack(stack, heading);
        PixelUi.Stack(stack, missing);
        PixelUi.Stack(stack, text);
        void FitHeight() => text.Height = PixelUi.Px(text, 134);
        FitHeight();
        return (version, notes) =>
        {
            var content = notes?.Trim().ReplaceLineEndings("\r\n") ?? "";
            heading.Visible = version is not null;
            missing.Visible = version is not null && content.Length == 0;
            text.Visible = version is not null && content.Length != 0;
            if (text.Text != content) text.Text = content;
        };
    }
}
