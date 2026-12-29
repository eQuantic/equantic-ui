using BenchBoard.Harness.Measurement;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Parity;

/// <summary>
/// BenchBoard as a person drives it, by the ids every implementation gives its elements: real clicks and
/// real typing, and a read of the DOM that waits until a gesture has been answered and has stopped changing it.
/// </summary>
/// <param name="answerLimit">How long a call of the page may go without an answer before the read gives up on it.</param>
public sealed class BenchBoardPage(IPage page, PageScripts scripts, PageCalls calls, TimeSpan answerLimit)
{
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);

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

    /// <summary>
    /// The DOM by id, as lines, once the page has waited for no answer and changed nothing for a moment. Stillness alone
    /// is not the end of a gesture: nothing changes while a call to the server is in flight (#2732).
    /// </summary>
    /// <exception cref="UnansweredCallException">A call went unanswered for longer than it may.</exception>
    public async Task<IReadOnlyList<string>> ReadSettledAsync()
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        var last = await ReadAsync();
        var stableSince = DateTimeOffset.UtcNow;
        while (DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(50);
            var waiting = calls.Waiting().MinBy(call => call.Since);
            if (waiting is not null && DateTimeOffset.UtcNow - waiting.Since is var waited && waited > answerLimit)
                throw new UnansweredCallException(waiting, waited);

            var now = await ReadAsync();
            if (waiting is not null || !now.SequenceEqual(last))
            {
                last = now;
                stableSince = DateTimeOffset.UtcNow;
            }
            else if (DateTimeOffset.UtcNow - stableSince >= Settle)
            {
                return now;
            }
        }

        throw new TimeoutException($"The page kept changing, or calling its server, for {Patience.TotalSeconds:0} seconds.");
    }

    private async Task<IReadOnlyList<string>> ReadAsync() =>
        await page.EvaluateAsync<string[]>(scripts.Snapshot);
}
