using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private Form? birdhouse;
    private BirdhouseView? houseView;
    private TreasurePanel? treasurePanel;
    private BubbleGuidePanel? bubblePanel;
    private OutfitPanel? outfitPanel;

    private bool LargeUi => SaveFile.Read(Settings, "uiSize", "standard") == "large";

    private void ShowBirdhouse() => OpenBirdhouse();

    private void OpenBirdhouse(bool collection = false, string? birdId = null, bool bubbles = false)
    {
        var requestedPage = collection ? BirdhouseView.Page.Collection : bubbles ? BirdhouseView.Page.Bubbles : BirdhouseView.Page.Residents;
        if (measurementMode && !measurePanelCycling && measurementPanel != (collection ? "collection" : bubbles ? "bubble-guide" : "birdhouse")) return;
        if (birdhouse is { } open && houseView is { } existing)
        {
            if (!open.Visible)
            {
                if (measurementMode) ShowMeasurementForm(open, reopening: true); else open.Show();
                RefreshBirdhouse(birdId);
                if (existing.CurrentPage == requestedPage) ChangeHousePage();
                else existing.ShowPage(requestedPage);
                return;
            }
            if (collection || bubbles || birdId is not null) existing.ShowPage(requestedPage);
            if (birdId is not null) existing.SelectBird(birdId);
            if (open.WindowState == FormWindowState.Minimized) open.WindowState = FormWindowState.Normal;
            open.Activate();
            return;
        }

        var size = narrowVisual ? new Size(420, 465) : new Size(725, 485);
        var panel = PixelUi.Window(T("Birdblob 鸟舍", "Birdblob 鳥舍", "Birdblob birdhouse"), size, display, LargeUi, new(390, 350));
        panel.Icon = icon;
        panel.KeyPreview = true;
        panel.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Escape) return;
            e.Handled = true; e.SuppressKeyPress = true; panel.Close();
        };
        birdhouse = panel;
        var view = houseView = new BirdhouseView(T, LargeUi, (g, species, x, y, scale) =>
            sprites.Draw(g, sprites.Definition(species, "idle"), 0, scale, x, y, 1, clock.Elapsed.TotalSeconds));
        panel.Controls.Add(view);
        view.AddRequested += button => ShowHouseMenu(button, InviteChoices(InviteToHouse));
        view.FlockRequested += button => ShowHouseMenu(button, FlockActions());
        view.ManageRequested += button =>
        {
            if (view.Selected is { } selected && birds.Find(b => b.Motion.Id == selected.Id) is { } bird)
                ShowHouseMenu(button, ResidentActions.Management.Select(spec => ResidentChoice(bird, spec)).ToArray(), bird);
        };
        view.RecallRequested += RecallAll;
        view.SelectionChanged += RefreshGiftButtons;
        view.SelectionChanged += RefreshOutfitPage;
        view.PageChanged += ChangeHousePage;
        view.ActionRequested += UseResidentAction;
        panel.FormClosing += (_, e) =>
        {
            if (exiting || e.CloseReason != CloseReason.UserClosing) return;
            e.Cancel = true;
            desktopMenu.Close();
            treasurePanel?.SetActive(false);
            panel.Hide();
            if (ReferenceEquals(measurementForm, panel)) measurementForm = null;
        };
        panel.FormClosed += (_, _) =>
        {
            desktopMenu.Close();
            ForgetBirdhouse();
        };
        RefreshBirdhouse(birdId);
        view.ShowPage(requestedPage);
        if (measurementMode) ShowMeasurementForm(panel); else panel.Show();
        RefreshGiftButtons();
    }

    private void DiscardBirdhouse()
    {
        if (birdhouse is not { } panel) return;
        desktopMenu.Close();
        if (ReferenceEquals(measurementForm, panel)) measurementForm = null;
        ForgetBirdhouse();
        panel.Dispose();
    }

    private void ForgetBirdhouse() => (birdhouse, houseView, treasurePanel, bubblePanel, outfitPanel) = (null, null, null, null, null);

    private void ChangeHousePage()
    {
        if (houseView is not { } view) return;
        if (view.CollectionShown)
        {
            if (treasurePanel is null)
            {
                treasurePanel = new TreasurePanel(T, () => Collection,
                    ItemCatalog.Shared.CleanOrder(Settings["collectionOrder"]), SaveCollectionOrder,
                    () => motions.Any(b => b.Species == "crow"), sprites, () => clock.Elapsed.TotalSeconds, RecallTreasureDiscovery);
                view.AttachPage(BirdhouseView.Page.Collection, treasurePanel);
            }
            treasurePanel.RefreshShelf();
        }
        if (view.CurrentPage == BirdhouseView.Page.Bubbles)
        {
            if (bubblePanel is null)
            {
                bubblePanel = new BubbleGuidePanel(T, Language, SpeciesName, () => bubbleProgress,
                    id => ContextGreetings.Heard(data, id), ReplayBubble, view.Selected?.Species, () => recentUnlocks, GuideExtras);
                view.AttachPage(BirdhouseView.Page.Bubbles, bubblePanel);
            }
            else bubblePanel.RefreshProgress();
        }
        if (view.CurrentPage == BirdhouseView.Page.Guide && !view.HasGuide)
            view.AttachPage(BirdhouseView.Page.Guide, BuildFieldNotes(view));
        if (view.CurrentPage == BirdhouseView.Page.Outfits)
        {
            if (outfitPanel is null)
            {
                outfitPanel = new OutfitPanel(T, view.SelectBird, SetChristmasHat,
                    wear => ChangeOutfits(birds, SaveFile.Species, wear), DrawOutfitPortrait);
                view.AttachPage(BirdhouseView.Page.Outfits, outfitPanel);
            }
            RefreshOutfitPage();
        }
        treasurePanel?.SetActive(view.CollectionShown);
        RefreshGiftButtons();
    }

    private void RefreshOutfitPage()
    {
        if (houseView is not { } view || outfitPanel is not { } panel) return;
        var entries = view.Flock.Select(bird =>
            new OutfitPanel.Entry(bird.Id, bird.Species, bird.ToString(), bird.ChristmasHat)).ToList();
        foreach (var species in SaveFile.Species.Where(species => !view.Flock.Any(bird => bird.Species == species)))
        {
            var name = SpeciesName(species);
            entries.Add(new(null, species, T($"{name} · 尚未邀请", $"{name} · 尚未邀請", $"{name} · Not invited"),
                BirdOutfits.HatForInvite(data, species)));
        }
        panel.RefreshChoices(entries, view.Selected?.Id);
    }

    private void DrawOutfitPortrait(Graphics graphics, OutfitPanel.Entry bird, int x, int y, int scale)
    {
        var idle = sprites.Definition(bird.Species, "idle");
        var now = clock.Elapsed.TotalSeconds;
        sprites.Draw(graphics, idle, 0, scale, x, y, 1, now);
        if (bird.ChristmasHat) sprites.DrawChristmasHat(graphics, bird.Species, idle, 0, scale, x, y, 1, now);
    }

    private void SetChristmasHat(OutfitPanel.Entry entry, bool wear)
    {
        if (entry.ResidentId is null) ChangeOutfits([], [entry.Species], wear);
        else if (birds.Find(b => b.Motion.Id == entry.ResidentId) is { } bird) ChangeOutfits([bird], [], wear);
    }

    private void ChangeOutfits(IReadOnlyList<BirdSpriteWindow> residents, IReadOnlyList<string> species, bool wear)
    {
        var changed = residents.Where(bird => BirdOutfits.WearsHat(bird.Motion.Profile) != wear)
            .Select(bird => birds.IndexOf(bird)).ToArray();
        var presets = species.Where(kind => BirdOutfits.HatForInvite(data, kind) != wear).ToArray();
        if (changed.Length == 0 && presets.Length == 0) return;

        // Save all choices together before changing the previews or the live birds.
        var snapshot = (JsonObject)data.DeepClone();
        Apply(snapshot);
        if (!Save(snapshot: snapshot)) return;
        Apply(data);
        if (changed.Length > 0) RenderFlock(clock.Elapsed.TotalSeconds);
        RefreshBirdhouse();

        void Apply(JsonObject save)
        {
            foreach (var index in changed) BirdOutfits.SetHat(save["profiles"]![index]!.AsObject(), wear);
            foreach (var kind in presets) BirdOutfits.SetInviteHat(save, kind, wear);
        }
    }

    private void RecallTreasureDiscovery()
    {
        if (birds.Find(b => b.Motion.Species == "crow") is not { } crow) return;
        ShowBirds();
        Interrupt(crow);
        Speak(crow.Motion, "acquired");
    }

    private void RefreshBirdhouse(string? preferredId = null)
    {
        if (houseView is not { IsDisposed: false } view) return;
        var today = lastHouseDay = Today();
        view.UpdateFlock(birds.Select(bird =>
        {
            var species = bird.Motion.Species;
            var character = ItemCatalog.Shared.Characters[species];
            var (role, intro) = (character.Role, character.Intro);
            return new BirdhouseView.Resident(bird.Motion.Id, species, ResidentName(bird), SpeciesName(species),
                T(role[0], role[1], role[2]), T(intro[0], intro[1], intro[2]), bubbleProgress.Affection(species),
                CompanionCalendar.Day(bird.Motion.Profile, today), BirdOutfits.WearsHat(bird.Motion.Profile));
        }).ToArray(), preferredId);
        treasurePanel?.RefreshShelf();
    }

    private string ResidentName(BirdSpriteWindow bird)
    {
        var name = BirdName(bird.Motion);
        var sameName = birds.Where(b => b.Motion.Species == bird.Motion.Species && BirdName(b.Motion) == name).ToList();
        return sameName.Count > 1 ? $"{name} · {sameName.IndexOf(bird) + 1}" : name;
    }

    private void InviteToHouse(string species)
    {
        var before = birds.Count;
        Add(species);
        if (birds.Count <= before || houseView is not { } view) return;
        view.ShowPage(BirdhouseView.Page.Residents);
        view.SelectBird(birds[^1].Motion.Id);
    }

    private void RecallAll()
    {
        ShowBirds();
        foreach (var bird in birds) Recall(bird, persist: false);
        Save();
    }

    private void UseResidentAction(BirdhouseView.Resident selected, ResidentActionSpec action, Button button)
    {
        if (birds.Find(b => b.Motion.Id == selected.Id) is not { } bird) return;
        var choice = ResidentChoice(bird, action);
        if (choice.Children is { } children) ShowHouseMenu(button, children, bird);
        else if (choice.Enabled) choice.Run?.Invoke();
    }

    private void AcceptGift(BirdSpriteWindow bird)
    {
        if (items.Gifts.FirstOrDefault(g => g.Owner.Id == bird.Motion.Id) is { } pending)
            items.ReceiveGift(pending.Id);
        RenderItems(clock.Elapsed.TotalSeconds);
    }

    private string? ReplayBubble(string species, string id, bool preview = false)
    {
        var seasonal = species == ContextGreetings.GuideKey;
        var extra = preview && !seasonal && id.StartsWith("special/", StringComparison.Ordinal)
            ? GuideExtras(species).FirstOrDefault(e => e.Id == id) : null;
        var message = extra?.Text ?? (seasonal
            ? preview || ContextGreetings.Heard(data, id) ? ContextGreetings.Guide(Language).FirstOrDefault(e => e.Id == id)?.Line(Language) : null
            : preview || bubbleProgress.Heard(species, id) ? ItemCatalog.Shared.ReplayLine(Language, species, id)?.Text : null);
        if (message is null) return null;
        if (!SaveFile.Read(Settings, "bubbles", true))
            return T("先在设置里打开气泡。", "先在設定裡開啟氣泡。", "Turn on speech bubbles in Settings.");
        var shared = seasonal || extra?.Shared == true;
        var residents = birds.Where(b => b.Visible && (shared || b.Motion.Species == species)).ToArray();
        if (residents.Length == 0)
            return shared ? T("先请一只小鸟到桌面。", "First bring a bird to the desktop.")
                : T("先把这个鸟种请到桌面。", "先把這個鳥種請到桌面。", "First bring a bird of this species to the desktop.");
        var selectedId = houseView?.Selected?.Id;
        foreach (var bird in residents.OrderByDescending(b => b.Motion.Id == selectedId))
        {
            if (!CanSpeakOnDesktop(bird, "replay")) continue;
            // Rendering a guide audition never emits a presentation ID or earns progress.
            if (bird.Speak(message, extra?.Duration ?? (seasonal ? SeasonalSpeechSeconds(message) : SpeechSeconds(message)), channel: "replay",
                wrapped: seasonal || preview || extra?.Duration is not null)) return null;
        }
        return T("小鸟正忙，等它有空再试。", "小鳥正忙，等牠有空再試。", "This bird is busy. Try again when it’s free.");
    }

    private void RefreshGiftButtons()
    {
        if (birdhouse is not { Visible: true } || houseView is not { CurrentPage: BirdhouseView.Page.Residents } view) return;
        view.ShowGift(view.Selected is { } selected && items.Gifts.Any(g => g.Owner.Id == selected.Id));
    }

    private void RenameBirdDialog(BirdSpriteWindow bird)
    {
        using var dialog = CreatePanel(T("改昵称", "改暱稱", "Rename"), new(430, 205));
        dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
        dialog.StartPosition = FormStartPosition.CenterParent;
        var body = new TableLayoutPanel { ColumnCount = 1, Padding = new(14), Dock = DockStyle.Fill };
        PixelUi.Stack(body, PixelUi.TextLine(T("只修改这只小鸟的昵称。留空恢复默认名。", "只修改這隻小鳥的暱稱。留空恢復預設名稱。",
            "This changes only this bird’s nickname. Leave it blank to use the default.")));
        var name = new TextBox { MaxLength = SaveFile.NicknameMaxLength, Text = SaveFile.Read(bird.Motion.Profile, "nickname", ""),
            PlaceholderText = DefaultBirdName(bird.Motion.Species),
            AccessibleName = T("昵称", "暱稱", "Nickname") };
        PixelUi.Stack(body, name);
        var actions = Row();
        dialog.AcceptButton = Button(actions, T("保存", "儲存", "Save"), () => dialog.DialogResult = DialogResult.OK);
        dialog.CancelButton = Button(actions, T("取消", "取消", "Cancel"), () => dialog.DialogResult = DialogResult.Cancel);
        PixelUi.Stack(body, actions);
        dialog.Controls.Add(body);
        PixelUi.Style(dialog);
        dialog.Shown += (_, _) => name.Focus();
        if (dialog.ShowDialog(birdhouse) == DialogResult.OK) Rename(bird, name.Text);
    }
}
