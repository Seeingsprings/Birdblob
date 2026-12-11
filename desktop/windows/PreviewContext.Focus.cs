namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private bool focusMode;
    private const string IntroTip = "tip/intro", PetTip = "tip/pet";

    private void SetFocusMode(bool value)
    {
        if (focusMode == value) return;
        focusMode = value;
        StopPetChase();
        StopAllVoices();
        items.SuspendAutomatic(activeTime);
        company.Hide();
        pendingCalendar = null;
        delayed.Clear();
        sparrowReplies.Clear();
        motionDialogue.Clear();
        foreach (var bird in birds)
        {
            bird.FinishGesture(true);
            bird.CancelPetReply();
            bird.ClearSpeech();
            ResetClickBurst(bird.Motion);
            company.Cancel(bird.Motion.Id);
            bird.Motion.SetFocused(value);
        }
        ambient.Clear();
        previousBubbleFrequency = null;
        userQuietUntil = activeTime + 5;
        SaveCheckpoint();
        RenderItems(clock.Elapsed.TotalSeconds);
    }

    private void AdvanceTips(bool available)
    {
        if (!available || measurementMode || hidden || focusMode || settingsVisible || birdhouse?.Visible == true ||
            !SaveFile.Read(Settings, "bubbles", true) || cooBird is not null || items.Lure is not null ||
            birds.Any(b => b.Speaking || b.Motion.TrickInProgress)) return;
        var pet = petMode && !SaveFile.Read(data, "petTipSeen", false);
        if (!pet && (!SaveFile.Read(data, "introTipPending", false) || motions.Any(AwaitsFirstMeeting))) return;
        var bird = (pet ? birds.FirstOrDefault(b => b.OnBody(Cursor.Position) && CompanyAvailable(b.Motion)) : null)
            ?? birds.FirstOrDefault(b => CompanyAvailable(b.Motion));
        if (bird is null) return;
        var text = TipLine(pet);
        var id = pet ? PetTip : IntroTip;
        bird.Speak(text, SpeechSeconds(text), priority: 0, id: id, channel: id, wrapped: true);
    }

    private string TipLine(bool pet) => pet ? T("按住 3 秒，或快速点三下。", "Hold for 3 seconds, or tap three times.")
        : T("右键我，可以喂食、摸摸。", "Right-click me to feed or pet me.");

    private bool RecordTip(string id)
    {
        if (id == IntroTip) data.Remove("introTipPending");
        else if (id == PetTip) data["petTipSeen"] = true;
        else return false;
        Save(report: false);
        return true;
    }
}
