using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Editors.Scenarios;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>
/// The report's sections, written once: the Markdown and the JSON are the same rows. In every one of them less is better.
/// </summary>
public sealed class EditorSections
{
    /// <summary>A frame past this missed at least one refresh of a 60 Hz screen: a refresh and a half.</summary>
    public const double LateFrameMs = 25;

    private static readonly Func<Distribution, double?> Median = values => values.Median;
    private static readonly Func<Distribution, double?> P95 = values => values.P95;

    public IReadOnlyList<EditorSection> All { get; } =
    [
        new("Bytes on the wire until a key writes",
            $"Every response the browser downloaded until the first key that wrote, headers included and compressed as the server sent it: the page, its scripts and the file. Cold is with nothing cached, warm is the same page again. On a weak 4G ({NetworkProfile.Weak4G.Description}).",
            [.. Documents(["cold", "warm"], (document, cache) => new EditorRow($"{Name(document)}, {cache}", FigureUnit.Bytes, Opening(document, cache, NetworkProfile.Weak4G, open => open.Bytes), Median))]),
        new("Opening a file on a weak 4G",
            "From the navigation to the frame that drew the file's first line, and to the frame that drew the first key that wrote. A person presses keys from the first moment: the harness does too, every 25 ms.",
            [
                .. Documents(["cold", "warm"], (document, cache) => new EditorRow($"First line: {Name(document)}, {cache}", FigureUnit.Milliseconds, Opening(document, cache, NetworkProfile.Weak4G, open => open.FirstLineMs), Median)),
                .. Documents(["cold", "warm"], (document, cache) => new EditorRow($"First key: {Name(document)}, {cache}", FigureUnit.Milliseconds, Opening(document, cache, NetworkProfile.Weak4G, open => open.FirstKeyMs), Median)),
            ]),
        new("Opening a file with no network in the way",
            "The same, cold, on this machine's own network and with its whole CPU: what is left is the editor's own work.",
            [
                .. Documents(["cold"], (document, cache) => new EditorRow($"First line: {Name(document)}", FigureUnit.Milliseconds, Opening(document, cache, NetworkProfile.Unthrottled, open => open.FirstLineMs), Median)),
                .. Documents(["cold"], (document, cache) => new EditorRow($"First key: {Name(document)}", FigureUnit.Milliseconds, Opening(document, cache, NetworkProfile.Unthrottled, open => open.FirstKeyMs), Median)),
            ]),
        new("Typing in the middle of a file",
            "From the key to the frame that shows it. A frame is 16.7 ms wide and hides what happens inside it, so the main thread's own time per key is beside it, less what the same frames cost with no key.",
            [
                .. EditorRoundRunner.TypedIn.Select(document => new EditorRow($"A key shown, median: {Name(document)}", FigureUnit.Milliseconds, Typing(document, typed => typed.ShownMs), Median)),
                .. EditorRoundRunner.TypedIn.Select(document => new EditorRow($"A key shown, p95: {Name(document)}", FigureUnit.Milliseconds, Typing(document, typed => typed.ShownMs), P95)),
                .. EditorRoundRunner.TypedIn.Select(document => new EditorRow($"The main thread's time per key: {Name(document)}", FigureUnit.Milliseconds, Typing(document, typed => typed.MainThreadMsPerKey), Median)),
            ]),
        new($"Scrolling {Name(EditorRoundRunner.Scrolled)}",
            $"The wheel takes the text {ScrollScenario.Distance:N0} pixels at {ScrollScenario.PixelsPerSecond:N0} a second. One turn of it goes further in one editor than in another, so each is turned as much as takes the three as far, as fast. A late frame took more than {LateFrameMs:0} ms, so it missed a refresh. A hole is a frame with no line of code over some point of the middle of the view.",
            [
                new("A frame, median", FigureUnit.Milliseconds, Scroll(scroll => scroll.FrameMs), Median),
                new("A frame, p95", FigureUnit.Milliseconds, Scroll(scroll => scroll.FrameMs), P95),
                new("Late frames", FigureUnit.Percent, Scroll(scroll => [Share(scroll.FrameMs.Count(took => took > LateFrameMs), scroll.FrameMs.Count)]), Median),
                new("Frames with a hole", FigureUnit.Percent, Scroll(scroll => [Share(scroll.Holes, scroll.FrameMs.Count)]), Median),
            ]),
        new($"Edits that reach many lines, in {Name(EditorRoundRunner.Bulk)}",
            "From the gesture to the frame that shows what it leaves in the view. Each starts from what the one above it left.",
            [.. BulkScenario.Gestures.Select(gesture => new EditorRow(Sentence(gesture), FigureUnit.Milliseconds, Bulk(gesture), Median))]),
        new("Memory",
            $"The page's JS heap after a garbage collection, with {Name(EditorRoundRunner.Kept)}. A worker has a heap of its own, which this does not count, and Monaco's page has one.",
            [.. new[] { EditorHeapScenario.Open, EditorHeapScenario.Closed }.Select(when => new EditorRow(Sentence(when), FigureUnit.Bytes, Heap(when), Median))]),
    ];

    private static string Name(string document) => document switch
    {
        "long-line" => "a line of 9,900 characters",
        "chinese" => "a file in Chinese",
        _ => $"{int.Parse(document):N0} lines",
    };

    private static string Sentence(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static double Share(int some, int all) => all == 0 ? 0 : 100.0 * some / all;

    private static IEnumerable<EditorRow> Documents(string[] caches, Func<string, string, EditorRow> row) =>
        EditorRoundRunner.Opened.SelectMany(document => caches.Select(cache => row(document, cache)));

    private static Func<EditorRound, Samples> Opening(string document, string cache, NetworkProfile profile, Func<OpeningResult, double?> read) => round =>
    {
        var open = round.Openings.Single(open => (open.Document, open.Cache, open.Profile) == (document, cache, profile.Name));
        return open.Error is null ? Samples.Of(read(open), null) : new Samples([], open.Error);
    };

    private static Func<EditorRound, Samples> Typing(string document, Func<TypingResult, IReadOnlyList<double>> read) => round =>
    {
        var typed = round.Typings.Single(typed => typed.Document == document);
        return typed.Error is null ? new Samples(read(typed), null) : new Samples([], typed.Error);
    };

    private static Func<EditorRound, Samples> Scroll(Func<ScrollResult, IReadOnlyList<double>> read) => round =>
    {
        var scroll = round.Scrolls.Single(scroll => scroll.Document == EditorRoundRunner.Scrolled);
        return scroll.Error is null ? new Samples(read(scroll), null) : new Samples([], scroll.Error);
    };

    private static Func<EditorRound, Samples> Bulk(string gesture) => round =>
    {
        var bulk = round.Bulk.Single(bulk => bulk.Gesture == gesture);
        return new Samples(bulk.SamplesMs, bulk.Error);
    };

    private static Func<EditorRound, Samples> Heap(string when) => round =>
    {
        var heap = round.Heaps.Single(heap => heap.Label == when);
        return Samples.Of(heap.Error is null ? heap.UsedBytes : null, heap.Error);
    };
}
