using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed class BirdMotion
{
    private readonly Random random;
    private PointF start, goal;
    private double duration;
    private BirdFall? fall;
    private (string Action, bool AutomaticCall)? pending;
    private int hops;
    private PointF sparrowOrigin;
    private int sparrowFacing;
    private bool relocate, dragLanding;
    private PointF? lurePerch;
    public JsonObject Profile { get; }
    public string Id => SaveFile.Read(Profile, "id", "");
    public string Species => SaveFile.Read(Profile, "species", "crow");
    public string Roaming => SaveFile.Read(Profile, "roaming", "nearby");
    public Rectangle Area { get; }
    public float Dpi { get; }
    public int Scale { get; }
    public PointF Home { get; private set; }
    public PointF Position { get; private set; }
    public int Facing { get; private set; } = 1;
    public string State { get; private set; } = "idle";
    public double Elapsed { get; private set; }
    public bool LongCoo { get; private set; }
    public bool AutomaticCall { get; private set; }
    public bool Dragging => State == "dragged";
    public bool UserAction { get; private set; }
    public bool TaskDriven { get; private set; }
    public bool TaskComplete => TaskDriven && Elapsed >= duration - 1e-9;
    public double BusyUntil { get; set; }
    public double Activity { get; set; } = .6;
    public double FallStrength { get; set; } = .5;
    public double FallBounce { get; set; } = .15;
    public bool NeedsEnabled { get; set; }
    public double[] Intentions { get; }
    public double NextSpeech { get; set; }
    public bool SparrowStartled => State is "sparrow_retreat" or "sparrow_peek" or "sparrow_return";
    public bool Airborne => fall is not null || State is "hop" or "fly" or "takeoff" or "land" or "sparrow_retreat" or "sparrow_return";
    public bool DragLanding => dragLanding;
    public void ClearDragLanding() => dragLanding = false;
    public event Action<string>? Sound;

    public BirdMotion(JsonObject profile, DisplayTarget screen, int logicalScale, PointF fallback, Random random)
    {
        Profile = profile; Area = screen.Area; Dpi = screen.Dpi; this.random = random;
        Scale = Math.Max(1, (int)Math.Round(logicalScale * Dpi));
        var saved = SaveFile.Point(profile, "perch");
        Position = Fit(ToScreen(saved ?? fallback));
        Home = Fit(ToScreen(SaveFile.Point(profile, "anchor") ?? saved ?? fallback));
        if (Roaming == "bottom") Position = new(Position.X, Ground);
        Intentions = BirdNeeds.Read(profile, Species);
        duration = 2 + random.NextDouble() * 3;
        NextSpeech = 45 + random.NextDouble() * 75;
    }

    private float Ground => Area.Bottom - 15 * Dpi;
    private float Ceiling => Math.Min(Ground, Area.Top + 85 * Scale + 8 * Dpi);
    private PointF ToScreen(PointF p) => new(Area.Left + p.X * Area.Width, Area.Top + p.Y * (Ground - Area.Top));
    private PointF FromScreen(PointF p) => new(Math.Clamp((p.X - Area.Left) / Area.Width, 0, 1),
        Math.Clamp((p.Y - Area.Top) / Math.Max(1, Ground - Area.Top), 0, 1));

    public PointF Fit(PointF point)
    {
        var horizontal = Math.Min(Area.Width / 2f, 34 * Scale);
        return new(Math.Clamp(point.X, Area.Left + horizontal, Area.Right - horizontal),
            Math.Clamp(point.Y, Ceiling, Ground));
    }

    public PointF FitRoaming(PointF point)
    {
        var fitted = FitLure(point);
        var distance = Distance(fitted, Home);
        var radius = 220 * Dpi;
        if (Roaming != "nearby" || distance <= radius) return fitted;
        var ratio = radius / distance;
        return Fit(new(Home.X + (fitted.X - Home.X) * ratio, Home.Y + (fitted.Y - Home.Y) * ratio));
    }

    public PointF FitLure(PointF point) => Fit(Roaming == "bottom" ? new(point.X, Ground) : point);
    public void BeginLure() => lurePerch ??= Position;
    public void EndLure()
    {
        if (lurePerch is null) return;
        lurePerch = null;
        if (!ReturnToRoaming()) Start("idle");
    }

    internal bool ReturnToRoaming()
    {
        if (Reachable(Position)) return false;
        start = Position;
        goal = FitRoaming(Position);
        LookToward(goal.X);
        Set("walk", Math.Max(.05, Distance(start, goal) / (ItemCatalog.Shared.WalkSpeed(Species) * Dpi)));
        return true;
    }

    public bool Reachable(PointF point) => Roaming switch
    {
        "bottom" => Math.Abs(point.Y - Ground) < Dpi,
        "nearby" => Distance(point, Home) <= 220.5f * Dpi,
        _ => true
    };

    public void Remember()
    {
        var point = lurePerch ?? (SparrowStartled ? sparrowOrigin : Dragging ? Home :
            fall is not null || State is "fly" or "hop" or "land" ? goal : Position);
        SaveFile.SetPoint(Profile, "perch", FromScreen(point));
        SaveFile.SetPoint(Profile, "anchor", FromScreen(Home));
        BirdNeeds.Write(Profile, Intentions);
    }

    public void PlaceForDisplayChange() => Remember();
    public void LookToward(float x) => Facing = x < Position.X ? -1 : 1;
    public void ChangeRoaming(string value)
    {
        if (value is not ("bottom" or "nearby" or "desktop")) return;
        pending = null; hops = 0;
        Profile["roaming"] = value;
        Home = Fit(value == "bottom" ? new(Position.X, Ground) : Position);
        LandAt(Home, updateAnchor: true);
        Remember();
    }
    public void Recall() { pending = null; hops = 0; LandAt(new(Position.X, Ground), updateAnchor: true); Remember(); }

    private void LandAt(PointF point, bool updateAnchor = false, bool fromDrag = false)
    {
        start = Position; goal = Fit(point); relocate = updateAnchor; dragLanding = fromDrag;
        fall = new BirdFall(Math.Max(0, (goal.Y - Position.Y) / Dpi));
        Set("land", .5);
        if (fall.Settled) { fall = null; Settle(); }
    }

    private void Settle()
    {
        Position = start = goal;
        if (relocate) Home = goal;
        relocate = false;
    }

    public void Start(string action, bool automaticCall = false, bool user = false)
    {
        CancelSparrowStartle();
        pending = null; hops = 0; dragLanding = false;
        if (user && State == "sleep" && action is not ("wake_up" or "pet_happy"))
        {
            Set("wake_up", 1); pending = (action, automaticCall); UserAction = true; return;
        }
        if (user && (State is "hop" or "fly" || fall is not null) && action is not ("look_around" or "pet_happy" or "wake_up"))
        {
            var landing = goal;
            LandAt(new(Position.X, Math.Max(Position.Y, landing.Y)));
            pending = (action, automaticCall); UserAction = true; return;
        }
        fall = null;
        StartCore(action, automaticCall, user);
    }

    private void StartCore(string action, bool automaticCall, bool user)
    {
        start = Position;
        if (action is not ("walk" or "hop" or "fly"))
        {
            Set(action, action switch
            {
                "call" => .8, "pet_happy" or "look_around" => 1.5,
                "neck_extend" or "neck_super_extend" => 1.15,
                "sleep" => 10 + random.NextDouble() * 15, "crouch_down" => .5, "wake_up" or "gift_item" => 1,
                "preen" => 1.8, "idle" or "stare" or "one_leg_stand" => 3 + random.NextDouble() * 4,
                "blink" => .5, _ => 1.1
            });
            AutomaticCall = action == "call" && automaticCall;
            UserAction = user;
            return;
        }
        if (action == "hop")
        {
            if (Species == "sparrow") hops = 1;
            BeginHop(user);
            return;
        }
        goal = Roaming switch
        {
            "desktop" => new(Area.Left + (float)random.NextDouble() * Area.Width, Area.Top + (float)random.NextDouble() * Area.Height),
            "bottom" => new(Position.X + (float)(random.NextDouble() * 2 - 1) * 180 * Dpi, Ground),
            _ => NearbyTarget()
        };
        goal = FitRoaming(goal);
        if (action == "fly")
        {
            float margin = Math.Min(Area.Width / 2f, 46 * Scale);
            goal.X = Math.Clamp(goal.X, Area.Left + margin, Area.Right - margin);
        }
        Facing = goal.X < Position.X ? -1 : 1;
        Set(action == "fly" ? "takeoff" : action, action switch
        {
            "walk" => Math.Max(.05, Distance(start, goal) / (ItemCatalog.Shared.WalkSpeed(Species) * Dpi)),
            "fly" when Species == "sparrow" => .52, _ => .7
        });
        UserAction = user;
    }

    private PointF NearbyTarget()
    {
        var angle = random.NextDouble() * Math.Tau;
        var length = Math.Sqrt(random.NextDouble()) * 220 * Dpi;
        return new(Home.X + (float)(Math.Cos(angle) * length), Home.Y + (float)(Math.Sin(angle) * length));
    }

    private void BeginHop(bool user, bool keepFacing = false)
    {
        start = Position;
        var config = ItemCatalog.Shared.Characters[Species];
        var distance = config.HopStep * Dpi;
        goal = FitRoaming(new(start.X + Facing * distance, start.Y));
        if (!keepFacing && Math.Abs(goal.X - start.X) < distance / 3)
        {
            Facing = -Facing;
            goal = FitRoaming(new(start.X + Facing * distance, start.Y));
        }
        Set("hop", Species == "sparrow" ? .43 : .75); UserAction = user;
    }

    internal bool HopAway(float cursorX)
    {
        var origin = Position;
        var left = FitRoaming(new(origin.X - 44 * Dpi, origin.Y));
        var right = FitRoaming(new(origin.X + 44 * Dpi, origin.Y));
        var target = Math.Abs(left.X - cursorX) >= Math.Abs(right.X - cursorX) ? left : right;
        if (Math.Abs(target.X - cursorX) < Math.Abs(origin.X - cursorX) + 8 * Dpi) return false;
        pending = null; hops = 0;
        start = origin; goal = target;
        LookToward(target.X);
        Set("hop", .75); UserAction = true;
        return true;
    }

    internal void StartSparrowRetreat(float cursorX)
    {
        pending = null; hops = 0; fall = null; dragLanding = false; relocate = false;
        start = Position = sparrowOrigin = FitRoaming(Position);
        var away = start.X == cursorX ? -Facing : start.X < cursorX ? -1 : 1;
        goal = FitRoaming(new(start.X + away * 36 * Dpi, start.Y));
        if ((goal.X - start.X) * away < 5 * Dpi) goal = start;
        sparrowFacing = -away;
        Facing = away;
        Set("sparrow_retreat", .34); UserAction = true;
    }

    internal void CancelSparrowStartle()
    {
        if (!SparrowStartled) return;
        start = goal = Position = FitRoaming(new(Position.X, sparrowOrigin.Y));
        Set("idle", 1.5);
    }

    public void TaskPose(string state, double seconds) { start = goal = Position; Set(state, seconds); TaskDriven = true; }

    public void TaskMove(string state, PointF target, double speed, double minimum = 0)
    {
        start = Position;
        goal = Fit(target);
        if (goal.X != start.X) Facing = goal.X > start.X ? 1 : -1;
        Set(state, Math.Max(1e-6, Math.Max(minimum, Distance(start, goal) / (speed * Dpi))));
        TaskDriven = true;
    }

    public void Follow(PointF target, double speed, double elapsed, bool freeNearby = false)
    {
        var point = freeNearby ? FitLure(target) : FitRoaming(target);
        var distance = Distance(Position, point);
        if (distance < .01) return;
        var fraction = (float)Math.Min(1, speed * Dpi * elapsed / distance);
        if (point.X != Position.X) Facing = point.X > Position.X ? 1 : -1;
        Position = new(Position.X + (point.X - Position.X) * fraction, Position.Y + (point.Y - Position.Y) * fraction);
        start = goal = Position;
    }

    public void Coo(bool longNote)
    {
        Set("coo", CooPhrase.Duration(longNote) + .12);
        LongCoo = longNote;
    }

    public void Drag(PointF cursor)
    {
        pending = null; fall = null;
        Position = Fit(cursor);
        Set("dragged", double.PositiveInfinity);
    }

    public void Release()
    {
        if (!Dragging) return;
        Home = Fit(new(Position.X, Roaming == "bottom" ? Ground : Position.Y + 12 * Dpi));
        LandAt(Home, updateAnchor: true, fromDrag: true);
        Remember();
    }

    private void Set(string state, double length)
    {
        State = state; duration = length; Elapsed = 0; AutomaticCall = UserAction = TaskDriven = false;
    }
    internal static float Distance(PointF first, PointF second) =>
        MathF.Sqrt(MathF.Pow(first.X - second.X, 2) + MathF.Pow(first.Y - second.Y, 2));

    public void Tick(double step, bool autonomous = true)
    {
        if (Dragging) return;
        if (NeedsEnabled) BirdNeeds.Drift(this, step);
        if (fall is not null)
        {
            fall.Advance(step, FallStrength, FallBounce);
            Position = new(goal.X, goal.Y - (float)fall.Height * Dpi);
            if (!fall.Settled) { Elapsed += step; return; }
            fall = null; Elapsed = 0; Settle();
        }
        var previous = Elapsed;
        Elapsed += Math.Clamp(step, 0, .1);
        if (State == "call" && previous < 1d / 8 && Elapsed >= 1d / 8) Sound?.Invoke("call");
        if (State == "pet_happy" && previous < 1d / 6 && Elapsed >= 1d / 6) Sound?.Invoke("pet");
        if (State is "fly" or "takeoff" && previous < .15 && Elapsed >= .15) Sound?.Invoke("flap");
        var t = (float)Math.Clamp(Elapsed / duration, 0, 1);
        var hopping = State is "hop" or "sparrow_retreat" or "sparrow_return";
        if (hopping || State is "walk" or "fly" or "land" or "run" or "fries_escape" or "shiny_excite")
        {
            var hopT = Math.Clamp((t - .15f) / .65f, 0, 1);
            var p = hopping ? hopT : t;
            var u = hopping || State == "fly" ? p * p * (3 - 2 * p) : p;
            var lift = State switch
            {
                "hop" => Math.Min(ItemCatalog.Shared.Characters[Species].HopLift * Dpi, Math.Max(0, start.Y - Ceiling)),
                "sparrow_retreat" or "sparrow_return" => Math.Min(10 * Dpi, Math.Max(0, Math.Min(start.Y, goal.Y) - Ceiling)),
                "fly" => Math.Min(110 * Dpi, Math.Max(0, Math.Min(start.Y, goal.Y) - Ceiling)),
                "shiny_excite" => 14 * Dpi, _ => 0
            };
            Position = Fit(new(start.X + (goal.X - start.X) * u,
                start.Y + (goal.Y - start.Y) * u - lift * MathF.Sin(MathF.PI * p)));
        }
        if (Elapsed < duration || TaskDriven) return;
        if (pending is { } queued && (State is "land" or "wake_up"))
        {
            pending = null; StartCore(queued.Action, queued.AutomaticCall, true); return;
        }
        if (State == "crouch_down") { Set("crouch_hold", 3 + random.NextDouble() * 3); return; }
        if (State == "crouch_hold") { Set("stand_up", .5); return; }
        if (State == "sleep") { Set("wake_up", 1); return; }
        if (State == "neck_extend") { Set("neck_hold", 2.5); return; }
        if (State == "neck_super_extend") { Set("neck_super_hold", 4); return; }
        if (State == "neck_hold") { Set("neck_retract", 1.15); return; }
        if (State == "neck_super_hold") { Set("neck_super_retract", 11d / 8); return; }
        if (State == "takeoff")
        {
            var manual = UserAction;
            var config = ItemCatalog.Shared.Characters[Species];
            Set("fly", Math.Max(config.FlyTime, Distance(start, goal) / (config.FlySpeed * Dpi)));
            UserAction = manual; return;
        }
        if (State == "fly") { var manual = UserAction; LandAt(goal); UserAction = manual; return; }
        if (State == "gift_item" && ReturnToRoaming()) return;
        if (State == "sparrow_retreat")
        {
            Position = goal;
            if (start.Y > Ceiling) Sound?.Invoke("hop_land");
            Facing = sparrowFacing;
            Set("sparrow_peek", .22); UserAction = true; return;
        }
        if (State == "sparrow_peek")
        {
            start = Position; goal = sparrowOrigin;
            Set("sparrow_return", .38); UserAction = true; return;
        }
        if (State == "sparrow_return")
        {
            Position = start = goal = sparrowOrigin;
            if (Position.Y > Ceiling) Sound?.Invoke("hop_land");
            Set("idle", 2); return;
        }
        if (State == "hop")
        {
            if (start.Y > Ceiling) Sound?.Invoke("hop_land");
            if (hops > 0) { hops--; BeginHop(UserAction, keepFacing: Species == "sparrow"); return; }
            if (Species == "sparrow")
            {
                var manual = UserAction;
                Set("hop_stop", .52); UserAction = manual; return;
            }
        }
        if (State is not ("idle" or "stare" or "one_leg_stand") || !autonomous)
        { Set("idle", 1.5 + random.NextDouble() * 3.5); return; }
        ChooseBehavior();
    }

    private void ChooseBehavior()
    {
        if (random.NextDouble() > .2 + Activity * .8) { Set("idle", 4 + random.NextDouble() * 6); return; }
        var config = ItemCatalog.Shared.Characters[Species];
        var day = DateTime.Now.Hour is >= 7 and < 19;
        double Weight((string State, double Weight) entry) => entry.Weight *
            (entry.State == "sleep" && day != config.DayActive ? 4 : 1) * (NeedsEnabled ? BirdNeeds.Weight(this, entry.State) : 1);
        var draw = random.NextDouble() * config.Idle.Sum(Weight);
        var state = config.Idle[^1].State;
        foreach (var entry in config.Idle)
            if ((draw -= Weight(entry)) <= 0) { state = entry.State; break; }
        if (state == "call") state = "blink";
        if (Species == "heron" && random.NextDouble() < .018) state = "neck_super_extend";
        if (state == "hop" && Species == "crow") hops = Math.Min(2, (int)(random.NextDouble() * 3));
        StartCore(state == "takeoff" ? "fly" : state, automaticCall: false, user: false);
    }
}
