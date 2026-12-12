using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal static class FlockLimitUpgradeDialog
{
    internal static int[]? Select(JsonObject data)
    {
        var (dialog, residents) = Create(data);
        using (dialog)
            return dialog.ShowDialog() == DialogResult.OK ? residents.CheckedIndices.Cast<int>().ToArray() : null;
    }

    internal static (Form Dialog, CheckedListBox Residents) Create(JsonObject data)
    {
        var settings = data["settings"]!.AsObject();
        var english = SaveFile.Read(settings, "language", "zh-CN") == "en";
        string T(string zh, string en) => english ? en : zh;
        const int limit = SaveFile.MaxBirds;
        var screen = Screen.PrimaryScreen ?? Screen.AllScreens[0];
        var dialog = PixelUi.Window(T("选择要留下的小鸟", "Choose which birds to keep"), new(480, 440),
            DisplayTarget.From(screen), SaveFile.Read(settings, "uiSize", "standard") == "large", new(340, 305));
        dialog.MaximizeBox = false;
        var residents = new CheckedListBox
        {
            Name = "residents", AccessibleName = T("小鸟名单", "Birds to keep"), Dock = DockStyle.Fill,
            CheckOnClick = true, IntegralHeight = false, BackColor = PixelUi.Surface, ForeColor = PixelUi.Ink,
            Margin = new(0, 10, 0, 10), HorizontalScrollbar = true
        };
        foreach (var (profile, index) in data["profiles"]!.AsArray().Select((profile, index) => (profile, index)))
        {
            var character = ItemCatalog.Shared.Characters[SaveFile.Read(profile, "species", "")];
            var species = T(character.Zh, character.En);
            var nickname = SaveFile.Read(profile, "nickname", "");
            var name = nickname.Length > 0 ? nickname : ItemCatalog.Localize(english ? "en" : "zh-CN", character.Name);
            residents.Items.Add($"{index + 1}. {name} · {species}");
        }

        var prompt = new Label
        {
            Dock = DockStyle.Fill, AutoSize = true, Margin = Padding.Empty,
            Text = T($"新版最多养 {limit} 只小鸟。请选择要留下的 {limit} 只。\n继续前，应用会在存档旁备份整份旧档。",
                $"Choose {limit} birds to keep. Before continuing, Birdblob will save a full backup next to your save file.")
        };
        var count = new Label { Dock = DockStyle.Fill, AutoSize = true, Margin = new(0, 0, 0, 6) };
        var continueButton = new Button
        {
            Text = T("备份并继续", "Back up and continue"), AutoSize = true, DialogResult = DialogResult.OK
        };
        var cancel = new Button { Text = T("退出", "Exit"), AutoSize = true, DialogResult = DialogResult.Cancel };
        PixelUi.Style(continueButton);
        PixelUi.Style(cancel);
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty
        };
        actions.Controls.AddRange([continueButton, cancel]);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new(16), ColumnCount = 1, RowCount = 4 };
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.Controls.Add(prompt, 0, 0);
        layout.Controls.Add(residents, 0, 1);
        layout.Controls.Add(count, 0, 2);
        layout.Controls.Add(actions, 0, 3);
        dialog.Controls.Add(layout);
        dialog.AcceptButton = continueButton;
        dialog.CancelButton = cancel;
        dialog.ActiveControl = residents;
        SetCount(0);
        residents.ItemCheck += (_, e) =>
        {
            var selected = residents.CheckedItems.Count;
            var next = selected + (e.NewValue == CheckState.Checked ? 1 : 0) - (e.CurrentValue == CheckState.Checked ? 1 : 0);
            if (next > limit) { e.NewValue = e.CurrentValue; return; }
            SetCount(next);
        };
        return (dialog, residents);

        void SetCount(int selected)
        {
            count.Text = T($"已选 {selected} / {limit} 只", $"{selected} / {limit} selected");
            continueButton.Enabled = selected == limit;
        }
    }
}
