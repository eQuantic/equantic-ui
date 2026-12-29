using System.Diagnostics;
using System.Text.RegularExpressions;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Measurement;
using BenchBoard.Harness.Results;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Editors;

/// <summary>
/// An editor's page with a file open, driven by the browser's own keys and wheel and by the page's own buttons, and watched
/// by <c>Scripts/editor.js</c>, which is the same for the three.
/// </summary>
public sealed class DrivenEditor : IAsyncDisposable
{
    private const string FirstKey = "z";

    /// <summary>How far apart the keys go down, as in a fast word.</summary>
    private static readonly TimeSpan BetweenKeys = TimeSpan.FromMilliseconds(60);

    private static readonly string Watching = PageScripts.Read("editor.js");

    private readonly MeasuredPage _measured;
    private readonly EditorFile _file;
    private readonly EditorLimits _limits;

    private DrivenEditor(MeasuredPage measured, EditorFile file, EditorLimits limits)
    {
        _measured = measured;
        _file = file;
        _limits = limits;
    }

    /// <summary>From the navigation to the frame that drew the file's first line.</summary>
    public double FirstLineMs { get; private set; }

    /// <summary>From the navigation to the frame that drew the first key that wrote.</summary>
    public double FirstKeyMs { get; private set; }

    /// <summary>What crossed the wire until that key.</summary>
    public IReadOnlyList<RequestRecord> Requests { get; private set; } = [];

    /// <summary>What the page threw, uncaught.</summary>
    public IReadOnlyList<string> PageErrors => _measured.PageErrors;

    /// <summary>
    /// Opens a file and types into it from the first moment until a key writes. The page then holds what that wrote, which
    /// <see cref="ClearAsync"/> takes out.
    /// </summary>
    public static async Task<DrivenEditor> OpenAsync(IBrowserContext context, NetworkProfile profile, string url, EditorFile file, EditorLimits limits)
    {
        var opening = $"window.__bbEditor.opening({System.Text.Json.JsonSerializer.Serialize(file.First)})";
        var measured = await MeasuredPage.OpenAsync(context, profile, Watching, opening);
        var editor = new DrivenEditor(measured, file, limits);
        try
        {
            await measured.NavigateAsync(url);
            await editor.UntilAKeyWritesAsync();
            editor.Requests = measured.Wire.Snapshot().Requests;
            return editor;
        }
        catch
        {
            await editor.DisposeAsync();
            throw;
        }
    }

    private async Task UntilAKeyWritesAsync()
    {
        var waited = Stopwatch.StartNew();
        while (true)
        {
            var read = await _measured.Page.EvaluateAsync<double?[]>("() => [window.__bbEditor.firstLine, window.__bbEditor.firstKey]");
            if (read is [{ } line, { } key])
            {
                (FirstLineMs, FirstKeyMs) = (line, key);
                return;
            }

            if (waited.Elapsed > _limits.Opening)
                throw new TimeoutException($"{(read[0] is null ? "The first line was not drawn" : "No key wrote")} in {_limits.Opening.TotalSeconds:0} seconds.");
            await _measured.Page.Keyboard.PressAsync(FirstKey);
            await Task.Delay(25);
        }
    }

    /// <summary>Takes out what the opening typed, so the file is as it came, and finds the element the lines are drawn in.</summary>
    public async Task ClearAsync()
    {
        var written = await _measured.Page.EvaluateAsync<int>("first => window.__bbEditor.leading(first)", _file.First);
        for (var i = 0; i < written; i++) await _measured.Page.Keyboard.PressAsync("Backspace");
        await _measured.Page.EvaluateAsync("([first, other]) => window.__bbEditor.findLayer(first, other)", new[] { _file.First, _file.SecondLandmark });
    }

    /// <summary>
    /// Waits until the main thread has nothing left to do. The three go on reading a long file after they show it, each in its
    /// own way, and a gesture is measured from an editor that is done with the one before.
    /// </summary>
    public async Task UntilItRestsAsync()
    {
        const int Window = 100;
        const double Busy = 0.1;
        var waited = Stopwatch.StartNew();
        for (var quiet = 0; quiet < 3;)
        {
            if (waited.Elapsed > _limits.Rest) throw new TimeoutException($"The editor was still working {_limits.Rest.TotalSeconds:0} seconds later.");
            var before = await _measured.MainThreadMsAsync();
            var window = Stopwatch.StartNew();
            await Task.Delay(Window);
            var worked = await _measured.MainThreadMsAsync() - before;
            quiet = worked < Busy * window.Elapsed.TotalMilliseconds ? quiet + 1 : 0;
        }
    }

    /// <summary>What the page says of its editor.</summary>
    public async Task<EditorState> ReadAsync() =>
        EditorState.Parse(await _measured.Page.EvaluateAsync<string>("() => window.__bbEditor.read()"));

    /// <summary>The lines drawn whole in the view.</summary>
    public async Task<EditorView> ViewAsync()
    {
        var read = await _measured.Page.EvaluateAsync<System.Text.Json.JsonElement>("() => window.__bbEditor.view()");
        return new EditorView(read.GetProperty("height").GetDouble(), read.GetProperty("top").GetDouble(),
            read.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!).ToArray());
    }

    /// <summary>Presses one of the page's buttons and answers how long until the text it leaves was painted.</summary>
    /// <param name="holding">A pattern the drawn text then has, or null.</param>
    /// <param name="without">A pattern it no longer has, or null.</param>
    public async Task<double> PressAsync(string gesture, string? holding, string? without = null)
    {
        await UntilItRestsAsync();
        return await _measured.Page.EvaluateAsync<double>("([id, holding, without, limit]) => window.__bbEditor.press(id, holding, without, limit)",
            new object?[] { gesture, holding, without, (int)_limits.Gesture.TotalMilliseconds });
    }

    public Task ToTheMiddleAsync() => PressAsync("middle", Regex.Escape(_file.MiddleLandmark));

    public Task ToACaretOnAHundredLinesAsync() => PressAsync("carets", Regex.Escape(_file.CaretsLandmark));

    public Task<double> ToTheEndAsync() => PressAsync("end", Regex.Escape(_file.Last));

    /// <summary>Types a text, a key at a time, and times each to the frame that shows it.</summary>
    /// <param name="times">In how many places a key has to be seen: one for each caret in view.</param>
    public async Task<TypedKeys> TypeAsync(string text, int times = 1)
    {
        var page = _measured.Page;
        var keys = text.Select((key, at) => new[] { key.ToString(), text[..(at + 1)] }).ToArray();

        await UntilItRestsAsync();
        // The same frames with no key, which are the watching's own and the editor's blinking caret.
        var rest = TimeSpan.FromMilliseconds(500);
        var before = await _measured.MainThreadMsAsync();
        await page.EvaluateAsync("ms => window.__bbEditor.rest(ms)", (int)rest.TotalMilliseconds);
        var idle = (await _measured.MainThreadMsAsync() - before) / rest.TotalMilliseconds;

        await page.EvaluateAsync("([keys, times, limit]) => { window.__bbEditor.expect(keys, times, limit); }",
            new object[] { keys, times, (int)_limits.Key.TotalMilliseconds });
        before = await _measured.MainThreadMsAsync();
        var typing = Stopwatch.StartNew();
        foreach (var (key, at) in text.Select((key, at) => (key, at)))
        {
            var wait = BetweenKeys * at - typing.Elapsed;
            if (wait > TimeSpan.Zero) await Task.Delay(wait);
            await page.Keyboard.PressAsync(key == ' ' ? "Space" : key.ToString());
        }

        var shown = await page.EvaluateAsync<double[]>("() => window.__bbEditor.typed()");
        var worked = await _measured.MainThreadMsAsync() - before - idle * typing.Elapsed.TotalMilliseconds;
        return new TypedKeys(shown, Math.Max(0, worked) / text.Length);
    }

    /// <summary>
    /// Takes the text a distance up with the wheel and answers the frames from the first that moved to the last. An editor
    /// may go further than another for one turn of the wheel, so short turns there and back first say how far this one
    /// goes, and the turn that is watched takes the three over the same lines, as fast.
    /// </summary>
    public async Task<IReadOnlyList<ScrollFrame>> ScrollAsync(int distance, int pixelsPerSecond)
    {
        const int Trial = 1_050;
        var page = _measured.Page;
        var box = await page.Locator("[id='editor']").BoundingBoxAsync() ?? throw new InvalidOperationException("The editor is not on the page.");
        async Task Wheel(double pixels, double speed)
        {
            await _measured.WheelAsync(box.X + box.Width / 2, box.Y + box.Height / 2, (int)Math.Round(pixels), (int)Math.Round(speed));
            await page.EvaluateAsync("limit => window.__bbEditor.still(limit)", (int)_limits.Gesture.TotalMilliseconds);
        }

        // An editor that moves its own text rounds each event of the wheel, so it comes back to within a line and not to the pixel.
        var height = (await ViewAsync()).LineHeight;
        async Task<double> PerPixelAsync(double pixels, double speed)
        {
            var from = await PositionAsync();
            await Wheel(pixels, speed);
            var went = (await PositionAsync() - from) / Math.Round(pixels);
            if (went <= 0) throw new InvalidOperationException("The wheel turned and no line moved.");
            await Wheel(-pixels, speed);
            var back = await PositionAsync();
            if (Math.Abs(back - from) > height)
                throw new InvalidOperationException($"The wheel turned back and the text did not: it was at {from:0} and is at {back:0}.");
            return went;
        }

        // The second turn goes as fast as the watched one will. What an editor rounds, it rounds once an event, so the
        // slower the wheel the more of the way is rounding: Monaco, which rounds up, ended ten lines of 706 short of the others
        // on what a turn at another speed had said of it.
        var perPixel = await PerPixelAsync(Trial, pixelsPerSecond);
        perPixel = await PerPixelAsync(Trial / perPixel, pixelsPerSecond / perPixel);

        await UntilItRestsAsync();
        await page.EvaluateAsync("height => { window.__bbEditor.startScroll(height); }", height);
        await Wheel(distance / perPixel, pixelsPerSecond / perPixel);
        var read = await page.EvaluateAsync<double[][]>("() => window.__bbEditor.endScroll()");
        var frames = read.Select(frame => new ScrollFrame(frame[0], (int)frame[1], frame[2] == 1)).ToList();
        var first = frames.FindIndex(frame => frame.Moved);
        // The frame before the first that moved is where that one's time starts.
        return frames[Math.Max(0, first - 1)..(frames.FindLastIndex(frame => frame.Moved) + 1)];
    }

    /// <summary>How many pixels of the file are above the view.</summary>
    public async Task<double> PositionAsync()
    {
        var view = await ViewAsync();
        var line = _file.LineOf(view.Texts) ?? throw new InvalidOperationException("The view is on lines the file does not have.");
        return line * view.LineHeight - view.Top;
    }

    /// <summary>Takes the editor off its page.</summary>
    public Task CloseAsync() => _measured.Page.EvaluateAsync("() => window.__bbEditor.click('close')");

    /// <summary>The page's JS heap in use after a garbage collection, in bytes, once the editor has nothing left to do.</summary>
    public async Task<long> HeapUsedAsync()
    {
        await UntilItRestsAsync();
        return await _measured.HeapUsedAsync();
    }

    public Task ScreenshotAsync(string path) => _measured.Page.ScreenshotAsync(new PageScreenshotOptions { Path = path });

    public ValueTask DisposeAsync() => _measured.DisposeAsync();
}
