using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed class BirdItems(Random random, Func<JsonArray> collection)
{
    internal sealed class Drop(int id, string kind, PointF position, bool shiny)
    {
        public int Id { get; } = id;
        public string Kind { get; } = kind;
        public bool Shiny { get; } = shiny;
        public bool Ambient { get; set; }
        public double AmbientUntil { get; set; }
        public bool LureOrigin { get; set; }
        public string Art => LureOrigin ? "lure-fries" : Kind;
        public PointF Position { get; set; } = position;
        public BirdMotion? Handler { get; set; }
        public string? FinderId { get; set; }
        public bool ShineJoke { get; set; }
        public Race? Contest { get; set; }
        public bool Claimed => Handler is not null || Contest is not null;
        public BirdMotion? Carrier => Handler is { } bird &&
            (bird.State is "pickup_item" or "carry_item" or "showoff" or "fries_pickup" or "fries_escape" ||
             Kind == "fries" && bird.State == "eat") ? bird : null;
    }

    internal sealed record Gift(int Id, BirdMotion Owner, string Kind, PointF Position, double Until);
    internal sealed record Runner(BirdMotion Bird, double Arrival);
    internal sealed class Race(Runner[] runners, double noticeUntil, bool lure = false)
    {
        public Runner[] Runners { get; } = runners;
        public double NoticeUntil { get; } = noticeUntil;
        public bool Lure { get; } = lure;
        public bool Announced { get; set; }
        public BirdMotion? Winner { get; set; }
        public bool Includes(BirdMotion bird) => Winner?.State == "eat" ? Winner == bird : Runners.Any(r => r.Bird == bird);
    }

    internal sealed class LureSession(PointF position)
    {
        public PointF Position { get; set; } = position;
        public bool Held { get; set; }
        public double NoticeUntil { get; set; }
        public Dictionary<string, BirdMotion> Followers { get; } = [];
    }

    private static ItemCatalog Catalog => ItemCatalog.Shared;
    private static readonly string[] FryBirds = ["gull", "crow"];
    private readonly List<Drop> drops = [];
    private readonly List<Gift> gifts = [];
    private readonly Dictionary<BirdMotion, double> giftCooldowns = [];
    private double nextTreasure, nextFood;
    private DropFrequency shinyFrequency, foodFrequency;
    private BirdMotion? lastFinder;
    private int serial;
    public IReadOnlyList<Drop> Drops => drops;
    public IReadOnlyList<Gift> Gifts => gifts;
    public int AutomaticFoodDrops { get; private set; }
    public int AutomaticShinyDrops { get; private set; }
    public LureSession? Lure { get; private set; }
    private int DropLimit => Lure is null ? 16 : 15;
    public Func<BirdMotion, bool>? ExternalBusy { get; set; }
    public Func<BirdMotion, Drop, bool>? StartShineJoke { get; set; }
    public Action<BirdMotion, Drop>? FinishShineJoke { get; set; }
    public event Action<BirdMotion, string, double, bool, bool>? Dialogue;
    public event Action<BirdMotion, string>? Sound;
    public event Action? Collected;
    public event Action<BirdMotion, int, bool>? Satisfied;
    public event Action<BirdMotion>? Claimed;

    public void Interrupt(BirdMotion bird, double now, bool user = true)
    {
        if (user) bird.BusyUntil = now + 2;
        if (Lure?.Followers.TryGetValue(bird.Species, out var following) == true && following == bird)
        {
            Lure.Followers.Remove(bird.Species);
            Release(bird, lure: true);
        }
        foreach (var item in drops)
        {
            if (item.Contest is { } race && race.Includes(bird))
            {
                CancelRace(item, race);
            }
            else if (item.Handler == bird)
            {
                if (item.Carrier is not null) item.Position = bird.Position;
                Release(bird);
                item.Handler = null;
                item.ShineJoke = false;
            }
        }
    }

    private void Release(BirdMotion bird, bool lure = false)
    {
        if (lure) bird.EndLure();
        else if (bird.TaskDriven) bird.Start("idle");
        Dialogue?.Invoke(bird, "", 0, false, false);
    }

    public void Hide()
    {
        CancelLure();
        foreach (var item in drops)
            if (item.Contest is { } contest) CancelRace(item, contest);
    }

    internal void SuspendAutomatic(double now)
    {
        Hide();
        foreach (var item in drops.Where(d => d.Ambient).ToArray())
        {
            if (item.Handler is { } handler) Interrupt(handler, now, user: false);
            drops.Remove(item);
        }
        foodFrequency = shinyFrequency = DropFrequency.Off;
    }

    private void CancelRace(Drop item, Race race)
    {
        foreach (var runner in race.Runners.Where(r => race.Includes(r.Bird))) Release(runner.Bird, race.Lure);
        item.Contest = null;
        item.Handler = null;
    }

    // Tasks are released before a window rebuild. Loose items and gifts survive a DPI/display transition.
    public void Rebind(IReadOnlyList<BirdMotion> birds, DisplayTarget? previous, DisplayTarget current)
    {
        if (birds.Count == 0) return;
        var byId = birds.ToDictionary(b => b.Id);
        if (lastFinder is not null) lastFinder = byId.GetValueOrDefault(lastFinder.Id);
        foreach (var (owner, due) in giftCooldowns.ToArray())
        {
            giftCooldowns.Remove(owner);
            if (byId.TryGetValue(owner.Id, out var next)) giftCooldowns[next] = due;
        }
        for (var i = gifts.Count - 1; i >= 0; i--)
        {
            var gift = gifts[i];
            if (!byId.TryGetValue(gift.Owner.Id, out var owner)) gifts.RemoveAt(i);
            else gifts[i] = gift with { Owner = owner, Position = Project(gift.Position) };
        }
        foreach (var item in drops) item.Position = Project(item.Position);

        PointF Project(PointF point)
        {
            if (previous is { } old)
            {
                var x = (point.X - old.Area.Left) / Math.Max(1, old.Area.Width);
                var y = (point.Y - old.Area.Top) / Math.Max(1, old.Area.Height - 15 * old.Dpi);
                point = new(current.Area.Left + x * current.Area.Width,
                    current.Area.Top + y * (current.Area.Height - 15 * current.Dpi));
            }
            return birds[0].Fit(point);
        }
    }

    public void Forget(BirdMotion bird, double now)
    {
        Interrupt(bird, now, user: false);
        foreach (var item in drops)
            if (item.FinderId == bird.Id) item.FinderId = null;
        gifts.RemoveAll(g => g.Owner == bird);
        giftCooldowns.Remove(bird);
        if (lastFinder == bird) lastFinder = null;
    }

    public void Reset()
    {
        CancelLure();
        drops.Clear(); gifts.Clear(); giftCooldowns.Clear(); lastFinder = null;
        nextTreasure = nextFood = 0;
        shinyFrequency = foodFrequency = DropFrequency.Off;
        AutomaticFoodDrops = AutomaticShinyDrops = 0;
    }

    public bool ReceiveGift(int id)
    {
        var gift = gifts.Find(g => g.Id == id);
        if (gift is null) return false;
        gifts.Remove(gift);
        Say(gift.Owner, "gift_ack");
        Sound?.Invoke(gift.Owner, "pet");
        return true;
    }

    public Drop? SpawnNear(BirdMotion bird, string kind, IReadOnlyList<BirdMotion> birds, double now)
    {
        var shiny = Catalog.Treasures.Any(t => t.Id == kind);
        if (!birds.Contains(bird) || !(shiny ? bird.Species == "crow" : FoodAllowed(bird, kind))) return null;
        var item = Add(kind, ItemPoint(bird, 60), shiny);
        if (item is null) return null;
        if (shiny) Sound?.Invoke(bird, "shiny");
        if (kind == "fries") FindRace(item, birds, now);
        else TryClaim(bird, item, now);
        return item;
    }

    internal Drop? Add(string kind, PointF position, bool shiny)
    {
        if (drops.Count >= DropLimit) return null;
        var drop = new Drop(++serial, kind, position, shiny);
        drops.Add(drop);
        return drop;
    }

    public bool IsBusy(BirdMotion bird) => Lure?.Followers.GetValueOrDefault(bird.Species) == bird ||
        drops.Any(d => d.Handler == bird || d.Contest?.Includes(bird) == true);

    public bool PrepareLure(BirdMotion near)
    {
        if (Lure is not null || drops.Count >= DropLimit || !FoodAllowed(near, "fries")) return false;
        Lure = new(ItemPoint(near, 72));
        return true;
    }

    public bool GrabLure()
    {
        if (Lure is not { Held: false } lure) return false;
        lure.Held = true;
        return true;
    }

    public void MoveLure(PointF at) { if (Lure is { Held: true } lure) lure.Position = at; }

    public void CancelLure()
    {
        if (Lure is not { } lure) return;
        Lure = null;
        foreach (var bird in lure.Followers.Values) Release(bird, lure: true);
    }

    public Drop? DropLure(PointF at, double now, IReadOnlyList<BirdMotion> birds)
    {
        if (Lure is not { Held: true } lure) return null;
        MoveLure(at);
        AdvanceLure(now, 0, birds);
        var participants = lure.Followers.Values.ToArray();
        Lure = null;
        var ground = participants.FirstOrDefault(b => b.Roaming == "bottom");
        var position = ground?.FitLure(at) ?? birds.FirstOrDefault()?.Fit(at) ?? at;
        var drop = Add("fries", position, shiny: false);
        if (drop is null)
        {
            foreach (var bird in participants) Release(bird, lure: true);
            return null;
        }
        drop.LureOrigin = true;
        if (participants.Length > 0) StartRace(drop, participants, now, fromLure: true, lureNoticeUntil: lure.NoticeUntil);
        return drop;
    }

    private void AdvanceLure(double now, double step, IReadOnlyList<BirdMotion> birds)
    {
        if (Lure is not { Held: true } lure) return;
        foreach (var species in FryBirds)
        {
            if (!lure.Followers.TryGetValue(species, out var bird))
            {
                bird = birds.Where(b => b.Species == species && Available(b, now))
                    .MinBy(b => BirdMotion.Distance(b.Position, b.FitLure(lure.Position)));
                if (bird is null) continue;
                lure.Followers[species] = bird;
                Claimed?.Invoke(bird);
                bird.BeginLure();
                Say(bird, "fries_notice", 1.2);
                lure.NoticeUntil = now + 1.25;
            }
            // Stop on opposite sides so both birds and their target remain visible.
            var left = bird.FitLure(new(bird.Area.Left, lure.Position.Y)).X;
            var right = bird.FitLure(new(bird.Area.Right, lure.Position.Y)).X;
            var gap = Math.Min((right - left) / 2, Math.Max(28 * bird.Dpi, 17 * bird.Scale));
            var middle = Math.Clamp(lure.Position.X, Math.Min(left + gap, right - gap), Math.Max(left + gap, right - gap));
            var target = bird.FitLure(new(middle + (species == "crow" ? -gap : gap), lure.Position.Y));
            var running = BirdMotion.Distance(bird.Position, target) >= 3 * bird.Dpi;
            var pose = running ? "run" : "look_around";
            if (!bird.TaskDriven || bird.State != pose) bird.TaskPose(pose, double.PositiveInfinity);
            if (running) bird.Follow(target, Rush(bird), step, freeNearby: true);
            bird.LookToward(lure.Position.X);
        }
    }

    public void Advance(double now, double step, IReadOnlyList<BirdMotion> birds, DropFrequency food, DropFrequency shiny)
    {
        if (gifts.Count > 0) gifts.RemoveAll(g => now >= g.Until);
        AdvanceLure(now, step, birds);
        if (drops.Count > 0) drops.RemoveAll(d => d.Ambient && !d.Claimed && now >= d.AmbientUntil);
        if (food != foodFrequency) { foodFrequency = food; nextFood = AmbientDrops.Delay(food, false, random); }
        if (shiny != shinyFrequency) { shinyFrequency = shiny; nextTreasure = AmbientDrops.Delay(shiny, true, random); }
        if (shiny != DropFrequency.Off && (nextTreasure <= 0 || birds.Any(b => b.Species == "crow")))
            nextTreasure = Math.Max(0, nextTreasure - step);
        if (food != DropFrequency.Off && birds.Count > 0) nextFood = Math.Max(0, nextFood - step);
        if (shiny != DropFrequency.Off && nextTreasure <= 1e-8 && drops.Count < DropLimit && !drops.Any(d => d.Shiny))
        {
            var crow = birds.FirstOrDefault(b => b != lastFinder && AvailableFinder(b, now)) ??
                birds.FirstOrDefault(b => AvailableFinder(b, now));
            if (crow is not null)
            {
                var kind = Catalog.PickTreasure(collection(), random.NextDouble(), favorNew: true);
                var drop = Add(kind, ItemPoint(crow, 90), shiny: true)!;
                drop.Ambient = true;
                drop.AmbientUntil = now + 90;
                AutomaticShinyDrops++;
                Sound?.Invoke(crow, "shiny");
                TryClaim(crow, drop, now);
                lastFinder = crow;
                nextTreasure = AmbientDrops.Delay(shiny, true, random);
            }
        }
        if (food != DropFrequency.Off && nextFood <= 1e-8 && drops.Count < DropLimit && Lure is null &&
            !drops.Any(d => d.Ambient && !d.Shiny))
        {
            // Fries stay a deliberate, player-started interaction.
            foreach (var bird in birds)
            {
                if (!Available(bird, now)) continue;
                var choices = Catalog.Foods.Where(f => f.Id != "fries" && f.EdibleBy.Contains(bird.Species)).ToArray();
                if (choices.Length == 0) continue;
                var kind = choices[Math.Min(choices.Length - 1, (int)(random.NextDouble() * choices.Length))].Id;
                var drop = Add(kind, ItemPoint(bird, 90), shiny: false)!;
                drop.Ambient = true;
                drop.AmbientUntil = now + 90;
                AutomaticFoodDrops++;
                TryClaim(bird, drop, now);
                nextFood = AmbientDrops.Delay(food, false, random);
                break;
            }
        }
        if (drops.Count == 0) return;
        for (var i = 0; i < drops.Count;)
        {
            var item = drops[i];
            if (item.Kind == "fries")
            {
                if (item.Contest is null) FindRace(item, birds, now);
                else AdvanceRace(item, item.Contest, now, step);
            }
            else if (item.Handler is { } bird && bird.TaskComplete) AdvancePickup(item, bird, now);
            if (i < drops.Count && drops[i] == item) i++;
        }
        foreach (var bird in birds)
        {
            if (!Available(bird, now)) continue;
            Drop? nearest = null;
            var distance = float.PositiveInfinity;
            foreach (var item in drops)
            {
                if (item.Claimed || item.Kind == "fries" || !Compatible(bird, item) || !CanReachDrop(bird, item)) continue;
                var separation = BirdMotion.Distance(bird.Position, item.Position);
                if (separation < distance) { distance = separation; nearest = item; }
            }
            if (nearest is not null) TryClaim(bird, nearest, now);
        }
    }

    private bool AvailableFinder(BirdMotion bird, double now) => bird.Species == "crow" &&
        (bird.State is "idle" or "blink" or "look_around" or "preen") && Available(bird, now);

    private bool Available(BirdMotion bird, double now) => !bird.RoachBottomParked && !bird.UserAction && !bird.TaskDriven && now >= bird.BusyUntil &&
        (bird.State is "idle" or "blink" or "walk" or "look_around" or "preen" or "call" or "stare" or "one_leg_stand") &&
        ExternalBusy?.Invoke(bird) != true;

    private static bool FoodAllowed(BirdMotion bird, string kind) =>
        Catalog.Foods.Any(f => f.Id == kind && f.EdibleBy.Contains(bird.Species));
    private static bool Compatible(BirdMotion bird, Drop item) =>
        item.Shiny ? bird.Species == "crow" : FoodAllowed(bird, item.Kind);

    // A drag moves the perch. The crow can still return for a shiny it already found.
    private static bool CanReachDrop(BirdMotion bird, Drop item) => bird.Reachable(item.Position) ||
        (item.Shiny && bird.Roaming == "nearby" && item.FinderId == bird.Id);

    private PointF ItemPoint(BirdMotion bird, float distance)
    {
        var position = bird.Position;
        var home = bird.Home;
        return bird.FitRoaming(bird.Roaming == "nearby" && BirdMotion.Distance(position, home) > 120 * bird.Dpi
            ? new PointF(home.X + (position.X - home.X) * .6f, home.Y + (position.Y - home.Y) * .6f)
            : new PointF(position.X + (random.NextDouble() < .5 ? -distance : distance) * bird.Dpi, position.Y));
    }

    private void TryClaim(BirdMotion bird, Drop item, double now)
    {
        if (item.Claimed || !Available(bird, now) || !Compatible(bird, item) || !CanReachDrop(bird, item)) return;
        item.Handler = bird;
        Claimed?.Invoke(bird);
        if (item.Shiny)
        {
            var returning = item.FinderId == bird.Id;
            item.FinderId = bird.Id;
            if (returning) bird.TaskMove("walk", item.Position, Catalog.WalkSpeed(bird.Species));
            else
            {
                item.ShineJoke = StartShineJoke?.Invoke(bird, item) == true;
                bird.TaskPose("shiny_notice", item.ShineJoke ? 2.6 : .6);
                if (!item.ShineJoke) Say(bird, random.NextDouble() < .25 ? "received" : "shiny", ambient: item.Ambient);
            }
        }
        else
        {
            bird.TaskMove("walk", item.Position, Catalog.WalkSpeed(bird.Species));
            if (item.Kind == "fish") Say(bird, "fish", ambient: item.Ambient);
        }
    }

    private void AdvancePickup(Drop item, BirdMotion bird, double now)
    {
        switch (bird.State)
        {
            case "shiny_notice":
                if (item.ShineJoke)
                {
                    item.ShineJoke = false;
                    FinishShineJoke?.Invoke(bird, item);
                }
                bird.TaskPose("shiny_excite", .7);
                break;
            case "shiny_excite": bird.TaskMove("walk", item.Position, Catalog.WalkSpeed(bird.Species)); break;
            case "walk":
                bird.TaskPose(item.Shiny ? "pickup_item" : "eat", item.Shiny ? .6 : 1.5);
                Sound?.Invoke(bird, "peck");
                break;
            case "eat": FinishEating(item, bird); break;
            case "pickup_item": bird.TaskPose("carry_item", 1); break;
            case "carry_item": bird.TaskPose("showoff", 2); Say(bird, "showoff", ambient: item.Ambient); break;
            case "showoff":
                var added = Catalog.Collect(collection(), item.Kind);
                drops.Remove(item);
                Satisfied?.Invoke(bird, 2, !item.Ambient);
                if (added) Collected?.Invoke();
                Sound?.Invoke(bird, "collect");
                Say(bird, added ? "acquired" : "duplicate", ambient: item.Ambient);
                if (random.NextDouble() < .15 && gifts.Count == 0 && now >= giftCooldowns.GetValueOrDefault(bird))
                {
                    giftCooldowns[bird] = now + 180;
                    var point = bird.Fit(new(bird.Position.X + bird.Facing * 45 * bird.Dpi, bird.Position.Y));
                    gifts.Add(new(++serial, bird, item.Kind, point, now + 60));
                    bird.Start("gift_item");
                    Say(bird, "gift", ambient: item.Ambient);
                }
                else if (!bird.ReturnToRoaming()) bird.Start("idle");
                break;
        }
    }

    private static double Rush(BirdMotion bird) => bird.Species == "gull" ? 190 : 175;

    private void FindRace(Drop item, IReadOnlyList<BirdMotion> birds, double now)
    {
        var participants = new List<BirdMotion>(2);
        foreach (var species in FryBirds)
        {
            BirdMotion? closest = null;
            var best = double.PositiveInfinity;
            foreach (var bird in birds)
            {
                if (bird.Species != species || !Available(bird, now) || !bird.Reachable(item.Position)) continue;
                var distance = BirdMotion.Distance(bird.Position, item.Position);
                if (distance < best) { best = distance; closest = bird; }
            }
            if (closest is not null) participants.Add(closest);
        }
        if (participants.Count > 0) StartRace(item, participants, now);
    }

    private void StartRace(Drop item, IReadOnlyList<BirdMotion> participants, double now, bool fromLure = false, double lureNoticeUntil = 0)
    {
        var runners = participants.Select(b => new Runner(b, now + BirdMotion.Distance(b.Position, item.Position) / (Rush(b) * b.Dpi))).ToArray();
        item.Contest = new(runners, fromLure ? Math.Max(now + .3, lureNoticeUntil) : now + 1.2, fromLure);
        foreach (var bird in participants)
        {
            if (!fromLure) Claimed?.Invoke(bird);
            bird.TaskMove("run", item.Position, Rush(bird));
            if (!fromLure) Say(bird, "fries_notice", 1.2);
        }
    }

    private void AdvanceRace(Drop item, Race race, double now, double step)
    {
        if (race.Winner is null)
        {
            var first = race.Runners.Where(r => r.Bird.TaskComplete).OrderBy(r => r.Arrival)
                .ThenBy(r => r.Bird.Species == "gull" ? 0 : 1).FirstOrDefault();
            if (first is null) return;
            race.Winner = item.Handler = first.Bird;
            first.Bird.TaskPose("fries_pickup", .6);
            foreach (var other in race.Runners.Where(r => r != first))
                other.Bird.TaskPose("run", double.PositiveInfinity);
            Sound?.Invoke(first.Bird, "peck");
        }
        var winner = race.Winner;
        if (!race.Announced && now >= race.NoticeUntil)
        {
            race.Announced = true;
            foreach (var runner in race.Runners)
                Say(runner.Bird, runner.Bird == winner ? "fries_pickup" : "fries_lost", 2.5, protect: true);
        }
        item.Position = winner.Position;
        var loser = race.Runners.FirstOrDefault(r => r.Bird != winner)?.Bird;
        if (winner.State is "fries_pickup" or "fries_escape")
            loser?.Follow(new(winner.Position.X - winner.Facing * 35 * winner.Dpi, winner.Position.Y), Rush(loser), step, freeNearby: race.Lure);
        if (!winner.TaskComplete) return;
        if (winner.State == "fries_pickup")
        {
            var direction = winner.Position.X >= (loser?.Position.X ?? winner.Position.X - winner.Facing) ? 1 : -1;
            var a = Escape(direction);
            var b = Escape(-direction);
            winner.TaskMove("fries_escape", Math.Abs(a.X - winner.Position.X) >= Math.Abs(b.X - winner.Position.X) ? a : b, Rush(winner), .8);
            PointF Escape(int heading)
            {
                var target = new PointF(winner.Position.X + heading * 120 * winner.Dpi, winner.Position.Y);
                return race.Lure ? winner.FitLure(target) : winner.FitRoaming(target);
            }
        }
        else if (winner.State == "fries_escape")
        {
            if (race.Lure) loser?.EndLure(); else loser?.Start("look_around");
            winner.TaskPose("eat", 1.5);
        }
        else if (winner.State == "eat") FinishEating(item, winner);
    }

    private void FinishEating(Drop item, BirdMotion bird)
    {
        drops.Remove(item);
        Satisfied?.Invoke(bird, 0, !item.Ambient);
        if (item.Contest?.Lure == true) bird.EndLure(); else bird.Start("idle");
        Say(bird, item.Kind == "fish" ? "food_fish" : "food", ambient: item.Ambient);
        Sound?.Invoke(bird, "pet");
    }

    private void Say(BirdMotion bird, string key, double seconds = 3, bool protect = false, bool ambient = false) =>
        Dialogue?.Invoke(bird, key, seconds, protect, ambient);
}
