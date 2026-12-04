using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private ItemWindow? lureWindow;
    private PointF lureOffset;
    private Rectangle lureScreen;
    private const string ShineStory = "shiny-story";

    private bool StartShineJoke(BirdMotion motion, BirdItems.Drop item)
    {
        if (motion.Species != "crow" ||
            (bubbleProgress.Heard("crow", "crow/shiny_delight/1") && itemRandom.Next(4) != 0)) return false;
        return item.Ambient ? TryAmbientSpeech(motion, "shiny_drama", channel: ShineStory)
            : Speak(motion, "shiny_drama", channel: ShineStory);
    }

    private void FinishShineJoke(BirdMotion motion, BirdItems.Drop item)
    {
        if (Window(motion) is not { } bird || !bird.HasPresented(ShineStory) ||
            item.Ambient && AmbientBubbles.Read(Settings) == BubbleFrequency.Off) return;
        Speak(motion, "shiny_delight", priorityOverride: bird.SpeechPriority, channel: ShineStory);
    }

    private void CancelStories()
    {
        ClearContextGreeting(ContextGreetings.Kind.Nightmare);
        foreach (var bird in birds)
            if (bird.InSpeechChannel(ShineStory) || bird.InSpeechChannel(GreetingPreviewChannel)) bird.ClearSpeech();
    }

    private bool SaveCollectionOrder(string[] order)
    {
        var previous = Settings["collectionOrder"]?.DeepClone();
        Settings["collectionOrder"] = new JsonArray(order.Select(id => (JsonNode?)JsonValue.Create(id)).ToArray());
        if (Save()) return true;
        Settings["collectionOrder"] = previous;
        return false;
    }

    private void DropNear(BirdSpriteWindow bird, string kind)
    {
        StopPetChase();
        CancelStories();
        CancelWeatherReply();
        CancelTrick(bird);
        userQuietUntil = activeTime + 3;
        bird.FinishGesture(true);
        if (items.SpawnNear(bird.Motion, kind, motions, activeTime) is not null)
            RenderItems(clock.Elapsed.TotalSeconds);
    }

    private void Interrupt(BirdSpriteWindow bird, bool clearClicks = true)
    {
        StopPetChase(bird);
        CancelStories();
        CancelWeatherReply();
        bird.Motion.CancelTrick();
        if (clearClicks) ResetClickBurst(bird.Motion);
        userQuietUntil = activeTime + 3;
        items.Interrupt(bird.Motion, activeTime);
        company.Cancel(bird.Motion.Id);
        delayed.Remove(bird.Motion.Id);
        motionDialogue.Remove(bird.Motion);
        sparrowReplies.Remove(bird.Motion.Id);
        bird.Motion.CancelSparrowStartle();
        bird.ClearSpeech();
        StopVoice(bird);
    }

    private void ClearItemWindows()
    {
        items.CancelLure();
        DisposeLureWindow();
        foreach (var window in itemWindows.Values) window.Dispose();
        itemWindows.Clear();
    }

    private void RenderItems(double now)
    {
        RenderLure(now);
        RefreshGiftButtons();
        foreach (var bird in birds) bird.Carried = null;
        if (items.Drops.Count == 0 && items.Gifts.Count == 0 && itemWindows.Count == 0) return;
        paintedItems.Clear();
        foreach (var item in items.Drops)
        {
            if (item.Carrier is { } carrier && Window(carrier) is { } bird) bird.Carried = item.Art;
            else Present(item.Id, item.Art, item.Position, item.Shiny, gift: false);
        }
        foreach (var gift in items.Gifts) Present(gift.Id, gift.Kind, gift.Position, shiny: true, gift: true);
        if (paintedItems.Count != itemWindows.Count)
            foreach (var stale in itemWindows.Keys.Where(key => !paintedItems.Contains(key)).ToArray())
            {
                itemWindows[stale].Dispose(); itemWindows.Remove(stale);
            }

        void Present(int id, string kind, PointF position, bool shiny, bool gift)
        {
            if (!itemWindows.TryGetValue(id, out var window))
            {
                Action? collect = gift && !measurementMode ? () => items.ReceiveGift(id) : null;
                window = new(kind, shiny, display.Dpi, SaveFile.Read(Settings, "alwaysOnTop", true), collect);
                itemWindows.Add(id, window);
            }
            paintedItems.Add(id);
            window.Present(position, now);
        }
    }

    private void PrepareFries(BirdSpriteWindow near)
    {
        if (!birds.Contains(near) || !items.PrepareLure(near.Motion)) return;
        StopPetChase();
        CancelStories();
        CancelWeatherReply();
        CancelTrick(near);
        lureScreen = Screen.AllScreens.FirstOrDefault(screen => screen.DeviceName == display.Name)?.Bounds ?? display.Area;
        userQuietUntil = activeTime + 3;
        if (hidden) ShowBirds(); else RenderLure(clock.Elapsed.TotalSeconds);
    }

    private void RenderLure(double now)
    {
        if (items.Lure is not { } lure) { DisposeLureWindow(); return; }
        if (lureWindow is null)
        {
            var window = lureWindow = new ItemWindow("lure-fries", false, display.Dpi, SaveFile.Read(Settings, "alwaysOnTop", true),
                null, draggable: true) { AccessibleName = T("可拖动的薯条", "可拖曳的薯條", "Draggable fry") };
            window.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Right) { CancelFries(); return; }
                if (e.Button != MouseButtons.Left || !items.GrabLure()) return;
                var cursor = window.PointToScreen(e.Location);
                lureOffset = new(lure.Position.X - cursor.X, lure.Position.Y - cursor.Y);
                window.Capture = true;
            };
            window.MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) FinishFries(window.PointToScreen(e.Location)); };
            window.MouseCaptureChanged += (_, _) =>
            {
                if (!window.Capture && items.Lure?.Held == true && (Control.MouseButtons & MouseButtons.Left) != 0) CancelFries();
            };
            window.CancelDrag += () => { if (items.Lure?.Held == true) CancelFries(); };
        }
        lureWindow.Present(lure.Position, now);
    }

    // The chip is a non-activating layered window. When the mouse moves faster
    // than it can follow, poll only during a drag started on the chip itself.
    private void TrackFries()
    {
        if (items.Lure?.Held != true) return;
        var buttons = Control.MouseButtons;
        if ((buttons & MouseButtons.Right) != 0) { CancelFries(); return; }
        if ((buttons & MouseButtons.Left) == 0) { FinishFries(Cursor.Position); return; }
        var cursor = Cursor.Position;
        var area = display.Area;
        items.MoveLure(new(Math.Clamp(cursor.X + lureOffset.X, area.Left, area.Right - 1),
            Math.Clamp(cursor.Y + lureOffset.Y, area.Top, area.Bottom - 1)));
    }

    private void FinishFries(Point cursor)
    {
        if (items.Lure?.Held != true) return;
        if (lureScreen.Contains(cursor)) items.DropLure(new(cursor.X, cursor.Y), activeTime, motions);
        else items.CancelLure();
        if (lureWindow is { } window) window.Capture = false;
        userQuietUntil = activeTime + 3;
    }

    private void CancelFries()
    {
        items.CancelLure();
        if (lureWindow is { } window) window.Capture = false;
    }

    private void DisposeLureWindow()
    {
        if (lureWindow is not { } window) return;
        lureWindow = null;
        window.Capture = false;
        window.Dispose();
    }
}
