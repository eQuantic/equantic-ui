using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Editors.Scenarios;

/// <summary>Turns the wheel over a long document at a speed no one reads at, and looks at every frame.</summary>
public sealed class ScrollScenario(EditorBrowser browser)
{
    /// <summary>How far the text goes, in pixels: 706 lines of 17, twenty views.</summary>
    public const int Distance = 12_000;

    /// <summary>How far apart two editors may end, in pixels. An editor that moves its own text rounds every event of the
    /// wheel, and what a pixel of the wheel moves is read from a short turn of it.</summary>
    public const int Tolerance = Distance / 100;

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
