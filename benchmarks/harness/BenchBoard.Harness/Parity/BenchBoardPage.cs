using BenchBoard.Harness.Measurement;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Parity;

/// <summary>
/// BenchBoard as a person drives it, by the ids every implementation gives its elements: real clicks and
/// real typing, and a read of the DOM that waits until a gesture has stopped changing it.
/// </summary>
public sealed class BenchBoardPage(IPage page, PageScripts scripts)
{
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(250);

    private ILocator Element(string id) => page.Locator($"[id='{id}']");

    private ILocator Field(string id) => page.Locator($"[id='{id}'] input");

    public async Task ClickAsync(string id)
    {
        await Element(id).ClickAsync(new LocatorClickOptions { Timeout = 15_000 });
        await NextFrameAsync();
    }

    public async Task FillAsync(string id, string value)
    {
        await Field(id).FillAsync(value, new LocatorFillOptions { Timeout = 15_000 });
        await NextFrameAsync();
    }

    /// <summary>
    /// A person's next gesture comes a good while after the last one; a script's can come inside the same
    /// frame, before an app has applied the first. The next gesture waits for a frame to be painted.
    /// </summary>
    private Task NextFrameAsync() =>
        page.EvaluateAsync("() => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)))");

    /// <summary>The DOM by id, as lines, once a gesture has stopped changing it.</summary>
    public async Task<IReadOnlyList<string>> ReadSettledAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        var last = await ReadAsync();
        var stableSince = DateTime.UtcNow;
        while (DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);
            var now = await ReadAsync();
            if (now.SequenceEqual(last))
            {
                if (DateTime.UtcNow - stableSince >= Settle) return now;
            }
            else
            {
                last = now;
                stableSince = DateTime.UtcNow;
            }
        }

        throw new TimeoutException("The page kept changing for 20 seconds.");
    }

    private async Task<IReadOnlyList<string>> ReadAsync() =>
        await page.EvaluateAsync<string[]>(scripts.Snapshot);
}
