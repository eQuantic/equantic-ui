using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// The latency of each gesture after the page is interactive: a few repetitions that are thrown away, then
/// the measured ones, each from the action to the paint of its result. The gestures run inside the page, so no
/// protocol round trip is in the number, and under the profile's network a Blazor Server gesture pays its trip.
/// </summary>
public sealed class InteractionScenario(BenchBrowser browser, PageScripts scripts, int proxyPort, GestureCatalog catalog, int repetitions)
{
    private const int WarmUp = 3;
    private static readonly TimeSpan GestureTimeout = TimeSpan.FromSeconds(30);

    public async Task<IReadOnlyList<InteractionResult>> RunAsync(Framework framework, NetworkProfile profile)
    {
        var results = new List<InteractionResult>();
        foreach (var group in catalog.Groups)
        {
            results.AddRange(await RunGroupAsync(framework, profile, group));
        }

        return results;
    }

    private async Task<IReadOnlyList<InteractionResult>> RunGroupAsync(Framework framework, NetworkProfile profile, GestureGroup group)
    {
        try
        {
            await using var context = await browser.NewContextAsync();
            await using var measured = await MeasuredPage.OpenAsync(context, profile, scripts.For(group.Route));
            await measured.NavigateAsync(framework.Url(proxyPort, group.Route.Path));
            await measured.WaitForFirstClickAsync(TimeSpan.FromSeconds(180));
            var results = new List<InteractionResult>();
            foreach (var gesture in group.Gestures)
            {
                results.Add(await MeasureAsync(measured, gesture, profile));
            }

            return results;
        }
        catch (Exception error)
        {
            return group.Gestures.Select(gesture => new InteractionResult(gesture.Name, profile.Name, [], error.Message)).ToArray();
        }
    }

    private async Task<InteractionResult> MeasureAsync(MeasuredPage measured, GestureSpec gesture, NetworkProfile profile)
    {
        try
        {
            if (gesture.Setup is not null) await measured.RunGestureAsync(gesture.Setup, 0, GestureTimeout);
            var samples = new List<double>();
            for (var i = 0; i < WarmUp + repetitions; i++)
            {
                foreach (var prepare in gesture.Prepare) await measured.RunGestureAsync(prepare, i, GestureTimeout);
                var elapsed = await measured.RunGestureAsync(gesture.Timed, i, GestureTimeout);
                if (i >= WarmUp) samples.Add(elapsed);
                if (gesture.Restore is not null) await measured.RunGestureAsync(gesture.Restore, i, GestureTimeout);
            }

            return new InteractionResult(gesture.Name, profile.Name, samples, null);
        }
        catch (Exception error)
        {
            return new InteractionResult(gesture.Name, profile.Name, [], error.Message);
        }
    }
}
