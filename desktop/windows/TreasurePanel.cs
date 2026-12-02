using System.Diagnostics;
using System.Text.Json.Nodes;
using Timer = System.Windows.Forms.Timer;

namespace Birdblob.Windows;

internal sealed class TreasurePanel : UserControl
{
    private readonly Func<string, string, string, string> t;
    private readonly Func<JsonArray> collection;
    private readonly Func<string[], bool> saveOrder;
    private readonly Func<bool> hasCrow;
    private readonly Sprites sprites;
    private readonly Func<double> time;
    private readonly Stopwatch animation = new();
    private readonly Timer frames = new() { Interval = 80 };
    private readonly Panel shelf = new() { AllowDrop = true, Dock = DockStyle.Top };
    private readonly Label heading = new() { UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
    private readonly List<Button> slots = [];
    private int selectedIndex = -1, pressedIndex = -1;
    private readonly Label description = new() { AutoSize = true, MaximumSize = new(280, 0) };
    private readonly Panel canvas = new() { Width = 186, Height = 94, BackColor = PixelPaper.Sage };
    private readonly Button earlier, later, show;
    private readonly Button? recall;
    private string[] order;
    private Point dragStart;
    private bool readyToDrag;
    private bool active;

    public TreasurePanel(
        Func<string, string, string, string> translate, Func<JsonArray> collection,
        string[] order, Func<string[], bool> saveOrder, Func<bool> hasCrow, Sprites sprites, Func<double> time, Action? recallDiscovery = null)
    {
        t = translate; this.collection = collection; this.order = order; this.saveOrder = saveOrder;
        this.hasCrow = hasCrow; this.sprites = sprites; this.time = time;
        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Inherit;
        BackColor = PixelPaper.Cream;
        ForeColor = PixelPaper.Ink;
        var grid = PixelUi.ScrollPage(out var stack, 0);
        grid.BackColor = BackColor;
        shelf.BackColor = BackColor;
        var header = new Panel { Height = 36, Margin = new(0, 0, 0, 5), BackColor = BackColor };
        header.HandleCreated += (_, _) => header.Height = PixelUi.Px(header, 36);
        header.DpiChangedAfterParent += (_, _) => header.Height = PixelUi.Px(header, 36);
        heading.BackColor = Color.Transparent;
        header.Controls.Add(heading);
        header.Layout += (_, _) =>
        {
            var x = PixelUi.Px(header, 31);
            heading.SetBounds(x, 0, Math.Max(1, header.Width - x), header.Height);
        };
        header.Paint += (_, e) =>
        {
            var px = Math.Max(1, PixelUi.Px(header, 1));
            var stamp = new Rectangle(0, PixelUi.Px(header, 4), PixelUi.Px(header, 23), PixelUi.Px(header, 24));
            PixelPaper.Card(e.Graphics, stamp, PixelPaper.Sage, PixelPaper.Outline, px, raised: true);
            PixelPaper.Glyph(e.Graphics, PaperIcon.Shelf, stamp.X + PixelUi.Px(header, 6), stamp.Y + PixelUi.Px(header, 7), px, PixelPaper.Ink);
        };
        var detail = new FlowLayoutPanel { Dock = DockStyle.Top, FlowDirection = FlowDirection.LeftToRight, WrapContents = true,
            AutoSize = true, BackColor = PixelPaper.Sheet, Padding = new Padding(8), Margin = new Padding(0, 8, 0, 1) };
        detail.HandleCreated += (_, _) => detail.Padding = new(PixelUi.Px(detail, 8));
        detail.DpiChangedAfterParent += (_, _) => detail.Padding = new(PixelUi.Px(detail, 8));
        detail.Paint += (_, e) => PixelPaper.Frame(e.Graphics, detail.ClientRectangle, PixelPaper.Line, PixelUi.Px(detail, 1));
        var info = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = PixelPaper.Sheet };
        info.Controls.Add(description);
        var moves = new FlowLayoutPanel { AutoSize = true, WrapContents = true };
        earlier = AddButton(moves, t("向前移动", "向前移動", "Move earlier"), () => MoveSlot(-1));
        later = AddButton(moves, t("向后移动", "向後移動", "Move later"), () => MoveSlot(1));
        show = AddButton(moves, t("再给小黑看看", "再給小黑看看", "Show Crow again"), Play);
        if (recallDiscovery is not null)
            recall = AddButton(moves, t("回想捡到它时", "回想撿到它時", "Replay the discovery"), recallDiscovery);
        info.Controls.Add(moves);
        detail.Controls.Add(canvas); detail.Controls.Add(info);
        PixelUi.Stack(stack, header); PixelUi.Stack(stack, shelf); PixelUi.Stack(stack, detail); Controls.Add(grid);
        shelf.Resize += (_, _) => ArrangeSlots();
        shelf.DpiChangedAfterParent += (_, _) => ArrangeSlots();
        detail.SizeChanged += (_, _) =>
        {
            var room = Math.Max(1, detail.ClientSize.Width - detail.Padding.Horizontal - PixelUi.Px(detail, 12));
            var sideBySide = room >= PixelUi.Px(detail, 350);
            var picture = Math.Min(PixelUi.Px(detail, sideBySide ? (room >= PixelUi.Px(detail, 470) ? 184 : 110) : 150), room);
            var text = sideBySide ? room - picture : room;
            description.MaximumSize = new(text, 0);
            moves.MaximumSize = new(text, 0);
            canvas.Width = picture;
            canvas.Height = PixelUi.Px(detail, 94);
        };
        shelf.DragOver += DragOverSlot;
        shelf.DragDrop += DropSlot;
        canvas.Paint += DrawPreview;
        frames.Tick += (_, _) => { if (animation.Elapsed.TotalSeconds >= 5) frames.Stop(); canvas.Invalidate(); };
        for (var i = 0; i < order.Length; i++)
        {
            var index = i;
            var slot = new SlotButton(g => DrawSlot(g, index)) { AllowDrop = true };
            slot.Click += (_, _) => SelectSlot(index, animate: true);
            slot.KeyDown += (_, e) =>
            {
                if (e.Alt && e.KeyCode is Keys.Left or Keys.Right)
                {
                    SelectSlot(index, animate: false);
                    MoveSlot(e.KeyCode == Keys.Left ? -1 : 1);
                    if (selectedIndex >= 0) slots[selectedIndex].Focus();
                    e.Handled = true; e.SuppressKeyPress = true;
                }
            };
            slot.MouseDown += (_, e) => { dragStart = Cursor.Position; readyToDrag = e.Button == MouseButtons.Left; pressedIndex = index; };
            slot.MouseMove += (_, e) =>
            {
                var mouse = Cursor.Position;
                if (!readyToDrag || pressedIndex != index || e.Button != MouseButtons.Left ||
                    Math.Abs(mouse.X - dragStart.X) + Math.Abs(mouse.Y - dragStart.Y) < 7) return;
                readyToDrag = false;
                if (ItemCatalog.Find(collection(), order[index]) is not null) slot.DoDragDrop(order[index], DragDropEffects.Move);
            };
            slot.DragOver += DragOverSlot; slot.DragDrop += DropSlot;
            slots.Add(slot); shelf.Controls.Add(slot);
        }
        RefreshShelf(); ArrangeSlots();
    }

    private string? Selected => selectedIndex is var i && i >= 0 && i < order.Length ? order[i] : null;
    private ItemCatalog.Treasure Definition(string id) => ItemCatalog.Shared.Treasures.First(x => x.Id == id);
    private string ItemName(ItemCatalog.Treasure item) => t(item.Zh, item.Tw, item.En);

    public void RefreshShelf()
    {
        var chosen = Selected ?? collection().OfType<JsonObject>().Select(n => SaveFile.Read(n, "kind", "")).FirstOrDefault(order.Contains);
        RebuildList(chosen);
    }

    public void SetActive(bool value)
    {
        active = value;
        if (value) return;
        frames.Stop(); animation.Reset();
    }

    private void RebuildList(string? selected)
    {
        for (var i = 0; i < slots.Count; i++)
        {
            var id = order[i];
            slots[i].Text = ItemCatalog.Find(collection(), id) is not null ? ItemName(Definition(id))
                : t("未发现", "未發現", "Undiscovered");
        }
        var count = order.Count(id => ItemCatalog.Find(collection(), id) is not null);
        heading.Text = t($"已发现 {count} / {order.Length}", $"已發現 {count} / {order.Length}", $"Found {count} / {order.Length}");
        SelectSlot(selected is null ? -1 : Array.IndexOf(order, selected), animate: false);
    }

    private void SelectSlot(int index, bool animate)
    {
        selectedIndex = index;
        foreach (var slot in slots) slot.Invalidate();
        UpdateSelection();
        if (animate && Visible) Play();
    }

    private void ArrangeSlots()
    {
        var columns = Math.Clamp(shelf.Width / PixelUi.Px(shelf, 110), 2, 4);
        var gap = PixelUi.Px(shelf, 8);
        var contentWidth = Math.Max(1, shelf.Width - (columns - 1) * gap);
        var height = Math.Max(PixelUi.Px(shelf, 66), Font.Height * 2 + PixelUi.Px(shelf, 25));
        var required = (slots.Count + columns - 1) / columns * height - gap;
        if (shelf.Height != required) shelf.Height = required;
        for (var i = 0; i < slots.Count; i++)
        {
            var column = i % columns;
            var left = contentWidth * column / columns;
            var right = contentWidth * (column + 1) / columns;
            slots[i].SetBounds(left + gap * column, i / columns * height, Math.Max(1, right - left), height - gap);
        }
    }

    private int SlotAt(int x, int y)
    {
        var point = shelf.PointToClient(new(x, y));
        return slots.FindIndex(b => b.Bounds.Contains(point));
    }
    private void DragOverSlot(object? sender, DragEventArgs e) => e.Effect =
        e.Data?.GetDataPresent(typeof(string)) == true && SlotAt(e.X, e.Y) >= 0 ? DragDropEffects.Move : DragDropEffects.None;
    private void DropSlot(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(typeof(string)) is string id) Reorder(id, SlotAt(e.X, e.Y));
    }

    private void UpdateSelection()
    {
        var selected = Selected;
        var found = selected is null ? null : ItemCatalog.Find(collection(), selected);
        earlier.Enabled = found is not null && selectedIndex > 0;
        later.Enabled = found is not null && selectedIndex < order.Length - 1;
        show.Enabled = found is not null && hasCrow();
        if (recall is not null) recall.Enabled = show.Enabled;
        if (found is null || selected is null)
            description.Text = t("放一件亮晶晶，或等小黑带回一次小发现。", "放一件亮晶晶，或等小黑帶回一次小發現。", "Drop a shiny, or wait for Crow to discover one.");
        else
        {
            var item = Definition(selected);
            var count = SaveFile.Read(found, "count", 1);
            description.Text = ItemName(item) + "\n" + t(item.Note, item.NoteTw, item.NoteEn) +
                (count > 1 ? "\n" + t($"历史拾取：{count} 次", $"歷史拾取：{count} 次", $"Historic finds: {count}") : "");
        }
        canvas.Invalidate();
    }

    private void MoveSlot(int delta) { if (Selected is { } id) Reorder(id, selectedIndex + delta); }
    private void Reorder(string id, int to)
    {
        var from = Array.IndexOf(order, id);
        if (from < 0 || to < 0 || to >= order.Length || from == to || ItemCatalog.Find(collection(), id) is null) return;
        var next = order.ToList();
        next.RemoveAt(from); next.Insert(to, id);
        if (!saveOrder([.. next])) return;
        order = [.. next]; RebuildList(id);
    }

    private void DrawSlot(Graphics g, int index)
    {
        var slot = slots[index];
        var r = slot.ClientRectangle;
        var selected = index == selectedIndex;
        int P(int n) => PixelUi.Px(slot, n);
        var px = P(1);
        g.Clear(PixelPaper.Cream);
        var fill = selected || slot.ClientRectangle.Contains(slot.PointToClient(Cursor.Position)) ? PixelPaper.Sage : PixelPaper.Sheet;
        var card = Rectangle.FromLTRB(0, 0, r.Right - P(2), r.Bottom - P(3));
        PixelPaper.Card(g, card, fill, selected ? PixelPaper.Outline : PixelPaper.Line, px, raised: true);
        var id = order[index];
        var iconY = (card.Height - slot.Font.Height) / 2 + P(9);
        var tray = new Rectangle(card.Width / 2 - P(20), P(4), P(40), P(27));
        PixelPaper.Card(g, tray, selected ? PixelPaper.Sheet : PixelPaper.Rail, PixelPaper.Line, px);
        if (ItemCatalog.Find(collection(), id) is not null)
            ItemCatalog.Shared.Draw(g, id, card.Width / 2, iconY, Math.Max(1, P(2)));
        else
            PixelPaper.Glyph(g, PaperIcon.Sparkle, card.Width / 2 - 5 * px, tray.Y + P(9), px, PixelPaper.Outline);
        var labelY = card.Height - slot.Font.Height - P(3);
        TextRenderer.DrawText(g, slot.Text, slot.Font, new Rectangle(P(4), labelY, Math.Max(2, card.Width - P(8)), slot.Font.Height),
            PixelPaper.Ink, PixelPaper.OneLine | TextFormatFlags.HorizontalCenter);
        if (slot.Focused) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(card, -P(3), -P(3)), PixelPaper.Ink, fill);
    }

    private sealed class SlotButton(Action<Graphics> paint) : Button
    {
        protected override void OnPaint(PaintEventArgs pevent) => paint(pevent.Graphics);
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
    }

    private void Play()
    {
        frames.Stop(); animation.Reset();
        if (active && show.Enabled) { animation.Restart(); frames.Start(); }
        canvas.Invalidate();
    }

    private void DrawPreview(object? sender, PaintEventArgs e)
    {
        var selected = Selected;
        if (selected is not null && ItemCatalog.Find(collection(), selected) is null) selected = null;
        var scale = Math.Clamp(canvas.DeviceDpi / 96, 1, 3);
        var baseline = canvas.Height - PixelUi.Px(canvas, 12);
        var center = canvas.ClientSize.Width / 2;
        PixelPaper.Frame(e.Graphics, canvas.ClientRectangle, PixelPaper.Line, PixelUi.Px(canvas, 1));
        if (!hasCrow())
        {
            if (selected is not null) ItemCatalog.Shared.Draw(e.Graphics, selected, center, baseline - 17 * scale, 4 * scale);
            return;
        }
        var elapsed = animation.Elapsed.TotalSeconds;
        var (state, offset, since) = elapsed switch
        {
            < .9 when animation.IsRunning && selected is not null => ("walk", 86 + (int)(51 * elapsed / .9), 0d),
            < 1.5 when animation.IsRunning && selected is not null => ("look_around", 137, .9),
            < 2.1 when animation.IsRunning && selected is not null => ("pickup_item", 137, 1.5),
            < 3 when animation.IsRunning && selected is not null => ("carry_item", 137, 2.1),
            < 5 when animation.IsRunning && selected is not null => ("showoff", 137, 3d),
            _ => ("idle", 137, elapsed)
        };
        var clip = sprites.Definition("crow", state);
        using var ground = new SolidBrush(Color.FromArgb(187, 202, 169));
        e.Graphics.FillRectangle(ground, 10 * scale, baseline, Math.Max(1, canvas.Width - 20 * scale), scale);
        var x = center + (offset - 137) * scale;
        sprites.Draw(e.Graphics, clip, Sprites.Frame(clip, elapsed - since), scale, x, baseline, 1, time());
        if (selected is not null)
        {
            var carrying = state is "pickup_item" or "carry_item" or "showoff";
            ItemCatalog.Shared.Draw(e.Graphics, selected, carrying ? x + 25 * scale : Math.Min(center + 48 * scale, canvas.Width - 14 * scale),
                baseline - (carrying ? 35 * scale : 1), (carrying ? 2 : 3) * scale);
        }
    }

    private static Button AddButton(Control parent, string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false,
            Padding = new(4, 1, 4, 1), BackColor = PixelPaper.Sheet, ForeColor = PixelPaper.Ink };
        button.FlatAppearance.BorderColor = PixelPaper.Line;
        button.FlatAppearance.MouseOverBackColor = PixelPaper.Sage;
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
        return button;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) frames.Dispose();
        base.Dispose(disposing);
    }
}
