namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private const string TrickSpeech = "bird-trick";
    private readonly Dictionary<BirdMotion, (string State, string Key)> motionDialogue = [];
    private double nextAmbientSpeechAt, nextDanceAt, nextRoachAt;
    private string? lastAmbientSpeaker;
    private BubbleFrequency? previousBubbleFrequency;

    private void SyncAmbientSpeech()
    {
        var frequency = AmbientBubbles.Read(Settings);
        if (previousBubbleFrequency == frequency) return;
        previousBubbleFrequency = frequency;
        nextAmbientSpeechAt = activeTime + AmbientBubbles.Delay(frequency, itemRandom);
        nextDanceAt = activeTime + AmbientBubbles.Delay(frequency, itemRandom, dance: true);
    }

    private bool QuietForFlock(BirdSpriteWindow? cooing = null) =>
        !hidden && !measurementMode && !returnPending && activeTime >= Math.Max(userQuietUntil, welcomeQuietUntil) &&
        !settingsVisible && !desktopMenu.IsOpen && birdhouse?.Visible != true && weatherSpeaker is null &&
        items.Lure is null && (cooBird is null || cooBird == cooing) &&
        !birds.Any(b => b.GestureInProgress || b.Speaking || b.Motion.TrickInProgress || b.Motion.State == "call");

    private bool DanceDue => LocalNow().Hour is >= 7 and < 19 &&
        activeTime >= nextDanceAt && SaveFile.Read(Settings, "bubbles", true) &&
        AmbientBubbles.Read(Settings) != BubbleFrequency.Off;

    private bool CanDoTrick(BirdSpriteWindow bird) => bird.Motion.Activity > 0 && !AwaitsFirstMeeting(bird.Motion) &&
        CompanyAvailable(bird.Motion);

    private bool TryAmbientSpeech(BirdMotion motion, string key, BirdSpriteWindow? cooing = null, double minimum = 0,
        string? channel = null)
    {
        SyncAmbientSpeech();
        if (activeTime < nextAmbientSpeechAt || AwaitsFirstMeeting(motion) ||
            (DanceDue && !birds.Any(b => b.Motion.UserAction) && birds.Any(CanDoTrick)) ||
            !QuietForFlock(cooing) || !Speak(motion, key, minimum, priorityOverride: 0, channel: channel)) return false;
        ScheduleAmbientAfter(motion);
        return true;
    }

    private void ScheduleAmbientAfter(BirdMotion motion)
    {
        lastAmbientSpeaker = motion.Id;
        nextAmbientSpeechAt = activeTime + AmbientBubbles.Delay(AmbientBubbles.Read(Settings), itemRandom);
    }

    private void AdvanceRoutineSpeech(bool available)
    {
        if (!available || activeTime < nextAmbientSpeechAt || !QuietForFlock() || !SaveFile.Read(Settings, "bubbles", true)) return;
        var after = motions.FindIndex(m => m.Id == lastAmbientSpeaker) + 1;
        var candidates = Enumerable.Range(0, motions.Count).Select(i => motions[(i + after) % motions.Count]);
        foreach (var motion in candidates.OrderByDescending(HasMotionDialogue))
        {
            if (AwaitsFirstMeeting(motion) || Window(motion) is not { Visible: true } bird || bird == menuBird ||
                motion.UserAction || motion.TaskDriven || activeTime < motion.BusyUntil) continue;
            var key = HasMotionDialogue(motion) ? motionDialogue[motion].Key
                : CompanyAvailable(motion) ? motion.State == "stare" ? "stare" :
                    motion.Species == "sparrow" && itemRandom.Next(4) == 0 ? "reflection" : "idle" : null;
            if (key is null || !Speak(motion, key, priorityOverride: 0)) continue;
            motionDialogue.Remove(motion);
            ScheduleAmbientAfter(motion);
            break;
        }
        bool HasMotionDialogue(BirdMotion motion) =>
            motionDialogue.TryGetValue(motion, out var entry) && entry.State == motion.State;
    }

    private void SpeakRoach(BirdMotion motion)
    {
        if (!motion.UserAction || weatherSpeaker is not null || Window(motion) is not { } bird) return;
        Speak(motion, "roach_start", channel: TrickSpeech);
    }

    private static void CancelTrick(BirdSpriteWindow bird)
    {
        bird.Motion.CancelTrick();
        if (bird.InSpeechChannel(TrickSpeech)) bird.ClearSpeech();
    }

    private void AdvanceTricks(bool available)
    {
        SyncAmbientSpeech();
        if (nextRoachAt == 0) nextRoachAt = activeTime + AmbientBubbles.Delay(BubbleFrequency.Normal, itemRandom, dance: true);
        if (!available || LocalNow().Hour is < 7 or >= 19 || !QuietForFlock() ||
            birds.Any(b => b.Motion.UserAction)) return;
        if (!DanceDue && activeTime < nextRoachAt) return;
        var candidates = birds.Where(CanDoTrick).ToArray();
        if (DanceDue && candidates.Length > 0)
        {
            var bird = candidates[itemRandom.Next(candidates.Length)];
            if (bird.Speak(T("67！", "67!"), BirdTricks.DanceDuration, priority: 1, channel: TrickSpeech))
            {
                bird.Motion.Start(BirdTricks.SixSeven);
                nextDanceAt = activeTime + AmbientBubbles.Delay(AmbientBubbles.Read(Settings), itemRandom, dance: true);
                return;
            }
        }
        if (activeTime < nextRoachAt || candidates.FirstOrDefault(b => b.Motion.Species == "heron" && b.Motion.Roaming == "desktop") is not { } heron) return;
        const string cue = "roach_start";
        TryAmbientSpeech(heron.Motion, cue, channel: TrickSpeech);
        heron.Motion.Start(BirdTricks.Roach);
        nextRoachAt = activeTime + AmbientBubbles.Delay(BubbleFrequency.Normal, itemRandom, dance: true);
    }
}
