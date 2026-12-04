using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal static class ItemTests
{
    private sealed class Fixed(double value) : Random { public override double NextDouble() => value; }
    private static readonly DisplayTarget Display = new("test", new(0, 0, 1200, 700), 1);
    private const double Step = 1d / 30;

    private sealed class Scene(string[] species, float[] x, double draw = .8)
    {
        public JsonArray Collection { get; } = [];
        public BirdMotion[] Birds { get; } = species.Select((s, i) =>
            new BirdMotion(new() { ["id"] = i.ToString(), ["species"] = s, ["roaming"] = "nearby" },
                Display, 3, new(x[i] / Display.Area.Width, 1), new Fixed(.8))).ToArray();
        public BirdItems Items { get; private set; } = null!;
        public double Time { get; private set; }
        public Scene Init() { Items = new(new Fixed(draw), () => Collection); return this; }
        public void Advance(double seconds, bool auto = false, Action? observe = null,
            DropFrequency food = DropFrequency.Off, DropFrequency shiny = DropFrequency.Off)
        {
            for (var i = 0; i < (int)Math.Round(seconds / Step); i++)
            {
                Time += Step;
                foreach (var bird in Birds) bird.Tick(Step, autonomous: false);
                Items.Advance(Time, Step, Birds, food, auto ? DropFrequency.Normal : shiny);
                observe?.Invoke();
            }
        }
    }

    public static void Run(Action<bool, string> check, Sprites sprites)
    {
        var catalog = ItemCatalog.Shared;
        var meal = new Scene(["heron", "dove", "crow"], [520, 530, 540]).Init();
        check(meal.Items.SpawnNear(meal.Birds[1], "fish", meal.Birds, 0) is null, "Dove cannot spawn fish");
        var fish = meal.Items.SpawnNear(meal.Birds[0], "fish", meal.Birds, 0)!;
        check(fish.Handler == meal.Birds[0], "Compatible selected bird claims food first");
        var fed = new List<string>();
        meal.Items.Dialogue += (b, key, _, _, _) => { if (key.StartsWith("food")) fed.Add(b.Species); };
        meal.Advance(5);
        check(meal.Items.Drops.Count == 0 && fed.SequenceEqual(new[] { "heron" }) && meal.Collection.Count == 0,
            "Fish is eaten exactly once without touching collection");
        var grain = meal.Items.SpawnNear(meal.Birds[1], "grain", meal.Birds, meal.Time)!;
        check(grain.Handler == meal.Birds[1], "The dove can claim grain when other nearby birds cannot eat it");

        var tasting = new Scene(["sparrow", "crow"], [520, 540]).Init();
        var snackReplies = 0;
        tasting.Items.Dialogue += (bird, key, _, _, _) => { if (bird.Species == "sparrow" && key == "food") snackReplies++; };
        string[] sparrowSnacks = ["grain", "berry", "bug", "oat-flakes", "sunflower-kernels"];
        foreach (var kind in sparrowSnacks)
        {
            check(tasting.Items.SpawnNear(tasting.Birds[0], kind, tasting.Birds, tasting.Time)?.Handler == tasting.Birds[0],
                $"Sparrow can claim its own serving of {kind}.");
            tasting.Advance(5);
        }
        check(snackReplies == sparrowSnacks.Length && tasting.Items.Drops.Count == 0 &&
            tasting.Items.SpawnNear(tasting.Birds[0], "fries", tasting.Birds, tasting.Time) is null &&
            tasting.Items.SpawnNear(tasting.Birds[1], "sunflower-kernels", tasting.Birds, tasting.Time) is null,
            "Sparrow finishes all five snacks, and food compatibility remains specific to each bird.");

        foreach (var test in new[] { (Gull: 430f, Crow: 525f, Winner: "crow"), (Gull: 500f, Crow: 500f, Winner: "gull") })
        {
            var race = new Scene(["gull", "crow", "gull"], [test.Gull, test.Crow, 655]).Init();
            var fries = race.Items.Add("fries", new(test.Gull == test.Crow ? 500 : 510, 685), false)!;
            var phases = new HashSet<string>();
            var heard = new List<(string Species, string Key)>();
            race.Items.Dialogue += (b, key, _, _, _) => heard.Add((b.Species, key));
            race.Advance(.04);
            check(fries.Contest?.Runners.Length == 2 && race.Birds[2].State != "run", "Only the nearest participant of each species races");
            race.Advance(6, observe: () => { if (fries.Contest?.Winner is { } winner) phases.Add(winner.State); });
            check(fries.Contest?.Winner?.Species == test.Winner && phases.IsSupersetOf(["fries_pickup", "fries_escape", "eat"]) &&
                race.Items.Drops.Count == 0 && heard.Contains((test.Winner, "fries_pickup")),
                "Fastest arrival wins (exact tie to gull); pickup, escape and consumption occur");
        }
        foreach (var delay in new[] { .05, .4, 1.1 })
        {
            var race = new Scene(["gull", "crow"], [450, 530]).Init();
            var fries = race.Items.Add("fries", new(490, 685), false)!;
            race.Advance(delay);
            race.Items.Interrupt(race.Birds[0], race.Time);
            check(!fries.Claimed && race.Birds.All(b => !b.TaskDriven), "An interruption releases both runners and the same item");
            race.Advance(8);
            check(race.Items.Drops.Count == 0, "Released fries can be consumed later");
        }
        var hidden = new Scene(["gull", "crow"], [450, 530]).Init();
        var remaining = hidden.Items.Add("fries", new(490, 685), false)!;
        hidden.Advance(.1); hidden.Items.Hide();
        check(!remaining.Claimed && hidden.Items.Drops.Count == 1, "Hiding releases a race without duplicating its item");
        for (var i = 1; i < 16; i++) hidden.Items.Add("grain", new(400, 685), false);
        check(hidden.Items.Add("fries", new(490, 685), false) is null, "Global cap remains 16 loose items");

        var lure = new Scene(["gull", "crow", "crow", "heron"], [405, 475, 310, 495]).Init();
        var (gull, crow) = (lure.Birds[0], lure.Birds[1]);
        gull.ChangeRoaming("bottom");
        lure.Advance(1);
        var homes = lure.Birds.Select(b => b.Home).ToArray();
        var notices = new List<(string Species, string Key)>();
        lure.Items.Dialogue += (b, key, _, _, _) => notices.Add((b.Species, key));
        check(lure.Items.PrepareLure(crow) && !lure.Items.PrepareLure(gull), "Only one fry can wait to be grabbed.");
        lure.Advance(1);
        check(lure.Items.Drops.Count == 0 && lure.Items.Lure?.Followers.Count == 0, "A waiting fry is neither food nor a lure until grabbed.");
        check(lure.Items.GrabLure(), "An interactive fry can be grabbed.");
        lure.Items.MoveLure(new(930, 375));
        lure.Advance(4);
        check(lure.Items.Lure?.Followers.Count == 2 && gull.Position.Y == homes[0].Y && Math.Abs(crow.Position.Y - 375) < 3 &&
            crow.Position.X > 810 && !crow.Reachable(crow.Position) && !lure.Birds[2].TaskDriven && !lure.Birds[3].TaskDriven && lure.Items.Drops.Count == 0,
            $"One gull and one crow follow while held, ignoring the nearby radius but keeping the ground rule and excluding other birds. Gull={gull.Position}, crow={crow.Position}.");
        crow.Remember();
        check(Math.Abs(SaveFile.Point(crow.Profile, "perch")!.Value.X - homes[1].X / Display.Area.Width) < .001,
            "An autosave during pursuit keeps the pre-chase perch.");
        var dropped = lure.Items.DropLure(new(935, 375), lure.Time, lure.Birds)!;
        check(lure.Items.Lure is null && lure.Items.Drops.Count == 1 && dropped.Art == "lure-fries" && dropped.Position.Y == homes[0].Y &&
            dropped.Contest?.Runners.Length == 2, "Release adds one fry to a race and projects it to ground for a ground-only bird.");
        lure.Advance(14);
        check(lure.Items.Drops.Count == 0 && dropped.Contest?.Winner == gull && notices.Contains(("crow", "fries_lost")) &&
            lure.Birds.Select(b => b.Home).SequenceEqual(homes) && crow.Reachable(crow.Position) && !lure.Birds.Any(b => b.TaskDriven),
            "The winner eats once, both get back to their activities, and the original homes are unchanged.");
        var solo = new Scene(["crow"], [495]).Init();
        solo.Items.PrepareLure(solo.Birds[0]); solo.Items.GrabLure(); solo.Advance(.1);
        check(solo.Items.DropLure(new(600, 570), solo.Time, solo.Birds)?.Contest?.Runners.Length == 1, "One willing bird may take the fry by itself.");
        solo.Advance(9);
        solo.Items.PrepareLure(solo.Birds[0]); solo.Items.GrabLure(); solo.Advance(.1);
        solo.Items.Hide();
        check(solo.Items.Lure is null && solo.Items.Drops.Count == 0 && !solo.Birds[0].TaskDriven, "Hiding cancels a held fry without dropping it.");
        solo.Birds[0].Start("sleep"); solo.Items.PrepareLure(solo.Birds[0]); solo.Items.GrabLure();
        check(solo.Items.DropLure(new(515, 685), solo.Time, solo.Birds) is { Contest: null } && solo.Items.Drops.Count == 1,
            "A released fry stays loose if no eligible bird is ready.");

        var shinies = new Scene(["crow", "crow"], [480, 650], .1).Init();
        shinies.Collection.Add(new JsonObject { ["kind"] = "ring", ["count"] = 7, ["discoveredAt"] = "2025-02-03T00:00:00.000Z" });
        var initial = shinies.Collection.ToJsonString();
        var shown = new List<string>();
        shinies.Items.Dialogue += (_, key, _, _, _) => shown.Add(key);
        shinies.Items.SpawnNear(shinies.Birds[0], "ring", shinies.Birds, 0);
        shinies.Advance(8);
        check(shinies.Collection.ToJsonString() == initial && shown.Contains("showoff") && shown.Contains("duplicate"),
            "Duplicate is shown off without changing old count or discovery time");
        var gift = shinies.Items.Gifts.Single();
        check(shinies.Items.ReceiveGift(gift.Id) && !shinies.Items.ReceiveGift(gift.Id) && shinies.Collection.Count == 1,
            "Gift can only be acknowledged once and is not another collectible");
        shinies.Items.SpawnNear(shinies.Birds[0], "coin", shinies.Birds, shinies.Time);
        shinies.Advance(8);
        check(ItemCatalog.Find(shinies.Collection, "coin") is { } found && SaveFile.Read(found, "count", 0) == 1 && !found.ContainsKey("discoveredAt"),
            "A new treasure receives one entry without a discovery timestamp");
        var tickets = 2 * catalog.Treasures.Length - shinies.Collection.Count;
        var drawCounts = Enumerable.Range(0, tickets).Select(i => catalog.PickTreasure(shinies.Collection, (i + .5) / tickets, true))
            .GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());
        check(drawCounts.Count == 16 && drawCounts["coin"] == 1 && drawCounts["ring"] == 1 && drawCounts["silver-spoon"] == 2,
            "Ambient treasure gives unseen items two tickets and owned items one");
        var ambient = new Scene(["crow", "crow"], [480, 650], 0).Init();
        ambient.Advance(601); ambient.Advance(299, auto: true);
        check(ambient.Items.Drops.Count == 0 && ambient.Collection.Count == 0, "Disabled time does not advance ambient treasure");
        ambient.Advance(2, auto: true);
        var finder = ambient.Items.Drops.Single().Handler;
        ambient.Advance(8, auto: true);
        ambient.Advance(292, auto: true);
        check(finder is not null && ambient.Items.Drops.Single().Handler != finder, "Ambient discoveries rotate between idle crows");
        foreach (var automatic in new[] { false, true })
        {
            var recovery = new Scene(["crow", "heron", "crow"], [300, 380, 1060], automatic ? 0 : .8).Init();
            var scavenger = recovery.Birds[0];
            var frequency = automatic ? DropFrequency.Frequent : DropFrequency.Off;
            BirdItems.Drop shiny;
            if (automatic)
            {
                recovery.Advance(120.1, shiny: frequency);
                shiny = recovery.Items.Drops.Single();
            }
            else shiny = recovery.Items.SpawnNear(scavenger, "coin", recovery.Birds, recovery.Time)!;
            check(shiny.Handler == scavenger && scavenger.State == "shiny_notice" && shiny.Ambient == automatic,
                "The crow discovers a treasure before its pickup is interrupted.");
            var originalSpot = shiny.Position;
            recovery.Items.Interrupt(scavenger, recovery.Time);
            scavenger.Drag(new(875, 435));
            recovery.Advance(2.5, shiny: frequency);
            check(recovery.Items.Drops.Single() == shiny && !shiny.Claimed && shiny.Position == originalSpot,
                "Dragging leaves the same treasure in place and prevents anyone out of range from claiming it.");
            scavenger.Release();
            var newPerch = scavenger.Home;
            check(!scavenger.Reachable(shiny.Position), "The treasure is outside the new perch's normal range.");
            recovery.Advance(3, shiny: frequency);
            check(shiny.Handler == scavenger && scavenger.State == "walk",
                "The original crow resumes pickup after landing even beyond its new range.");
            recovery.Advance(35, shiny: frequency);
            var collected = ItemCatalog.Find(recovery.Collection, shiny.Kind);
            check(recovery.Items.Drops.Count == 0 && SaveFile.Read(collected, "count", 0) == 1 && scavenger.Home == newPerch &&
                scavenger.Reachable(scavenger.Position) && !scavenger.TaskDriven && (recovery.Items.Gifts.Count == 1) == automatic,
                "A resumed collection counts once, can still leave a gift, and returns the crow to its new range.");
        }

        var legacySettings = new JsonObject { ["autoTreasure"] = false };
        check(AmbientDrops.Read(legacySettings, true) == DropFrequency.Off &&
            AmbientDrops.Read(new JsonObject(), true) == DropFrequency.Normal &&
            AmbientDrops.Read(new JsonObject(), false) == DropFrequency.Off,
            "Existing treasure opt-out and manual-only feeding survive the upgrade.");
        var snack = new Scene(["heron"], [520], 0).Init();
        snack.Advance(179, food: DropFrequency.Frequent, shiny: DropFrequency.Frequent);
        check(snack.Items.Drops.Count == 0, "Frequent food does not drop before three active minutes.");
        snack.Advance(1.1, food: DropFrequency.Frequent, shiny: DropFrequency.Frequent);
        var automaticallyFound = snack.Items.Drops.Single();
        check(automaticallyFound.Ambient && !automaticallyFound.Shiny && automaticallyFound.Kind != "fries" &&
            automaticallyFound.Handler == snack.Birds[0], "Automatic food suits this bird, with no fries contest and no treasure without Crow.");
        snack.Items.Interrupt(snack.Birds[0], snack.Time);
        snack.Birds[0].BusyUntil = snack.Time + 300;
        snack.Advance(91, food: DropFrequency.Frequent, shiny: DropFrequency.Frequent);
        check(snack.Items.Drops.Count == 0, "Unclaimed automatic drops expire without accumulating.");

        var order = catalog.CleanOrder(new JsonArray("ring", "bad", "ring", "coin"));
        check(order.Length == 16 && order[0] == "ring" && order[1] == "coin" && order[^1] == "silver-spoon", "Shelf order keeps valid legacy positions");
        using var bitmap = new Bitmap(64, 64);
        using var graphics = Graphics.FromImage(bitmap);
        foreach (var id in catalog.Foods.Select(f => f.Id).Concat(catalog.Treasures.Select(t => t.Id)).Append("lure-fries"))
            check(catalog.Draw(graphics, id, 32, 58, 3), "Every item reuses its original art: " + id);
        string[]? saved = null;
        using var panel = new TreasurePanel((_, _, en) => en, () => shinies.Collection, order,
            next => { saved = next; return true; }, () => true, sprites, () => 1);
        using var host = new Form { Opacity = 0, ShowInTaskbar = false, ClientSize = new(700, 540) };
        host.Controls.Add(panel);
        host.Show();
        panel.SetActive(true);
        using var panelBitmap = new Bitmap(panel.Width, panel.Height);
        panel.DrawToBitmap(panelBitmap, new(0, 0, panel.Width, panel.Height));
        var later = Descendants(panel).OfType<Button>().Single(button => button.Text == "Move later");
        later.PerformClick();
        check(saved is not null && saved[0] == "coin" && saved[1] == "ring", "Native collection button persists the reordered shelf");
    }

    private static IEnumerable<Control> Descendants(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(Descendants(child)));
}
