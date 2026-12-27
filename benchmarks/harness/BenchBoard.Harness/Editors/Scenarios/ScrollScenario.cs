using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Editors.Scenarios;

/// <summary>Turns the wheel over a long document at a speed no one reads at, and looks at every frame.</summary>
public sealed class ScrollScenario(EditorBrowser browser)
{
    /// <summary>How far the text goes, in pixels: 571 lines of 21, twenty views.</summary>
    public const int Distance = 12_000;

    public const int PixelsPerSecond = 6_000;

    public async Task<ScrollResult> RunAsync(ServedApp editor, EditorFile file)
    {
        try
        {
            var frames = await browser.WithAsync(editor, file, page => page.ScrollAsync(Distance, PixelsPerSecond));
            return new ScrollResult(file.Name, frames.Zip(frames.Skip(1), (one, next) => next.AtMs - one.AtMs).ToArray(),
                frames.Skip(1).Count(frame => frame.IsHole), null);
        }
        catch (Exception error)
        {
            return new ScrollResult(file.Name, [], 0, error.Message);
        }
    }
}
