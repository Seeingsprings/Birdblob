using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed class BirdMotion
{
    private const float RoachSpeed = 1100;
    private const double RoachCornerPause = .2;
    private const double PetPoseDuration = 1.5;
    private readonly Random random;
    private readonly (Rectangle Up, Rectangle Down) roachFootprints;
    private PointF start, goal;
    private double duration;
    private double? scritchPoseStart;
    private BirdFall? fall;
    private (string Action, bool AutomaticCall)? pending;
    private int hops;
    private PointF sparrowOrigin;
    private int sparrowFacing;
    private bool relocate, dragLanding, petChimePending;
    private PointF? lurePerch;
    private PointF? roachPerch;
    private double roachRunTime;
    private bool roachUp, departingRoach;
    public JsonObject Profile { get; }
    public string Id => SaveFile.Read(Profile, "id", "");
    public string Species => SaveFile.Read(Profile, "species", "crow");
    public string Roaming => Focused ? "bottom" : SaveFile.Read(Profile, "roaming", "nearby");
    internal bool Focused { get; private set; }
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
    internal const double DefaultFallBounce = 1;
    public double FallBounce { get; set; } = DefaultFallBounce;
    public bool NeedsEnabled { get; set; }
    public double[] Intentions { get; }
    public bool SparrowStartled => State is "sparrow_retreat" or "sparrow_peek" or "sparrow_return";
    internal const string PointerAvoidanceState = "pointer_avoidance";
    internal double PointerNearbyFor { get; set; }
    internal double CaretNearbyFor { get; set; }
    internal double PointerAvoidanceReadyAt { get; set; }
    public bool TrickInProgress => BirdTricks.Is(State) || (pending is { } queued && BirdTricks.Is(queued.Action));
    private bool InScritchPose => State == "pet_happy" && scritchPoseStart is { } since && Elapsed - since < ScritchPose.Duration;
    internal string SpriteState => InScritchPose ? ScritchPose.Key : State == BirdTricks.Roach && !roachUp ? BirdTricks.RoachDown :
        State == PointerAvoidanceState ? "walk" : State;
    internal double SpriteElapsed => InScritchPose ? Elapsed - scritchPoseStart!.Value : Elapsed;
    internal bool AtRoachCorner => State == BirdTricks.Roach && Elapsed >= roachRunTime;
    internal bool RoachBottomParked { get; private set; }
    public bool Airborne => fall is not null || State is "hop" or "fly" or "takeoff" or "land" or "sparrow_retreat" or "sparrow_return";
    public bool DragLanding => dragLanding;
    public void ClearDragLanding() => dragLanding = false;
    public event Action<string>? Sound;

    public BirdMotion(JsonObject profile, DisplayTarget screen, int logicalScale, PointF fallback, Random random,
        (Rectangle Up, Rectangle Down) roachFootprints = default)
    {
        Profile = profile; Area = screen.Area; Dpi = screen.Dpi; this.random = random;
        this.roachFootprints = roachFootprints;
        Scale = Math.Max(1, (int)Math.Round(logicalScale * Dpi));
        var saved = SaveFile.Point(profile, "perch");
        Position = Fit(ToScreen(saved ?? fallback));
        Home = Fit(ToScreen(SaveFile.Point(profile, "anchor") ?? saved ?? fallback));
        if (Roaming == "bottom") Position = new(Position.X, Ground);
        Intentions = BirdNeeds.Read(profile, Species);
        duration = 2 + random.NextDouble() * 3;
    }

    private float Ground => Area.Bottom - 15 * Dpi;
    private float Ceiling => Math.Min(Ground, Area.Top + (85 + BirdOutfits.Headroom(Species)) * Scale + 8 * Dpi);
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
        if (RoachBottomParked || Reachable(Position)) return false;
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
        BirdNeeds.Write(Profile, Intentions);
        if (Focused) return;
        var point = roachPerch ?? lurePerch ?? (SparrowStartled ? sparrowOrigin : Dragging ? Home :
            fall is not null || State is "fly" or "hop" or "land" ? goal : Position);
        SaveFile.SetPoint(Profile, "perch", FromScreen(point));
        SaveFile.SetPoint(Profile, "anchor", FromScreen(Home));
    }

    internal void SetFocused(bool value, bool remember = true)
    {
        if (Focused == value) return;
        if (value && remember) Remember();
        Focused = value;
        if (value) { ParkForFocus(); return; }
        var saved = SaveFile.Point(Profile, "perch");
        Position = Fit(ToScreen(saved ?? FromScreen(Home)));
        if (Roaming == "bottom") Position = new(Position.X, Ground);
        Home = Fit(ToScreen(SaveFile.Point(Profile, "anchor") ?? saved ?? FromScreen(Position)));
        start = goal = Position;
        pending = null; hops = 0; fall = null;
        Set("idle", 3);
    }

    private void ParkForFocus()
    {
        CancelTrick();
        RoachBottomParked = departingRoach = dragLanding = false;
        pending = null; hops = 0; fall = null; relocate = false;
        Position = start = goal = Fit(new(Position.X, Ground));
        Set("idle", 3);
    }

    public void PlaceForDisplayChange() => Remember();

    internal void RestoreRoachParking(BirdMotion previous)
    {
        if (!previous.RoachBottomParked || Roaming != "bottom") return;
        Position = start = goal = Scale == previous.Scale ? previous.Position : Fit(previous.Position);
        Facing = previous.Facing;
        RoachBottomParked = !Reachable(Position);
        departingRoach = Fit(Position) != Position;
    }

    public void LookToward(float x) => Facing = x < Position.X ? -1 : 1;
    public void ChangeRoaming(string value)
    {
        if (Focused || value is not ("bottom" or "nearby" or "desktop")) return;
        CancelTrick();
        RoachBottomParked = false;
        pending = null; hops = 0;
        Profile["roaming"] = value;
        Home = Fit(value == "bottom" ? new(Position.X, Ground) : Position);
        LandAt(Home, updateAnchor: true);
        Remember();
    }
    public void Recall()
    {
        CancelTrick();
        RoachBottomParked = false;
        pending = null; hops = 0; LandAt(new(Position.X, Ground), updateAnchor: true); Remember();
    }

    private void LandAt(PointF point, bool updateAnchor = false, bool fromDrag = false)
    {
        departingRoach = false;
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
        if (BirdTricks.Is(action) && !BirdTricks.CanPerform(Species, action)) return;
        if (action == BirdTricks.Roach && (!user ||
            !CanFitRoach(roachFootprints.Up) || !CanFitRoach(roachFootprints.Down))) return;
        if (roachPerch is not null) CancelTrick();
        CancelSparrowStartle();
        pending = null; hops = 0; dragLanding = false;
        if (user && State == "sleep" && action is not ("wake_up" or "pet_happy"))
        {
            Set("wake_up", 1); pending = (action, automaticCall); UserAction = true; return;
        }
        if (user && (State is "hop" or "fly" || fall is not null || BirdTricks.Is(action) && Airborne) &&
            action is not ("look_around" or "pet_happy" or "wake_up"))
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
        if (action == BirdTricks.Roach) { BeginRoach(user); return; }
        if (action == BirdTricks.SixSeven)
        {
            goal = start;
            Set(action, BirdTricks.DanceDuration);
            UserAction = user;
            return;
        }
        if (action is not ("walk" or "hop" or "fly"))
        {
            Set(action, action switch
            {
                "call" => .8, "pet_happy" => PetPoseDuration, "look_around" => 1.5,
                "neck_extend" or "neck_super_extend" => 1.15,
                "sleep" => 10 + random.NextDouble() * 15, "crouch_down" => .5, "wake_up" or "gift_item" => 1,
                "preen" => 1.8, "idle" or "stare" or "one_leg_stand" => 3 + random.NextDouble() * 4,
                "blink" => .5, _ => 1.1
            });
            AutomaticCall = action == "call" && automaticCall;
            UserAction = user;
            return;
        }
        if (RoachBottomParked)
        {
            if (!user) { Set("idle", 2); return; }
            RoachBottomParked = false;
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

    public bool CancelTrick()
    {
        if (!TrickInProgress) return false;
        if (pending is { } queued && BirdTricks.Is(queued.Action)) pending = null;
        if (State == BirdTricks.Roach) StopRoach();
        else if (State == BirdTricks.SixSeven)
        {
            start = goal = Position;
            Set("idle", 2);
        }
        return true;
    }

    private bool CanFitRoach(Rectangle bounds) => !bounds.IsEmpty &&
        bounds.Width * Scale < Area.Width && bounds.Height * Scale < Area.Height;

    private void BeginRoach(bool user)
    {
        RoachBottomParked = false;
        departingRoach = false;
        roachPerch = start = Position;
        var towardLeft = start.X >= Area.Left + Area.Width / 2f;
        roachUp = start.Y >= Area.Top + Area.Height / 2f;
        var footprint = roachUp ? roachFootprints.Up : roachFootprints.Down;
        Facing = towardLeft ? -1 : 1;
        // The bounds are relative to the sprite's anchor, so flip the x edges along with the atlas.
        goal = new(towardLeft ? Area.Left + footprint.Right * Scale : Area.Right - footprint.Right * Scale,
            roachUp ? Area.Top - footprint.Top * Scale : Area.Bottom - footprint.Bottom * Scale);
        roachRunTime = Math.Max(.01, Distance(start, goal) / (RoachSpeed * Dpi));
        Set(BirdTricks.Roach, roachRunTime + RoachCornerPause);
        UserAction = user;
    }

    private void AdvanceRoach()
    {
        var t = (float)Math.Min(1, Elapsed / roachRunTime);
        Position = t >= 1 ? goal : new(start.X + (goal.X - start.X) * t, start.Y + (goal.Y - start.Y) * t);
        if (Elapsed >= duration) StopRoach();
    }

    private void StopRoach()
    {
        roachPerch = null;
        Home = FitLure(Position);
        start = goal = Position;
        RoachBottomParked = Roaming == "bottom" && !Reachable(Position);
        departingRoach = Fit(Position) != Position;
        Set("idle", 2);
        Remember();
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
        if (RoachBottomParked) return false;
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

    internal void StepAwayFromPointer(PointF target, bool caret = false)
    {
        start = Position;
        goal = target;
        LookToward(target.X);
        Set(PointerAvoidanceState, Math.Clamp(Distance(start, goal) / ((caret ? 220 : 135) * Dpi), .35, caret ? 2.2 : .8));
    }

    internal void CancelPointerAvoidance()
    {
        PointerNearbyFor = CaretNearbyFor = 0;
        if (State == PointerAvoidanceState) Set("idle", 2);
    }

    public void Follow(PointF target, double speed, double elapsed, bool freeNearby = false)
    {
        if (RoachBottomParked) return;
        var point = freeNearby ? FitLure(target) : FitRoaming(target);
        var distance = Distance(Position, point);
        if (distance < .01) return;
        var fraction = (float)Math.Min(1, speed * Dpi * elapsed / distance);
        if (point.X != Position.X) Facing = point.X > Position.X ? 1 : -1;
        Position = new(Position.X + (point.X - Position.X) * fraction, Position.Y + (point.Y - Position.Y) * fraction);
        if (departingRoach && Fit(Position) == Position) departingRoach = false;
        start = goal = Position;
    }

    public void Coo(bool longNote)
    {
        Set("coo", CooPhrase.Duration(longNote) + .12);
        LongCoo = longNote;
    }

    internal void Scritches(bool playPetSound = false, bool longHold = false)
    {
        if (State != "pet_happy") Start("pet_happy", user: true);
        petChimePending = false;
        duration = Elapsed + PetPoseDuration;
        if (longHold && Species is "crow" or "dove") scritchPoseStart = Elapsed;
        Sound?.Invoke(playPetSound ? "pet" : "pet-hum");
    }

    public void Drag(PointF cursor)
    {
        if (roachPerch is not null) CancelTrick();
        RoachBottomParked = departingRoach = false;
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
        scritchPoseStart = null;
        petChimePending = state == "pet_happy";
    }
    internal static float Distance(PointF first, PointF second) =>
        MathF.Sqrt(MathF.Pow(first.X - second.X, 2) + MathF.Pow(first.Y - second.Y, 2));

    public void Tick(double step, bool autonomous = true)
    {
        if (Dragging) return;
        if (Focused && (State == "idle" && !Reachable(Position) || RoachBottomParked)) ParkForFocus();
        if (NeedsEnabled && !Focused) BirdNeeds.Drift(this, step);
        if (fall is not null)
        {
            fall.Advance(step, FallStrength, FallBounce);
            Position = new(goal.X, goal.Y - (float)fall.Height * Dpi);
            if (!fall.Settled) { Elapsed += step; return; }
            fall = null; Elapsed = 0; Settle();
        }
        var previous = Elapsed;
        Elapsed += Math.Clamp(step, 0, .1);
        if (State == BirdTricks.Roach) { AdvanceRoach(); return; }
        if (State == "call" && previous < 1d / 8 && Elapsed >= 1d / 8) Sound?.Invoke("call");
        if (petChimePending && Elapsed >= 1d / 6)
        {
            petChimePending = false;
            Sound?.Invoke("pet");
        }
        if (State is "fly" or "takeoff" && previous < .15 && Elapsed >= .15) Sound?.Invoke("flap");
        var t = (float)Math.Clamp(Elapsed / duration, 0, 1);
        var hopping = State is "hop" or "sparrow_retreat" or "sparrow_return";
        if (hopping || State is "walk" or "fly" or "land" or "run" or "fries_escape" or "shiny_excite" or PointerAvoidanceState)
        {
            var hopT = Math.Clamp((t - .15f) / .65f, 0, 1);
            var p = hopping ? hopT : t;
            var u = hopping || State is "fly" or PointerAvoidanceState ? p * p * (3 - 2 * p) : p;
            var lift = State switch
            {
                "hop" => Math.Min(ItemCatalog.Shared.Characters[Species].HopLift * Dpi, Math.Max(0, start.Y - Ceiling)),
                "sparrow_retreat" or "sparrow_return" => Math.Min(10 * Dpi, Math.Max(0, Math.Min(start.Y, goal.Y) - Ceiling)),
                "fly" => Math.Min(110 * Dpi, Math.Max(0, Math.Min(start.Y, goal.Y) - Ceiling)),
                "shiny_excite" => 14 * Dpi, _ => 0
            };
            var point = new PointF(start.X + (goal.X - start.X) * u,
                start.Y + (goal.Y - start.Y) * u - lift * MathF.Sin(MathF.PI * p));
            var fitted = Fit(point);
            // The corner can sit outside the usual roaming margins. Walk away from it without snapping to them.
            Position = departingRoach && t < 1
                ? new(Math.Clamp(point.X, Math.Min(start.X, fitted.X), Math.Max(start.X, fitted.X)),
                    Math.Clamp(point.Y, Math.Min(start.Y, fitted.Y), Math.Max(start.Y, fitted.Y)))
                : fitted;
            if (departingRoach && Position == fitted) departingRoach = false;
        }
        if (Elapsed < duration || TaskDriven) return;
        if (pending is { } queued && (State is "land" or "wake_up"))
        {
            pending = null; StartCore(queued.Action, queued.AutomaticCall, true); return;
        }
        if (State == "crouch_down") { Set("crouch_hold", 3 + random.NextDouble() * 3); return; }
        if (State == "crouch_hold") { Set("stand_up", .5); return; }
        if (State == "sleep") { Set("wake_up", 1); return; }
        if (State is "neck_extend" or "neck_super_extend" or "neck_hold" or "neck_super_hold")
        {
            var manual = UserAction;
            var (next, length) = State switch
            {
                "neck_extend" => ("neck_hold", 2.5), "neck_super_extend" => ("neck_super_hold", 4d),
                "neck_hold" => ("neck_retract", 1.15), _ => ("neck_super_retract", 11d / 8)
            };
            Set(next, length); UserAction = manual; return;
        }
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
        if (Focused)
        {
            StartCore(random.Next(5) switch { 0 => "preen", 1 => "blink", _ => "idle" }, automaticCall: false, user: false);
            return;
        }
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
