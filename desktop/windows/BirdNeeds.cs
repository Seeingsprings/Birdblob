using System.Globalization;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal static class BirdNeeds
{
    public static readonly string[] Keys = ["food", "closeness", "exploration", "rest"];
    private static readonly Dictionary<string, double[]> Baselines = new()
    {
        ["crow"] = [.45, .4, .75, .25], ["heron"] = [.5, .3, .4, .6],
        ["gull"] = [.65, .35, .7, .3], ["dove"] = [.4, .45, .35, .45],
        ["sparrow"] = [.48, .42, .72, .30]
    };
    public static double[] Base(string species) => [.. Baselines[species]];
    public static double[] Read(JsonObject profile, string species)
    {
        var values = Base(species);
        for (var i = 0; i < Keys.Length; i++) values[i] = Math.Clamp(SaveFile.Read(profile["intentions"], Keys[i], values[i]), 0, 1);
        return values;
    }
    public static void Write(JsonObject profile, double[] values)
    {
        if (profile["intentions"] is not JsonObject intentions) profile["intentions"] = intentions = new();
        for (var i = 0; i < Keys.Length; i++) intentions[Keys[i]] = values[i];
    }
    public static void Drift(BirdMotion bird, double elapsed)
    {
        var source = Baselines[bird.Species];
        var values = bird.Intentions;
        for (var i = 0; i < Keys.Length; i++)
            values[i] = Math.Clamp(values[i] + (source[i] - values[i]) * elapsed / 180, 0, 1);
        if (bird.State is "walk" or "fly" or "hop") values[3] = Math.Min(1, values[3] + elapsed * .002);
        if (bird.State is "sleep" or "crouch_hold") values[3] = Math.Max(0, values[3] - elapsed * .018);
    }
    public static double Weight(BirdMotion bird, string state) => state switch
    {
        "sleep" or "crouch_down" => .8 + .4 * bird.Intentions[3],
        "walk" or "takeoff" or "neck_extend" or "neck_super_extend" => .8 + .4 * bird.Intentions[2],
        _ => 1
    };
    public static bool Interested(BirdMotion bird, int key) => bird.Intentions[key] >= Math.Max(.2, Baselines[bird.Species][key] * .75);
}

internal sealed class Companionship
{
    private static readonly string[] Reminders = ["care_water", "care_stretch", "care_eyes"];
    private readonly Dictionary<string, (int Key, bool User, bool Interested)> actions = [];
    private readonly Dictionary<(string Bird, int Key), double> requests = [], feedbackCooldown = [];
    private readonly Dictionary<string, (string Event, double Expires)> feedback = [];
    private readonly Dictionary<string, string> lastSpeakerSpecies = [];
    private double needsClock, nextRequest = 60, careClock, nextCare = 1800, pendingCare, nextGreetingCheck, nextScheduledAt;
    private string? lastRequestBird;

    public void Begin(BirdMotion bird, int key, bool user)
    {
        if (bird.NeedsEnabled) actions[bird.Id] = (key, user, BirdNeeds.Interested(bird, key));
    }

    public void Complete(BirdMotion bird, int key, bool? source = null)
    {
        if (!bird.NeedsEnabled) return;
        var matches = actions.TryGetValue(bird.Id, out var action) && action.Key == key;
        if (!matches && source is null) return;
        actions.Remove(bird.Id);
        var wanted = matches ? action.Interested : BirdNeeds.Interested(bird, key);
        bird.Intentions[key] = Math.Max(0, bird.Intentions[key] - .45);
        var token = (bird.Id, key);
        if (!wanted || needsClock < feedbackCooldown.GetValueOrDefault(token)) return;
        feedback[bird.Id] = ($"{((source ?? action.User) ? "thanks" : "content")}_{BirdNeeds.Keys[key]}", needsClock + 20);
        feedbackCooldown[token] = needsClock + 60;
    }

    public void Cancel(string id)
    {
        actions.Remove(id);
        feedback.Remove(id);
    }

    public void Forget(string id)
    {
        Cancel(id);
        foreach (var key in requests.Keys.Where(key => key.Bird == id).ToArray()) requests.Remove(key);
        foreach (var key in feedbackCooldown.Keys.Where(key => key.Bird == id).ToArray()) feedbackCooldown.Remove(key);
    }

    public void ResetNeeds()
    {
        actions.Clear(); requests.Clear(); feedback.Clear(); feedbackCooldown.Clear();
        needsClock = 0; nextRequest = 60; lastRequestBird = null;
    }

    public void ClearFeedback() { feedback.Clear(); }
    public void Hide() { ClearFeedback(); pendingCare = 0; }

    public void BubblesOff() { careClock = 0; nextCare = 1800; pendingCare = 0; ClearFeedback(); }

    public void Advance(double elapsed, double now, IReadOnlyList<BirdMotion> birds, bool needs, bool bubbles,
        Func<BirdMotion, bool> available, Func<BirdMotion, string, double, bool> say, Func<DateTime> date,
        JsonObject save, Func<string, string, bool> hasUnheard, Action checkpoint,
        Func<BirdMotion, DateOnly, bool>? weekday = null, Func<DateTime, bool>? contextual = null)
    {
        if (!bubbles) BubblesOff();
        else
        {
            careClock += elapsed;
            if (careClock >= nextCare)
            {
                pendingCare = careClock + 120;
                nextCare = careClock + 1800;
            }
            if (pendingCare > 0)
            {
                if (careClock >= pendingCare) pendingCare = 0;
                else if (now >= nextScheduledAt && SendScheduled(Reminders[Math.Clamp(SaveFile.Read(save, "nextCareTopic", 0), 0, Reminders.Length - 1)], 0))
                {
                    pendingCare = 0; nextCare = careClock + 1800;
                    save["nextCareTopic"] = (Math.Clamp(SaveFile.Read(save, "nextCareTopic", 0), 0, Reminders.Length - 1) + 1) % Reminders.Length;
                }
            }
        }
        if (bubbles && now >= nextGreetingCheck && now >= nextScheduledAt)
        {
            nextGreetingCheck = now + 1;
            var local = date();
            if (contextual?.Invoke(local) == true) nextScheduledAt = now + 30;
            if (now >= nextScheduledAt && Window(local) is { } greeting)
            {
                var prior = SaveFile.Read(save["greetings"], greeting.Kind, "");
                var alreadyGreeted = string.CompareOrdinal(prior, greeting.Key) >= 0 || birds.Any(bird =>
                    string.CompareOrdinal(SaveFile.Read(bird.Profile["greetings"], greeting.Kind, ""), greeting.Key) >= 0);
                if (!alreadyGreeted && SendScheduled(greeting.Kind, 0))
                {
                    if (save["greetings"] is not JsonObject marks) save["greetings"] = marks = new();
                    marks[greeting.Kind] = greeting.Key;
                    checkpoint();
                }
            }
            var today = DateOnly.FromDateTime(local);
            if (now >= nextScheduledAt && weekday is not null && local.Hour >= 7 && !CompanionCalendar.Greeted(save, today))
            {
                foreach (var bird in birds.Where(available)
                    .OrderByDescending(b => CompanionCalendar.Milestone(CompanionCalendar.Day(b.Profile, today)))
                    .ThenBy(b => (Array.IndexOf(SaveFile.Species, b.Species) + today.DayNumber) % SaveFile.Species.Length))
                {
                    if (!weekday(bird, today)) continue;
                    nextScheduledAt = now + 30;
                    break;
                }
            }
        }
        if (!needs) return;
        needsClock += elapsed;
        if (!bubbles) { feedback.Clear(); nextRequest = Math.Max(nextRequest, needsClock + 60); return; }
        if (feedback.Count > 0)
            foreach (var (id, entry) in feedback.ToArray())
            {
                var bird = birds.FirstOrDefault(b => b.Id == id);
                if (bird is null || needsClock >= entry.Expires) { feedback.Remove(id); continue; }
                if (available(bird) && say(bird, entry.Event, 2.5)) { feedback.Remove(id); return; }
            }
        if (needsClock < nextRequest) return;
        var start = After(birds, lastRequestBird);
        for (var i = 0; i < birds.Count; i++)
        {
            var bird = birds[(start + i) % birds.Count];
            if (!available(bird)) continue;
            var best = -1; var missing = false;
            for (var key = 0; key < BirdNeeds.Keys.Length; key++)
            {
                if (!BirdNeeds.Interested(bird, key) || requests.GetValueOrDefault((bird.Id, key)) > needsClock) continue;
                var unheard = hasUnheard(bird.Species, "needs_" + BirdNeeds.Keys[key]);
                if (best < 0 || (unheard && !missing) || (unheard == missing && bird.Intentions[key] > bird.Intentions[best]))
                    (best, missing) = (key, unheard);
            }
            if (best < 0 || !say(bird, "needs_" + BirdNeeds.Keys[best], 2.5)) continue;
            lastRequestBird = bird.Id; requests[(bird.Id, best)] = needsClock + 900; nextRequest = needsClock + 300; return;
        }

        bool SendScheduled(string key, double minimum)
        {
            var last = Array.IndexOf(SaveFile.Species, lastSpeakerSpecies.GetValueOrDefault(key));
            foreach (var bird in birds.Where(available).OrderByDescending(b => hasUnheard(b.Species, key))
                .ThenBy(b => (Array.IndexOf(SaveFile.Species, b.Species) - last - 1 + SaveFile.Species.Length) % SaveFile.Species.Length))
            {
                if (!say(bird, key, minimum)) continue;
                lastSpeakerSpecies[key] = bird.Species;
                nextScheduledAt = now + 30;
                return true;
            }
            return false;
        }
    }

    private static int After(IReadOnlyList<BirdMotion> birds, string? id)
    {
        for (var i = 0; i < birds.Count; i++) if (birds[i].Id == id) return i + 1;
        return 0;
    }

    internal static (string Kind, string Key)? Window(DateTime date)
    {
        var period = date.Hour switch { >= 7 and < 12 => "morning", >= 12 and < 14 => "midday", >= 19 => "evening", _ => null };
        return period is null ? null : (period, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }
}
