using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private const string InstalledNotices = "installedUpdateNotices";
    private const string PortableNotices = "portableUpdateNotices";
    private const string LegacyInstalledNotice = "lastUpdateNoticeVersion";
    private (bool Portable, string Version)? pendingUpdateNotice;
    private Form? updateNoticeWindow;
    private int updateNoticeGeneration;

    private void UpdateNoticeResult(bool automatic, bool portable, string? version, int generation)
    {
        if (!automatic || !AutoCheckEnabled || generation != updateNoticeGeneration || version is null)
        {
            if (pendingUpdateNotice is { } pending && pending.Portable == portable && pending.Version != version)
                pendingUpdateNotice = null;
            if (updateNoticeWindow?.Tag is ValueTuple<bool, string> showing && showing.Item1 == portable && showing.Item2 != version)
                updateNoticeWindow.Close();
            return;
        }
        pendingUpdateNotice = (portable, version);
        TryShowUpdateNotice();
    }

    private bool UpdateNoticeSeen(bool portable, string version) =>
        (!portable && SaveFile.Read(Settings, LegacyInstalledNotice, "") == version) ||
        (Settings[portable ? PortableNotices : InstalledNotices] is JsonArray seen &&
            seen.OfType<JsonValue>().Any(entry => entry.TryGetValue<string>(out var value) && value == version));

    private void TryShowUpdateNotice()
    {
        if (exiting || !AutoCheckEnabled || pendingUpdateNotice is not { } notice) return;
        if (UpdateNoticeSeen(notice.Portable, notice.Version)) { pendingUpdateNotice = null; return; }
        if (settingsVisible || focusMode || desktopMenu.IsOpen || updateNoticeWindow is not null) return;

        var window = new UpdateNoticeWindow
        {
            Text = LocalReminderPreview.Enabled ? T("Birdblob 更新 · 本地模拟", "Birdblob update · Local simulation")
                : T("Birdblob 更新", "Birdblob 更新", "Birdblob update"),
            Tag = notice, StartPosition = FormStartPosition.Manual, FormBorderStyle = FormBorderStyle.FixedDialog,
            ShowInTaskbar = false, MaximizeBox = false, MinimizeBox = false, Icon = icon
        };
        PixelUi.Prepare(window, LargeUi, display.Dpi);
        var padding = (int)Math.Round(14 * display.Dpi);
        var width = Math.Max(1, Math.Min((int)Math.Round(380 * display.Dpi), display.Area.Width - 2 * padding));
        var stack = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top,
            ColumnCount = 1, Padding = new(padding)
        };
        stack.ColumnStyles.Add(new(SizeType.Percent, 100));
        var heading = PixelUi.TextLine(T("Birdblob 有新版本", "Birdblob 有新版本", "Birdblob has an update"));
        heading.MaximumSize = new(Math.Max(1, width - 2 * padding), 0);
        PixelUi.Stack(stack, heading);
        var versionLabel = PixelUi.TextLine(LocalReminderPreview.Enabled
            ? T($"模拟新版 v{notice.Version}", $"Simulated version v{notice.Version}") : $"v{notice.Version}");
        versionLabel.MaximumSize = heading.MaximumSize;
        PixelUi.Stack(stack, versionLabel);
        var buttons = Row();
        var view = Button(buttons, T("查看更新", "查看更新", "View update"), () =>
        {
            window.Close();
            OpenUpdateSettings();
        });
        var later = Button(buttons, T("稍后", "稍後", "Later"), window.Close);
        PixelUi.Stack(stack, buttons);
        window.Controls.Add(stack);
        window.CancelButton = later;
        PixelUi.Style(window);
        view.BackColor = PixelUi.Sage;
        window.ClientSize = new(width, stack.GetPreferredSize(new(width, 0)).Height);
        window.Location = new(display.Area.Right - window.Width - padding, display.Area.Bottom - window.Height - padding);
        window.FormClosed += (_, _) => { if (updateNoticeWindow == window) updateNoticeWindow = null; };
        updateNoticeWindow = window;
        pendingUpdateNotice = null;
        window.Show();

        var key = notice.Portable ? PortableNotices : InstalledNotices;
        if (Settings[key] is not JsonArray seen) Settings[key] = seen = new();
        seen.Add(notice.Version);
        Save(report: false);
    }

    private void ClearUpdateNotice()
    {
        updateNoticeGeneration++;
        pendingUpdateNotice = null;
        updateNoticeWindow?.Close();
    }

    private sealed class UpdateNoticeWindow : Form
    {
        protected override bool ShowWithoutActivation => true;
    }
}
