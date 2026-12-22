using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using Timer = System.Windows.Forms.Timer;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestPanels(string output, Action<bool, string> check)
    {
        var store = new SaveFile(Path.Combine(output, "ui-profile-" + Guid.NewGuid().ToString("N")));
        store.Write(SaveFile.Parse("""
            {"version":2,"settings":{"birds":[],"language":"en","volume":0.35,"muted":true,"collectionOrder":["ring"]},
             "collection":[{"kind":"ring","count":7,"discoveredAt":"2025-02-03T00:00:00.000Z"}],
             "bubbleGuide":{"crow":{"heard":[],"affection":true,"celebrated":true}}}
            """));
        using var context = new PreviewContext(store, output, []);
        try
        {
            context.ShowBirdhouse();
            context.birdhouse!.Opacity = 0;
            var view = context.houseView!;
            check(!context.TrayMenu().Any(x => x.Text?.StartsWith("Import", StringComparison.Ordinal) == true),
                "Tray no longer offers an old save import.");
            check(!view.CollectionShown && view.Selected is null && FindButton(view, "Add a bird ▾").Enabled,
                "An empty Birdhouse opens with a direct Add a bird button");
            FindItem(context.InviteChoices(context.InviteToHouse), context.SpeciesName("crow")).Run!();
            check(context.birds.Count == 1 && view.Selected?.Id == context.birds[0].Motion.Id &&
                view.Selected.Name == "Inky" && Descendants(view).Any(x => x.Visible && x.Text == view.Selected.Intro) &&
                Descendants(view).Any(x => x.Visible && x.Text == "Day 1 together"),
                "Inviting selects the new resident, shows its default name and displays the introduction");
            FindItem(FindItem(context.TrayMenu(), "Add a bird").Children!, context.SpeciesName("crow")).Run!();
            var first = context.birds[0];
            var second = context.birds[1];
            check(first.Motion.FallBounce == 1 && second.Motion.FallBounce == 1,
                "Desktop birds use maximum bounce when the profile has no saved value.");
            context.birdhouse.ClientSize = new Size(PixelUi.Px(context.birdhouse, 420), PixelUi.Px(context.birdhouse, 445));
            FindItem(context.BirdMenu(second), "Birdhouse…").Run!();
            check(view.Selected?.Id == second.Motion.Id && view.Selected.Name != context.ResidentName(first) &&
                Descendants(view).OfType<ComboBox>().Any(x => x.Visible && x.SelectedIndex == 1),
                "The narrow picker and the bird context shortcut select the exact resident");
            var walk = FindButton(view, "Walk");
            var manage = FindButton(view, "Manage ▾");
            check(walk.Visible && manage.Visible && walk.Parent!.ClientRectangle.Contains(walk.Bounds) &&
                manage.Parent!.ClientRectangle.Contains(manage.Bounds) && walk.Top < manage.Top &&
                walk.Parent.Parent is Panel { AutoScroll: true } scroll && scroll.AutoScrollMinSize.Height > scroll.ClientSize.Height &&
                !Descendants(view).Any(c => c.Text == "Remove this bird"), "Narrow Birdhouse keeps frequent actions visible and groups management.");
            Capture(context.birdhouse, "birdhouse-narrow.png");
            var actionScroll = (Panel)walk.Parent!.Parent!;
            actionScroll.ScrollControlIntoView(manage);
            Capture(context.birdhouse, "birdhouse-actions.png");
            var menu = context.BirdMenu(second);
            check(first.Motion.Species == second.Motion.Species &&
                menu[0].Heading && menu[0].Text == "Inky · 2" && menu[0].Run is null &&
                FindItem(menu, "Add a bird").Children?.Count == SaveFile.Species.Length &&
                FindItem(FindItem(menu, "Add a bird").Children!, context.SpeciesName("sparrow")).Enabled &&
                !menu.Any(x => x.Text is "More actions" or "Movement and perching") &&
                menu.Skip(1).Take(3).Select(x => x.Text).SequenceEqual(["Feed", "Pet", "Call"]) &&
                menu.Any(x => x.Text == "Walk" && x.Run is not null && x.Children is null),
                "Right-click identifies the exact resident and exposes actions at the top level.");
            InDialog(() => FindItem(ResidentActions.Management.Select(spec => context.ResidentChoice(second, spec)).ToArray(), "Rename…").Run!(), "Rename", dialog =>
            {
                var input = Descendants(dialog).OfType<TextBox>().Single();
                check(input.Text == "" && input.PlaceholderText == "Inky", "The rename dialog offers this bird’s localized default.");
                input.Text = "Moss";
                dialog.AcceptButton!.PerformClick();
            });
            check(context.ResidentName(first) == "Inky" && first.AccessibleName == "Inky" &&
                view.Selected?.Name == "Moss" && second.AccessibleName == "Moss" && context.BirdMenu(second)[0].Text == "Moss",
                "Renaming in Birdhouse updates only the targeted resident across the UI.");
            context.Rename(first, "  Pip  ");
            var savedBirds = store.Load()["profiles"]!.AsArray();
            check(SaveFile.Read(savedBirds[0], "id", "") == first.Motion.Id && SaveFile.Read(savedBirds[0], "nickname", "") == "Pip" &&
                SaveFile.Read(savedBirds[1], "id", "") == second.Motion.Id && SaveFile.Read(savedBirds[1], "nickname", "") == "Moss",
                "Both independent nicknames survive loading from disk with their own IDs.");
            context.Rename(second, "  ");
            check(context.BirdMenu(second)[0].Text == "Inky" && context.BirdMenu(first)[0].Text == "Pip" &&
                store.Load()["profiles"]![1]!["nickname"] is null, "Clearing a nickname restores the default for only that bird.");
            context.Rename(second, "Moss");
            check(menu.Any(x => x.Text == "Say hello" && x.Run is not null) && FindButton(view, "Say hello").Enabled &&
                !menu.Any(x => x.Text == "Chat with a nearby bird") && !Descendants(view).Any(x => x.Text == "Chat with a nearby bird"),
                "The bird menu and Birdhouse keep player greetings without an action for bird-to-bird chat.");
            var foodMenu = FindItem(menu, "Feed").Children!;
            check(foodMenu.Any(x => x.Text == "Drop fries") && foodMenu.Any(x => x.Text == "Pick up a fry"),
                "Both fry actions are accessible");
            FindItem(foodMenu, "Pick up a fry").Run!();
            check(context.lureWindow is { Visible: true } && context.items.Drops.Count == 0, "The feed menu spawns a small, separate fry window.");
            var fry = context.lureWindow!;
            var pixel = Math.Max(1, (int)Math.Round(3 * context.display.Dpi));
            var unit = Math.Max(1, (int)Math.Round(context.display.Dpi));
            var ink = new Point(fry.ClientSize.Width / 2 + 2 * pixel, fry.ClientSize.Height - 4 * unit - 8 * pixel + 1);
            // Try two rows away from pet windows at the taskbar, as a live desktop may contain always-on-top apps.
            var area = context.display.Area;
            nint opaqueHit = 0, clearHit = 0;
            foreach (var (x, y) in new[] { (.2f, .25f), (.5f, .25f), (.8f, .25f), (.2f, .55f), (.5f, .55f), (.8f, .55f) })
            {
                fry.Present(new(area.Left + area.Width * x, area.Top + area.Height * y), context.clock.Elapsed.TotalSeconds);
                DwmFlush();
                opaqueHit = WindowFromPoint(fry.PointToScreen(ink));
                clearHit = WindowFromPoint(fry.PointToScreen(new(1, 1)));
                if (opaqueHit == fry.Handle) break;
            }
            var coveredByLockScreen = new StringBuilder(128);
            GetClassNameW(opaqueHit, coveredByLockScreen, coveredByLockScreen.Capacity);
            if (opaqueHit == clearHit && coveredByLockScreen.ToString() == "LockScreenBackstopFrame")
                File.WriteAllText(Path.Combine(output, "ui-desktop-note.txt"),
                    "The desktop is locked. Skipped only the global WindowFromPoint check; direct mouse messages still test the isolated windows.");
            else
                check(opaqueHit == fry.Handle && clearHit != fry.Handle,
                    $"Native hit testing reaches the opaque fry and passes through transparent pixels (fry {fry.Handle:X}; ink {opaqueHit:X}; clear {clearHit:X}; hit class {coveredByLockScreen}).");
            SendMouse(fry, 0x201, 1, ink); // Target the test HWND without moving or pressing the physical mouse.
            check(context.items.Lure?.Held == true, "The fry window routes a left press to the game.");
            SendMouse(fry, 0x202, 0, fry.PointToClient(new(context.lureScreen.Left - 25, context.lureScreen.Top + 25)));
            check(context.items.Lure is null && context.items.Drops.Count == 0, "Mouse release outside the selected monitor cancels the lure.");
            context.RenderItems(context.clock.Elapsed.TotalSeconds);
            FindItem(foodMenu, "Pick up a fry").Run!();
            SendMouse(context.lureWindow!, 0x204, 2, ink);
            context.RenderItems(context.clock.Elapsed.TotalSeconds);
            check(context.lureWindow is null, "Cancellation disposes the fry window without creating food.");

            const string heardId = "crow/idle/5";
            var otherId = ItemCatalog.Shared.BubbleEntries("crow").Last(e => e.Hint == "pet").Id;
            var companyLine = ItemCatalog.Shared.ReplayLine("en", "crow", heardId)!;
            context.Speak(first.Motion, "idle", line: companyLine); first.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            second.Speak("Interrupted", 5, id: otherId); second.ClearSpeech(); second.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            check(context.bubbleProgress.Count("crow") == 1 && !context.bubbleProgress.Heard("crow", otherId),
                "A real presented bubble counts, while a cleared bubble from a second same-species resident doesn't.");
            second.Speak("Second", 5, id: otherId); second.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            second.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            FindButton(view, "Bubble guide").PerformClick();
            var guide = context.bubblePanel!;
            var lineList = Descendants(guide).OfType<ListBox>().Single();
            var total = ItemCatalog.Shared.BubbleEntries("crow").Count;
            check(guide.Visible && Descendants(guide).Any(c => c.Text.StartsWith("Heard 2 / ")) &&
                lineList.Items.Count == 2 && lineList.Items[0]!.ToString()!.StartsWith(ItemCatalog.Shared.ReplayLine("en", "crow", otherId)!.Text + ". New this session"),
                "The narrow guide defaults to heard lines and puts the newest unlock first.");
            first.ClearSpeech(); second.ClearSpeech();
            var filter = Descendants(guide).OfType<ComboBox>().Single(c => c.AccessibleName == "Dialogue visibility");
            filter.SelectedIndex = 1;
            ClickRow(lineList, 0);
            check(!first.Speaking && !second.Speaking, "Clicking an unheard row cannot replay a hidden line.");
            filter.SelectedIndex = 0;
            var replayText = ItemCatalog.Shared.ReplayLine("en", "crow", heardId)!.Text;
            var replayIndex = lineList.FindString($"{replayText}. New this session");
            check(replayIndex >= 0, "The current language appears on an earned replay row.");
            var historyBefore = context.dialogueHistory.GetValueOrDefault(second.Motion.Id)?.ToArray() ?? [];
            ClickRow(lineList, replayIndex);
            second.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            check(second.CurrentSpeech == replayText && !first.Speaking && context.bubbleProgress.Count("crow") == 2 &&
                (context.dialogueHistory.GetValueOrDefault(second.Motion.Id)?.ToArray() ?? []).SequenceEqual(historyBefore) &&
                context.bubbleProgress.Affection("crow"),
                "Clicking an unlocked row replays the exact line on the selected bird without collecting or changing dialogue history.");
            Capture(context.birdhouse, "bubble-guide.png");
            second.ClearSpeech();
            first.Motion.Start("sleep"); second.Motion.Start("sleep");
            ClickRow(lineList, replayIndex);
            check(Descendants(guide).Any(c => c.Text == "This bird is busy. Try again when it’s free.") && !first.Speaking && !second.Speaking,
                "Replay offers a hint instead of waking or interrupting residents.");
            first.Motion.Start("idle"); second.Motion.Start("idle");
            filter.SelectedIndex = 2;
            var unheardLine = ItemCatalog.Shared.BubbleEntries("crow").First(e => !context.bubbleProgress.Heard("crow", e.Id));
            var unheardText = ItemCatalog.Localize("en", unheardLine.Text);
            var longLine = ContextGreetings.NightmareLine("crow", "en");
            var longIndex = lineList.FindString(longLine);
            check(lineList.Items.Count > total && lineList.FindString(unheardText) >= 0 && longIndex >= 0 &&
                Descendants(guide).Any(c => c.Text.StartsWith($"Heard 2 / {total}")),
                "All lines includes unheard text and non-counting specials while progress uses the original total.");
            var windowCount = Application.OpenForms.Count;
            ClickRow(lineList, longIndex);
            check(Application.OpenForms.Count == windowCount && !Descendants(guide).OfType<TextBoxBase>().Any() &&
                Descendants(guide).Any(c => c.Text.Contains("or change greeting history")),
                "A single click previews on the desktop with no separate reader or inline preview pane.");
            Capture(context.birdhouse, "bubble-guide-all-lines.png");
            var specialSpeaker = context.birds.Single(b => b.Speaking);
            specialSpeaker.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            check(specialSpeaker.CurrentSpeech == longLine && context.bubbleProgress.Count("crow") == 2,
                "Previewing the long line displays its current species and preserves progress.");
            specialSpeaker.ClearSpeech();
            lineList.SelectedIndex = lineList.FindString(unheardText);
            var enter = Message.Create(lineList.Handle, 0x0100, (nint)Keys.Enter, 0);
            if (!lineList.PreProcessMessage(ref enter)) SendMessageW(lineList.Handle, 0x0100, (nint)Keys.Enter, 0);
            check(context.birds.Any(b => b.CurrentSpeech == unheardText), "Enter previews an unheard collectible.");
            var previewSpeaker = context.birds.Single(b => b.Speaking);
            previewSpeaker.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            previewSpeaker.ClearSpeech();
            check(!context.bubbleProgress.Heard("crow", unheardLine.Id) && context.bubbleProgress.Affection("crow") &&
                context.SaveCheckpoint() && !new BubbleProgress(store.Load()).Heard("crow", unheardLine.Id),
                "The preview does not count toward unlocks or affection, even after saving.");
            filter.SelectedIndex = 1;
            check(lineList.Items.Count == total - 2, "The filter hides heard lines.");
            var category = Descendants(guide).OfType<ComboBox>().Single(c => c.AccessibleName == "Dialogue category");
            category.SelectedItem = "Scritches";
            check(lineList.Items.Count > 0 && lineList.Items.Count < total - 2 &&
                lineList.Items.Cast<object>().All(x => x.ToString()!.StartsWith("Scritches.")),
                "Selecting Scritches narrows hints to pet interactions.");
            category.SelectedIndex = 0;
            FindItem(menu, "Remove this bird").Run!();
            check(context.birds.SequenceEqual([first]) && store.Load()["profiles"]!.AsArray().Single()!["id"]!.GetValue<string>() == first.Motion.Id,
                "One menu choice immediately removes the exact same-species resident.");
            var firstId = first.Motion.Id;
            context.ChangeSpecies(first, "dove");
            check(context.birds.Single().Motion.Id == firstId && context.birds[0].Motion.Species == "dove" &&
                context.ResidentName(context.birds[0]) == "Pip", "Switching species preserves the resident’s custom nickname.");
            context.Add("crow");
            check(context.ResidentName(context.birds[^1]) == "Inky", "A new bird does not inherit a removed bird’s nickname.");
            for (var i = context.birds.Count; i < 5; i++) context.Add("crow");
            check(FindButton(view, "Add a bird ▾").Enabled &&
                Descendants(view).Any(c => c.Text == "5 / 6 birds"), "The sixth spot is available in the Birdhouse.");
            FindItem(context.InviteChoices(context.InviteToHouse), context.SpeciesName("dove")).Run!();
            var sixth = context.birds[^1];
            context.Rename(sixth, "Six");
            var fullSave = store.Load();
            check(context.birds.Count == 6 && view.Selected?.Id == sixth.Motion.Id &&
                fullSave["profiles"]!.AsArray().Count == 6 &&
                SaveFile.Read(fullSave["profiles"]![5], "nickname", "") == "Six",
                "The invitation creates a sixth bird and keeps its own nickname on disk.");
            check(!FindItem(context.TrayMenu(), "Add a bird (6 / 6)").Enabled && !FindButton(view, "Add a bird ▾").Enabled &&
                Descendants(view).Any(c => c.Visible && c.Text == "6 / 6 birds"),
                "The narrow Birdhouse shows 6 / 6 and both invitation entry points are disabled.");
            context.InviteToHouse("dove");
            check(context.birds.Count == 6 && store.Load()["profiles"]!.AsArray().Count == 6,
                "Calling the invite action directly cannot add a seventh bird.");
            Capture(context.birdhouse, "birdhouse-full.png");
            context.Remove(sixth);
            check(FindItem(context.TrayMenu(), "Add a bird").Enabled && FindButton(view, "Add a bird ▾").Enabled,
                "Removing one bird makes the sixth space available again.");
            foreach (var bird in context.birds.ToArray()) context.Remove(bird);
            check(FindItem(context.TrayMenu(), "Add a bird").Enabled, "Tray invitation is available after removing the last bird");
            filter.SelectedIndex = 0;
            replayIndex = lineList.FindString($"{replayText}. New this session");
            check(replayIndex >= 0, "Clearing the filter restores the earned replay row.");
            // Mouse replay is covered above. Removing the last resident can change the
            // focused window, so check the missing-resident outcome without a synthetic click.
            check(context.ReplayBubble("crow", heardId) == "First bring a bird of this species to the desktop." &&
                context.birds.Count == 0,
                "Replay does not invite a missing species.");
            FindButton(view, "Field notes").PerformClick();
            check(view.CurrentPage == BirdhouseView.Page.Guide && Descendants(view).Any(c => c.Visible && c.Text == "Little blobs by your side.") &&
                !Descendants(view).Any(c => c.Text.Contains("Chat with a nearby bird", StringComparison.Ordinal)),
                "Field notes keep the original slogan and no longer advertise chat.");
            Capture(context.birdhouse, "birdhouse-field-notes.png");
            FindButton(view, "Open bubble guide").PerformClick();
            check(view.CurrentPage == BirdhouseView.Page.Bubbles, "The field notes have a direct link to the existing guide.");
            FindButton(view, "Crow’s collection").PerformClick();
            check(context.treasurePanel is { Visible: true } collection &&
                Descendants(collection).Any(x => x.Text.Contains("Historic finds: 7") && !x.Text.Contains("First found")) &&
                !FindButton(collection, "Show Crow again").Enabled, "Existing collection is readable in Birdhouse without a live crow");
            check(new BubbleProgress(store.Load()).Count("crow") == 2, "Removing all birds leaves shared bubble progress in the main save.");

            InDialog(() => context.ShowSettings(UpdateSection), "Birdblob settings", dialog =>
            {
                var controls = Descendants(dialog).Where(c => c.Visible).ToArray();
                check(controls.OfType<Button>().Any(x => x.Text == "Check for updates") == context.CanCheckPortableUpdates &&
                    controls.OfType<Button>().Any(x => x.Text == "Open release page") == (context.CanCheckPortableUpdates && !LocalReminderPreview.Enabled) &&
                    controls.OfType<CheckBox>().Any(x => x.Text == "Automatically check for updates" && x.Checked) == context.CanCheckPortableUpdates &&
                    !controls.Any(x => x.Text == "Update and restart"),
                    "Portable settings offer automatic and manual checks plus the release link only in supported builds.");
                Capture(dialog, "settings-portable-update.png");
                if (!context.CanCheckPortableUpdates) { dialog.CancelButton!.PerformClick(); return; }
                controls.OfType<CheckBox>().Single(x => x.Text == "Automatically check for updates").Checked = false;
                dialog.AcceptButton!.PerformClick();
            });
            if (context.CanCheckPortableUpdates)
            {
                check(!SaveFile.Read(store.Load()["settings"], AutoCheckKey, true), "Saving the portable toggle persists the opt-out.");
                InDialog(() => context.ShowSettings(UpdateSection), "Birdblob settings", dialog =>
                {
                    var automatic = Descendants(dialog).OfType<CheckBox>().Single(x => x.Text == "Automatically check for updates");
                    check(!automatic.Checked && FindButton(dialog, "Check for updates").Enabled, "Opting out leaves the manual check enabled.");
                    automatic.Checked = true;
                    dialog.AcceptButton!.PerformClick();
                });
            }
            var startupKey = $@"Software\Birdblob\StartupTest-{Guid.NewGuid():N}";
            var startupExe = Path.Combine(output, "startup-ui.exe");
            File.WriteAllText(startupExe, "");
            var startup = new WindowsStartup(startupKey, Path.Combine(output, "startup-ui-launcher"));
            var startupTarget = new WindowsStartup.Target(startupExe, Installed: false, WindowsStartup.Identify(startupExe));
            try
            {
                void SelectStartup(int option, bool save) =>
                    InDialog(() => context.ShowSettings(0, panel => context.BuildStartupControls(panel, startup, startupTarget)),
                        "Birdblob settings", dialog =>
                        {
                            var picker = Descendants(dialog).OfType<ComboBox>().Single(x => x.AccessibleName == "Start with Windows");
                            check(picker.Visible && picker.SelectedIndex == (startup.Read() is null ? 0 : 1),
                                "The startup picker shows the current selection.");
                            picker.SelectedIndex = option;
                            (save ? dialog.AcceptButton : dialog.CancelButton)!.PerformClick();
                        });
                SelectStartup(1, save: false);
                check(startup.Read() is null, "Cancel does not register startup.");
                SelectStartup(1, save: true);
                check(WindowsStartup.Same(startup.Read(), startupTarget), "Save settings registers this copy.");
                SelectStartup(0, save: true);
                check(startup.Read() is null, "Saving Off unregisters startup.");
            }
            finally { Microsoft.Win32.Registry.CurrentUser.DeleteSubKey(startupKey, throwOnMissingSubKey: false); }
            using (var updateDialog = new Form { Text = "Portable update test" })
            {
                var latest = new Version(0, 10, 1);
                var result = new PortableUpdates.Result(PortableUpdates.State.Current);
                var opens = new List<string>();
                var outstanding = new TaskCompletionSource<PortableUpdates.Result>();
                var token = CancellationToken.None;
                var hold = false;
                var authorize = false;
                var calls = 0;
                var downloads = 0;
                updateDialog.Controls.Add(context.BuildPortableUpdateControls(cancellation =>
                {
                    token = cancellation;
                    calls++;
                    return hold ? outstanding.Task : Task.FromResult(result);
                }, page => { opens.Add(page); return true; }, _ => authorize, (_, _, _) =>
                {
                    downloads++;
                    throw new InvalidDataException("QA package failure.");
                }));
                InDialog(() => updateDialog.ShowDialog(), updateDialog.Text, dialog =>
                {
                    var button = FindButton(dialog, "Check for updates");
                    check(calls == 0 && opens.Count == 0, "Opening portable update controls does not check or open the browser.");
                    button.PerformClick();
                    check(opens.Count == 0 && Descendants(dialog).Any(x => x.Text == "You’re up to date."),
                        "An up-to-date portable version does not open the browser.");
                    result = new(PortableUpdates.State.Unavailable);
                    button.PerformClick();
                    check(opens.Count == 0 && Descendants(dialog).Any(x => x.Text.StartsWith("Couldn’t check for updates")),
                        "A failed portable check shows its own status without opening the browser.");
                    FindButton(dialog, "Open release page").PerformClick();
                    check(opens.SequenceEqual([PortableUpdates.ReleasesPage]), "The fallback opens the public releases list on request.");
                    result = new(PortableUpdates.State.Available, new(latest, 200, new string('A', 64)));
                    button.PerformClick();
                    check(opens.Count == 1 && downloads == 0, "Finding a portable update neither opens a browser nor downloads.");
                    var notes = Descendants(dialog).OfType<TextBox>().Single(x => x.AccessibleName == "What's new");
                    check(!notes.Visible && Descendants(dialog).Any(x => x.Visible && x.Text.StartsWith("No release notes were provided.")),
                        "A legacy portable feed still offers the update and explains that it has no notes.");
                    result = new(PortableUpdates.State.Available, new(latest, 200, new string('A', 64), "新台词", "New bird lines.\nClearer drop preview."));
                    button.PerformClick();
                    check(notes.Visible && notes.ReadOnly && notes.ScrollBars == ScrollBars.Vertical &&
                        notes.Text == "New bird lines.\r\nClearer drop preview." && opens.Count == 1 && downloads == 0,
                        "Checking for updates immediately shows localized, scrollable notes without opening the browser or downloading.");
                    var install = FindButton(dialog, "Download and update");
                    install.PerformClick();
                    check(downloads == 0, "Declining the portable confirmation prevents downloading.");
                    authorize = true;
                    install.PerformClick();
                    check(downloads == 1 && install.Enabled && Descendants(dialog).Any(x => x.Text.Contains("version is unchanged")),
                        "Only confirming begins the download; failure keeps the update controls usable.");
                    FindButton(dialog, "Open release page").PerformClick();
                    check(opens.Count == 2 && opens[^1] == WindowsUpdates.ReleasePage(latest.ToString()),
                        "Opening the release page remains a separate choice.");
                    hold = true;
                    button.PerformClick();
                    check(!button.Enabled && !notes.Visible && calls == 5, "A pending portable check disables repeat clicks and hides stale notes.");
                    dialog.Close();
                });
                updateDialog.Dispose();
                outstanding.SetResult(result);
                Application.DoEvents();
                check(token.IsCancellationRequested && opens.Count == 2, "Closing portable settings cancels the check without opening a browser.");
            }
            if (context.CanCheckPortableUpdates)
            {
                var version = context.portableResult!.Value.Update!.Version.ToString();
                context.UpdateNoticeResult(automatic: true, portable: true, version, context.updateNoticeGeneration);
                var notice = context.updateNoticeWindow!;
                InDialog(() => FindButton(notice, "View update").PerformClick(), "Birdblob settings", dialog =>
                {
                    var all = Descendants(dialog).ToArray();
                    var expected = LocalReminderPreview.Enabled
                        ? $"The local feed offers simulated version {version}." : $"Version {version} is available.";
                    dialog.ClientSize = new Size(PixelUi.Px(dialog, 420), PixelUi.Px(dialog, 310));
                    var notes = all.OfType<TextBox>().Single(x => x.AccessibleName == "What's new");
                    check(context.updateNoticeWindow is null && notes.Visible && notes.Text.StartsWith("New bird lines.") &&
                        notes.Width >= PixelUi.Px(notes, 140) && notes.Right <= notes.Parent!.ClientSize.Width &&
                        all.OfType<Button>().Any(x => x.Visible && x.Text == "Download and update") != LocalReminderPreview.Enabled &&
                        all.Any(x => x.Text == expected) && !context.portableDownloading,
                        "Viewing the reminder opens the discovered release and its notes even in a narrow settings window, without downloading.");
                    dialog.CancelButton!.PerformClick();
                });
            }

            var house = context.birdhouse!;
            house.Close();
            check(!house.IsDisposed && !house.Visible && context.treasurePanel?.Visible == false,
                "Closing the Birdhouse hides the window and suspends its panels.");
            context.ShowBirdhouse();
            check(ReferenceEquals(context.birdhouse, house) && house.Visible && view.CurrentPage == BirdhouseView.Page.Residents,
                "Reopening reuses the window and shows the resident page.");
            context.OpenBirdhouse(bubbles: true);
            check(ReferenceEquals(context.bubblePanel, guide) && lineList.FindString(replayText) >= 0,
                "The reused guide restores unlocked replay rows.");

            InDialog(context.ShowSettings, "Birdblob settings", dialog =>
            {
                Descendants(dialog).OfType<CheckBox>().Single(x => x.Text == "Show speech bubbles").Checked = false;
                Descendants(dialog).OfType<SettingsDeck>().Single().OpenSection(4);
                var before = File.ReadAllText(store.Pathname);
                InDialog(() => FindButton(dialog, "Reset progress…").PerformClick(), "Reset progress", confirmation =>
                {
                    check(confirmation.AcceptButton == confirmation.CancelButton && Descendants(confirmation).Any(x => x.Text.Contains("greeting history")),
                        "Reset warns what will be cleared and defaults to Cancel.");
                    confirmation.CancelButton!.PerformClick();
                });
                check(File.ReadAllText(store.Pathname) == before && !File.Exists(store.Pathname + ".previous") &&
                    !Descendants(dialog).Any(x => x.Text == "Save progress"), "Cancelling reset preserves the save and there is no manual save command.");
                dialog.CancelButton!.PerformClick();
            });
            check(SaveFile.Read(store.Load()["settings"], "bubbles", true), "Cancel leaves the bubble setting unchanged");
            InDialog(context.ShowSettings, "Birdblob settings", dialog =>
            {
                Descendants(dialog).OfType<CheckBox>().Single(x => x.Text == "Show speech bubbles").Checked = false;
                Descendants(dialog).OfType<SettingsDeck>().Single().OpenSection(2);
                var options = Descendants(dialog).OfType<CheckBox>().ToArray();
                var solar = options.Single(x => x.Text == "Chinese solar terms");
                var mainland = options.Single(x => x.Text == "Mainland Chinese holidays");
                var western = options.Single(x => x.Text == "Western holidays");
                check(!solar.Visible && !mainland.Visible && western.Visible && !western.Checked &&
                    options.All(x => x.Text != "Late-night company"), "English settings offer Western holidays and no late-night switch.");
                var frequencies = Descendants(dialog).OfType<ComboBox>().ToArray();
                var locale = frequencies.Single(x => x.Items.Contains("简体中文"));
                locale.SelectedIndex = 0;
                check(solar.Visible && mainland.Visible && western.Visible && !solar.Checked && !mainland.Checked,
                    "Chinese settings show three independent opt-in checkboxes.");
                solar.Checked = western.Checked = true;
                locale.SelectedIndex = 1;
                check(!solar.Visible && solar.Checked && western.Checked, "Switching back to English retains checked Chinese preferences.");
                var food = frequencies.Single(x => x.AccessibleName == "Automatic food");
                var shiny = frequencies.Single(x => x.AccessibleName == "Automatic shinies");
                check(food.SelectedIndex == 0 && shiny.SelectedIndex == 2, "Frequency controls show the defaults for an existing save.");
                food.SelectedIndex = 3;
                shiny.SelectedIndex = 0;
                Descendants(dialog).OfType<SettingsDeck>().Single().OpenSection(3);
                var avoidPointer = options.Single(x => x.Text == "Birds give the pointer space");
                var avoidCaret = options.Single(x => x.Text == "Birds give the text cursor space");
                check(avoidPointer.Visible && avoidCaret.Visible && !avoidPointer.Checked && !avoidCaret.Checked,
                    "Pointer and text cursor avoidance are independent opt-ins for existing profiles.");
                avoidCaret.Checked = true;
                check(!avoidPointer.Checked, "Enabling text cursor avoidance does not enable mouse avoidance.");
                dialog.AcceptButton!.PerformClick();
            });
            check(ContextGreetings.ReadCategories(store.Load()["settings"]!.AsObject()) ==
                (CalendarGreetingCategories.SolarTerms | CalendarGreetingCategories.WesternHolidays),
                "The two chosen greeting categories persist when the dialog is saved in English.");
            InDialog(() => context.ShowSettings(3), "Birdblob settings", dialog =>
            {
                dialog.ClientSize = new Size(PixelUi.Px(dialog, 420), PixelUi.Px(dialog, 430));
                var canvas = Descendants(dialog).OfType<FallPreviewCanvas>().Single();
                var page = (Panel)canvas.Parent!.Parent!.Parent!;
                var runDrop = FindButton(dialog, "Try drop");
                var defaults = FindButton(dialog, "Defaults");
                var bounce = (PercentSlider)Descendants(page).OfType<TrackBar>().Single(control => control.AccessibleName == "Fall bounce").Parent!;
                check(bounce.Value == 100, "The settings slider defaults to 100% bounce.");
                var hint = Descendants(page).OfType<Label>().Single(label => label.Text.Contains("Roaming range > Bottom only", StringComparison.Ordinal));
                page.ScrollControlIntoView(hint);
                check(hint.Visible && hint.Right <= hint.Parent!.ClientSize.Width &&
                    bounce.PointToScreen(new(0, bounce.Height)).Y <= hint.PointToScreen(Point.Empty).Y &&
                    hint.PointToScreen(new(0, hint.Height)).Y <= runDrop.PointToScreen(Point.Empty).Y,
                    "The bounce hint fits between the slider and the drop preview on a narrow settings page.");
                page.ScrollControlIntoView(canvas);
                check(canvas.Visible && canvas.Width >= PixelUi.Px(canvas, 200) && canvas.Height >= PixelUi.Px(canvas, 200) &&
                    canvas.Right <= canvas.Parent.ClientSize.Width &&
                    runDrop.PointToScreen(new(0, runDrop.Height)).Y <= canvas.PointToScreen(Point.Empty).Y,
                    $"The enlarged canvas fits the narrow settings page beneath its controls ({canvas.Bounds}, dpi={canvas.DeviceDpi}, page={page.ClientSize}, parent={canvas.Parent.ClientSize}).");
                foreach (var value in new[] { 0, 15, 100 })
                {
                    bounce.Value = value;
                    runDrop.PerformClick();
                    using var started = Frame(canvas);
                    Pump(210);
                    using var falling = Frame(canvas);
                    check(CountChanged(started, falling) > 100, $"The real settings canvas animates at {value}% bounce.");
                    if (value == 100) Pump(1150);
                    else Pump(650);
                    using var landed = Frame(canvas);
                    landed.Save(Path.Combine(output, $"fall-preview-{value}.png"));
                }
                bounce.Value = 24;
                defaults.PerformClick();
                check(bounce.Value == 100, "Reset restores 100% bounce.");
                runDrop.PerformClick();
                check(canvas.Animation.Enabled, "Starting a new drop runs the preview timer.");
                var deck = Descendants(dialog).OfType<SettingsDeck>().Single();
                deck.OpenSection(4);
                check(!canvas.Animation.Enabled, "Switching sections stops the old timer.");
                deck.OpenSection(3);
                check(!canvas.Animation.Enabled, "Returning to the drop page does not restart the old animation.");
                bounce.Value = 24;
                dialog.AcceptButton!.PerformClick();
            });
            var savedPreferences = store.Load()["settings"]!.AsObject();
            check(SaveFile.Read(savedPreferences, "fallBounce", 0d) == .24 && context.motions.All(motion => motion.FallBounce == .24),
                "A saved bounce preference overrides the new default for desktop birds.");
            check(!SaveFile.Read(savedPreferences, "bubbles", true) && AmbientDrops.Read(savedPreferences, false) == DropFrequency.Frequent &&
                AmbientDrops.Read(savedPreferences, true) == DropFrequency.Off && !SaveFile.Read(savedPreferences, AvoidPointerKey, false) &&
                SaveFile.Read(savedPreferences, AvoidCaretKey, false),
                "Settings retain the independent frequencies and save text cursor avoidance separately from mouse avoidance.");
            check(context.ReplayBubble("crow", heardId) == "Turn on speech bubbles in Settings.", "Replay respects the saved bubbles setting.");

            var retained = context.data;
            using (var locked = File.Open(store.Pathname, FileMode.Open, FileAccess.Read, FileShare.Read))
                check(!context.ResetProgress(report: false) && ReferenceEquals(retained, context.data) && context.Collection.Count == 1,
                    "A failed replacement leaves memory and the original save intact.");
            InDialog(context.ShowSettings, "Birdblob settings", dialog =>
            {
                Descendants(dialog).OfType<SettingsDeck>().Single().OpenSection(4);
                InDialog(() => FindButton(dialog, "Reset progress…").PerformClick(), "Reset progress",
                    confirmation => FindButton(confirmation, "Clear and start over").PerformClick());
            });
            var fresh = store.Load();
            check(context.motions.Select(b => b.Species).SequenceEqual(["crow", "heron"]) && context.motions.All(AwaitsFirstMeeting) &&
                fresh["collection"]!.AsArray().Count == 0 && fresh["bubbleGuide"] is null && !context.bubbleProgress.Affection("crow") &&
                context.motions.All(b => b.Profile["nickname"] is null) && fresh["settings"]!["collectionOrder"] is null && !File.Exists(store.Pathname + ".previous"),
                "Confirmed reset restores the two introductory residents and wipes progress without creating a copy.");
            check(SaveFile.Read(fresh["settings"], "language", "") == "en" && SaveFile.Read(fresh["settings"], "volume", 0d) == .35 &&
                !SaveFile.Read(fresh["settings"], "bubbles", true), "Reset retains the saved language, volume and display preferences.");
        }
        finally { context.ExitThread(); }

        static MenuChoice FindItem(IReadOnlyList<MenuChoice> entries, string name) => entries.Single(x => x.Text == name);
        static Button FindButton(Control root, string label) => Descendants(root).OfType<Button>().First(b => b.Text == label || b.AccessibleName == label);
        static IEnumerable<Control> Descendants(Control parent) =>
            parent.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Descendants(x)));
        static Bitmap Frame(Control control)
        {
            var image = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(image, new(Point.Empty, image.Size));
            return image;
        }
        static int CountChanged(Bitmap first, Bitmap second)
        {
            var count = 0;
            for (var y = 0; y < first.Height; y += 2)
            for (var x = 0; x < first.Width; x += 2)
                if (first.GetPixel(x, y) != second.GetPixel(x, y)) count++;
            return count;
        }
        static void Pump(int milliseconds)
        {
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            while (elapsed.ElapsedMilliseconds < milliseconds) { Application.DoEvents(); Thread.Sleep(8); }
        }
        static void ClickRow(ListBox list, int index)
        {
            list.TopIndex = index;
            var row = list.GetItemRectangle(index);
            var at = new Point(row.Left + 10, row.Top + 8);
            if (!list.ClientRectangle.Contains(at) || list.IndexFromPoint(at) != index)
                throw new InvalidOperationException($"Guide row {index} is outside its click target: {row} in {list.ClientRectangle} from item {list.TopIndex}.");
            SendMouse(list, 0x201, 1, at);
            SendMouse(list, 0x202, 0, at);
        }
        void Capture(Form form, string name)
        {
            using var frame = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
            form.Controls[0].DrawToBitmap(frame, new Rectangle(Point.Empty, frame.Size));
            frame.Save(Path.Combine(output, name));
        }
        static void InDialog(Action open, string name, Action<Form> use)
        {
            using var timer = new Timer { Interval = 35 };
            Exception? error = null;
            var found = false;
            timer.Tick += (_, _) =>
            {
                if (Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Text == name && f.Visible) is not { } dialog) return;
                timer.Stop();
                dialog.Opacity = 0;
                try { found = true; use(dialog); }
                catch (Exception exception) { error = exception; dialog.Close(); }
            };
            timer.Start();
            open();
            if (error is not null) throw new InvalidOperationException($"Could not exercise {name}.", error);
            if (!found) throw new InvalidOperationException($"Did not open {name}.");
        }
    }

    private static void SendMouse(Control control, uint message, nint button, Point client) =>
        SendMessageW(control.Handle, message, button, (nint)(unchecked((ushort)client.X) | (unchecked((ushort)client.Y) << 16)));

    [DllImport("user32.dll")] private static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern nint SendMessageW(nint window, uint message, nint wParam, nint lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(nint window, StringBuilder text, int capacity);
    [DllImport("dwmapi.dll")] private static extern int DwmFlush();
}
