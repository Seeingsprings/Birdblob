using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal static class LocalReminderPreview
{
#if BIRDBLOB_REMINDER_PREVIEW
    internal static bool Enabled => true;
#else
    internal static bool Enabled => false;
#endif

    internal static JsonObject SeedProfile() => SaveFile.Parse("""
        {"version":2,"settings":{"birds":["crow","heron","gull","dove","sparrow"],"language":"zh-CN",
         "avoidCaret":true,"foodDropFrequency":"off","shinyDropFrequency":"off"},"collection":[]}
        """);

    internal static async Task<PortableUpdates.Result> CheckAsync(CancellationToken token)
    {
        if (!Enabled || PortableUpdates.StableVersion(WindowsUpdates.BuildVersion) is not { } version)
            return new(PortableUpdates.State.Unavailable);
        try
        {
            await using var stream = new FileStream(Path.Combine(AppContext.BaseDirectory, "reminder-preview-feed.json"),
                FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            return await PortableUpdates.ReadManifestAsync(stream, version, token).ConfigureAwait(false);
        }
        catch (Exception error) when (PortableUpdates.IsFailure(error))
        {
            Trace.WriteLine(error);
            return new(PortableUpdates.State.Unavailable);
        }
    }
}
