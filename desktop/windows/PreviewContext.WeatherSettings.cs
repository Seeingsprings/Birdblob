using System.ComponentModel;
using System.Diagnostics;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private (Control View, Func<WeatherCity?> GetCity, Action RequireCity) BuildWeatherSettings(
        Form owner, CheckBox enabled, Func<string> searchLanguage)
    {
        var selected = SelectedWeatherCity();
        CancellationTokenSource? search = null;
        var view = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Margin = new(0, 2, 0, 8) };
        view.ColumnStyles.Add(new(SizeType.Percent, 100));
        var fields = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new(0) };
        fields.ColumnStyles.Add(new(SizeType.Percent, 100));
        fields.ColumnStyles.Add(new(SizeType.AutoSize));
        var query = new TextBox
        {
            Dock = DockStyle.Top, MaxLength = 64, Margin = new(0, 4, 6, 4),
            PlaceholderText = T("输入城市名", "輸入城市名", "Enter a city"),
            AccessibleName = T("城市名称", "城市名稱", "City name")
        };
        var results = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Visible = false,
            AccessibleName = T("选择搜索到的城市", "選擇搜尋到的城市", "Choose a matching city"), Margin = new(0, 4, 0, 3)
        };
        var status = PixelUi.TextLine("");
        fields.Controls.Add(query, 0, 0);
        var button = Button(fields, T("搜索城市", "搜尋城市", "Search cities"), () => _ = SearchAsync());
        fields.SetCellPosition(button, new(1, 0));
        PixelUi.Stack(view, fields);
        PixelUi.Stack(view, results);
        PixelUi.Stack(view, status);
        var links = Row();
        AddAttribution(T("天气：Open-Meteo", "天氣：Open-Meteo", "Weather: Open-Meteo"), "https://open-meteo.com/");
        AddAttribution(T("城市：GeoNames", "城市：GeoNames", "Cities: GeoNames"), "https://www.geonames.org/");
        PixelUi.Stack(view, links);
        view.SizeChanged += (_, _) => status.MaximumSize = new(Math.Max(1, view.ClientSize.Width - 4), 0);
        owner.Disposed += (_, _) => CancelSearch();
        enabled.CheckedChanged += (_, _) => UpdateConsent();
        query.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || !button.Enabled) return;
            e.SuppressKeyPress = true;
            button.PerformClick();
        };
        results.SelectedIndexChanged += (_, _) =>
        {
            if (results.SelectedItem is not WeatherCity city) return;
            selected = city;
            ShowSelected();
        };
        UpdateConsent();
        return (view, () => selected, () =>
        {
            status.Text = T("请先搜索并选择一个城市。", "請先搜尋並選擇一個城市。", "Search for and choose a city first.");
            if (results.Visible) results.Focus(); else query.Focus();
        });

        void ShowSelected()
        {
            status.Text = selected is { } city
                ? T($"已选：{city.DisplayName}", $"已選：{city.DisplayName}", $"Selected: {city.DisplayName}")
                : T("尚未选择城市。", "尚未選擇城市。", "No city selected.");
        }

        void CancelSearch()
        {
            var operation = search;
            search = null;
            operation?.Cancel(); // The running search owns disposal.
        }

        void UpdateConsent()
        {
            if (!enabled.Checked)
            {
                CancelSearch();
                query.Clear(); results.Items.Clear(); results.Visible = false;
            }
            fields.Enabled = results.Enabled = enabled.Checked;
            if (enabled.Checked) ShowSelected();
            else status.Text = T("天气已关闭。", "天氣已關閉。", "Weather is off.");
        }

        async Task SearchAsync()
        {
            if (owner.IsDisposed || !enabled.Checked) return;
            var name = query.Text.Trim();
            if (name.Length < 2)
            {
                status.Text = T("请输入至少两个字或字母。", "請輸入至少兩個字或字母。", "Enter at least two characters.");
                return;
            }
            CancelSearch();
            using var operation = new CancellationTokenSource();
            search = operation;
            results.Items.Clear(); results.Visible = false;
            status.Text = T("正在搜索城市…", "正在搜尋城市…", "Searching for cities…");
            try
            {
                var matches = await weatherProvider.SearchAsync(name, searchLanguage(), operation.Token);
                if (!CanUpdate()) return;
                if (matches.Count == 0)
                {
                    status.Text = T("没有找到城市。试试其他拼法。", "沒有找到城市。試試其他拼法。", "No cities found. Try another spelling.");
                    return;
                }
                results.Items.AddRange(matches.Cast<object>().ToArray());
                var widest = matches.Max(city => TextRenderer.MeasureText(city.DisplayName, results.Font).Width);
                results.DropDownWidth = Math.Max(results.Width, Math.Min(widest + 40, Screen.FromControl(owner).WorkingArea.Width - 24));
                results.Visible = true;
                status.Text = T("请从结果中选一个城市。", "請從結果中選一個城市。", "Choose one of the matching cities.");
            }
            catch (Exception error) when (OpenMeteoWeather.IsUnavailable(error))
            {
                if (CanUpdate()) status.Text = T("暂时无法搜索城市。请稍后再试。", "暫時無法搜尋城市。請稍後再試。", "City search is unavailable. Try again later.");
            }
            finally { if (search == operation) search = null; }

            bool CanUpdate() => search == operation && !operation.IsCancellationRequested && !owner.IsDisposed && enabled.Checked;
        }

        void AddAttribution(string label, string url)
        {
            var link = new LinkLabel { Text = label, AutoSize = true, Margin = new(0, 1, 12, 2), LinkColor = PixelUi.Ink };
            link.LinkClicked += (_, _) =>
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                catch (Win32Exception) { }
            };
            links.Controls.Add(link);
        }
    }
}
