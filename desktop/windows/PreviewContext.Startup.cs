using System.Diagnostics;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private sealed record StartupControls(Control View, Func<bool> Confirm, Action Save);

    private StartupControls? BuildStartupControls(Form panel)
    {
        if (diagnostics is not null || Program.LocalPreview || Program.SparrowPreview ||
            WindowsStartup.ForCurrentUser() is not { } startup || WindowsStartup.Current() is not { } current)
            return null;
        return BuildStartupControls(panel, startup, current);
    }

    private StartupControls BuildStartupControls(Form panel, WindowsStartup startup, WindowsStartup.Target current)
    {
        var title = T("开机自启动", "開機自動啟動", "Start with Windows");
        var view = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1 };
        var status = PixelUi.TextLine("");
        var picker = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = title };
        PixelUi.SizePicker(picker, 218);
        PixelUi.Stack(view, picker);
        PixelUi.Stack(view, status);
        view.SizeChanged += (_, _) =>
            status.MaximumSize = new(Math.Max(1, view.ClientSize.Width - PixelUi.Px(view, 12)), 0);

        WindowsStartup.Target? selected;
        try { selected = startup.Read(); }
        catch (Exception error) when (WindowsStartup.IsStorageError(error))
        {
            Trace.WriteLine(error);
            picker.Enabled = false;
            picker.Items.Add(T("无法读取设置", "無法讀取設定", "Settings unavailable"));
            picker.SelectedIndex = 0;
            return new(view, () => true, () => { });
        }
        var thisEdition = Edition(current);
        picker.Items.Add(T("关闭", "關閉", "Off"));
        picker.Items.Add(T($"使用此版本（{thisEdition}）", $"使用此版本（{thisEdition}）", $"Use this copy ({thisEdition})"));
        if (selected is not null && !WindowsStartup.Same(selected, current))
        {
            var edition = Edition(selected);
            picker.Items.Add(T($"保留已选版本（{edition}）", $"保留已選版本（{edition}）", $"Keep selected copy ({edition})"));
        }
        picker.SelectedIndex = selected is null ? 0 : WindowsStartup.Same(selected, current) ? 1 : 2;
        if (selected is not null)
        {
            status.Text = selected.IsAvailable ? selected.Executable :
                T("找不到已选版本。请重新选择。", "找不到已選版本。請重新選擇。", "Selected copy not found. Select it again.");
        }
        var initial = picker.SelectedIndex;
        return new(view, Confirm, Save);

        string Edition(WindowsStartup.Target target) => target.Installed
            ? T("安装版", "安裝版", "installed") : T("便携版", "可攜版", "portable");

        bool Confirm()
        {
            if (initial != 2 || picker.SelectedIndex != 1) return true;
            return MessageBox.Show(panel,
                T("将登录时启动的 Birdblob 换成当前运行的版本？",
                    "將登入時啟動的 Birdblob 換成目前執行的版本？",
                    "Switch to this copy of Birdblob at sign-in?"),
                title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        void Save()
        {
            if (picker.SelectedIndex == initial) return;
            try
            {
                if (startup.TryChange(selected, picker.SelectedIndex == 1 ? current : null)) return;
                MessageBox.Show(T("自启动选择已在别处更改。请重新打开设置。", "自動啟動選擇已在別處變更。請重新開啟設定。",
                    "The startup choice changed elsewhere. Reopen settings."), title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception error) when (WindowsStartup.IsStorageError(error))
            {
                Trace.WriteLine(error);
                var message = error is PathTooLongException
                    ? T("程序路径太长，无法设置自启动。", "程式路徑太長，無法設定自動啟動。", "The app path is too long for Windows startup.")
                    : T("无法保存自启动设置。原选择未更改。", "無法儲存自動啟動設定。原選擇未變更。",
                        "Could not save the startup setting. Your previous choice was kept.");
                MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
