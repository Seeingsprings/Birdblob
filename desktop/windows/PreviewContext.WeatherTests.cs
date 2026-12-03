using System.Diagnostics;
using System.Text.Json.Nodes;
using Timer = System.Windows.Forms.Timer;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestWeather(string output, Action<bool, string> check, bool live)
    {
        var suite = Path.Combine(output, live ? "weather-live" : "weather");
        Directory.CreateDirectory(suite);
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        var save = SaveFile.Defaults();
        save["settings"]!["language"] = "en";
        save["settings"]!["muted"] = true;
        foreach (var p in save["profiles"]!.AsArray()) p!.AsObject().Remove("welcomePending");
        save[CompanionCalendar.LastWeekday] = "2030-01-01";
        save["greetings"] = new JsonObject { ["morning"] = "2030-01-01", ["evening"] = "2030-01-01" };
        storage.Write(save);
        using var context = new PreviewContext(storage, suite, []);
        try
        {
            context.timer.Stop();
            context.returnPending = false;
            var local = new DateTime(2026, 6, 1, 7, 59, 0);
            context.localClock = () => local;
            foreach (var bird in context.birds) Place(bird, bird.Motion.Position);
            var first = context.birds[0];
            if (live)
            {
                var matches = context.weatherProvider.SearchAsync("北京", "zh-CN", default).GetAwaiter().GetResult();
                var beijing = matches.FirstOrDefault(c => c.Region == "北京市");
                check(beijing is not null && matches.Count >= 2, "Live search returns Beijing and distinct regional results.");
                context.SetWeatherPreference(beijing);
                Wait(context.AskWeatherAsync(first));
                check(first.CurrentSpeech is { } line && line.Contains("北京") && line.Contains("°C"),
                    "A live weather result reaches the actual bird bubble.");
                first.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
                first.SaveSpeechFrame(Path.Combine(suite, "weather-bubble.png"));
                return;
            }

            var searches = 0;
            var forecasts = 0;
            var offline = false;
            var delay = false;
            CancellationToken captured = default;
            using var transport = new HttpClient(new WeatherTests.Handler(async (request, token) =>
            {
                if (request.RequestUri!.Host.StartsWith("geocoding", StringComparison.Ordinal))
                {
                    searches++;
                    return WeatherTests.Json(WeatherTests.CityResults);
                }
                forecasts++;
                if (offline) throw new HttpRequestException("Simulated offline.");
                if (delay)
                {
                    captured = token;
                    await Task.Delay(Timeout.InfiniteTimeSpan, token).ConfigureAwait(false);
                }
                return WeatherTests.Json(WeatherTests.Forecast(63));
            }));
            context.weatherProvider = new OpenMeteoWeather(transport);

            Step(10);
            check(forecasts == 0 && !HasWeatherMenu(), "Without permission there is no automatic request or weather question menu.");
            InSettings(form =>
            {
                var toggle = Descendants(form).OfType<CheckBox>().Single(b => b.Text == "Weather bubbles");
                var field = Descendants(form).OfType<TextBox>().Single(b => b.AccessibleName == "City name");
                var search = FindButton(form, "Search cities");
                var results = Descendants(form).OfType<ComboBox>().Single(b => b.AccessibleName == "Choose a matching city");
                var accept = FindButton(form, "Save settings");
                check(!toggle.Checked && !search.Enabled && searches == 0, "City lookup is opt-in and sends nothing on opening settings.");
                toggle.Checked = true;
                accept.PerformClick();
                check(form.DialogResult == DialogResult.None && !HasWeatherMenu() && searches == 0,
                    "A city must be chosen, and toggling opt-in does not query or save itself.");
                field.Text = "Springfield";
                search.PerformClick();
                WaitUntil(() => results.Items.Count == 2);
                check(results.SelectedIndex < 0 && forecasts == 0 && searches == 1, "Search lists both regions without selecting or forecasting on the user's behalf.");
                results.SelectedIndex = 1;
                accept.PerformClick();
            });
            check(context.SelectedWeatherCity() is { Region: "Illinois" } &&
                WeatherCity.Read(storage.Load()["settings"]!.AsObject()) is { Region: "Illinois" } && HasWeatherMenu(),
                "Saving settings stores precisely the selected city and makes the manual action available.");
            Step();
            check(forecasts == 0, "Automatic weather does not start before 08:00.");
            local = local.AddMinutes(1);
            Step(); Step();
            var speaker = context.birds.Single(b => b.InSpeechChannel(ContextGreetings.Channel(ContextGreetings.Kind.Weather)));
            check(forecasts == 1 && speaker.CurrentSpeech?.Contains("raining") == true, "The daily weather bubble uses the correct simulated condition.");
            speaker.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            speaker.ClearSpeech();
            Step(31);
            check(!context.birds.Any(b => b.Speaking) && forecasts == 1 &&
                ContextGreetings.Seen(storage.Load(), ContextGreetings.Kind.Weather, DateOnly.FromDateTime(local)),
                "Only an actual presentation spends the daytime weather slot, across the whole flock and restarts.");
            local = local.Date.AddHours(20);
            Wait(context.AskWeatherAsync(first));
            check(first.CurrentSpeech?.Contains("raining") == true && forecasts == 1, "Manual weather works after hours and shares a fresh cached reading.");
            first.ClearSpeech();
            context.CancelWeatherActivity(clearCache: true);
            offline = true;
            Wait(context.AskWeatherAsync(first));
            check(first.CurrentSpeech?.Contains("right now") == true && forecasts == 2,
                "An explicit offline question receives a plain answer instead of stale or guessed weather.");
            first.ClearSpeech();
            context.CancelWeatherActivity(clearCache: true);
            context.Settings["bubbles"] = false;
            Wait(context.AskWeatherAsync(first));
            check(forecasts == 2 && !HasWeatherMenu(), "The master bubble setting also prevents weather requests from the bird.");
            context.Settings["bubbles"] = true;
            offline = false; delay = true;
            var pending = context.AskWeatherAsync(first);
            check(forecasts == 3 && captured.CanBeCanceled && first.InSpeechChannel(WeatherQuestion), "An explicit request can be cancelled while pending.");
            InSettings(form =>
            {
                Descendants(form).OfType<CheckBox>().Single(b => b.Text == "Weather bubbles").Checked = false;
                FindButton(form, "Save settings").PerformClick();
            });
            Wait(pending);
            local = local.Date.AddDays(1).AddHours(10);
            Step(60);
            Wait(context.AskWeatherAsync(first));
            check(captured.IsCancellationRequested && forecasts == 3 && !HasWeatherMenu() &&
                !first.InSpeechChannel(WeatherQuestion) && storage.Load()["settings"]![WeatherCity.Key] is null,
                "Turning weather off while a request is running clears the city, cancels the result, and stays offline the next day.");

            bool HasWeatherMenu() => context.BirdMenu(first).Any(choice => choice.Text == "Ask about the weather");
            void Step(double seconds = 2) { context.activeTime += seconds; context.AdvanceCompany(1); }
        }
        finally { context.ExitThread(); }

        static IEnumerable<Control> Descendants(Control root) => root.Controls.Cast<Control>().SelectMany(c => Descendants(c).Prepend(c));
        static Button FindButton(Control root, string title) => Descendants(root).OfType<Button>().Single(b => b.Text == title);

        void Wait(Task task)
        {
            WaitUntil(() => task.IsCompleted);
            task.GetAwaiter().GetResult();
        }

        void WaitUntil(Func<bool> ready)
        {
            var timer = Stopwatch.StartNew();
            while (!ready())
            {
                if (timer.Elapsed.TotalSeconds >= 12) throw new TimeoutException("Weather test did not receive its expected response.");
                Application.DoEvents();
                foreach (var bird in context.birds) bird.Render(context.clock.Elapsed.TotalSeconds);
                Thread.Sleep(5);
            }
        }

        void InSettings(Action<Form> drive)
        {
            using var input = new Timer { Interval = 25 };
            Exception? failure = null;
            var opened = false;
            input.Tick += (_, _) =>
            {
                if (context.settingsPanel is not { } panel) return;
                input.Stop(); opened = true;
                try { drive(panel); }
                catch (Exception error) { failure = error; panel.DialogResult = DialogResult.Cancel; }
            };
            input.Start();
            context.ShowSettings(2);
            if (failure is not null) throw new InvalidOperationException("Weather settings test failed.", failure);
            if (!opened) throw new InvalidOperationException("The weather settings did not open.");
        }
    }
}
