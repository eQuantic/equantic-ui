using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BenchBoard.Data;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Measurement;
using BenchBoard.Harness.Results;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Parity;

/// <summary>
/// The check that runs before anything is measured: the same gestures, driven by the same ids, must leave the
/// three apps with the same DOM at every step. A difference is a benchmark bug, and it fails the run, because
/// a timing of two apps that do different things compares nothing. A step that could not be read fails the run too, as
/// what it is, and so does a request of an app's page that is refused.
/// </summary>
/// <param name="limits">How long the check waits for a page, a run's own limits when they are not said.</param>
public sealed class ParityCheck(BenchBrowser browser, PageScripts scripts, int proxyPort, ParityScript script, ParityLimits? limits = null)
{
    private readonly ParityLimits _limits = limits ?? new ParityLimits();

    public async Task<(ParityResult Result, IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<string>>> Lines)> RunAsync(
        IReadOnlyList<Framework> frameworks)
    {
        var pageErrors = new List<string>();
        var failures = new List<string>();
        var refusals = new List<string>();
        var stopped = new HashSet<string>();
        var logs = new Dictionary<string, BrowserLog>();
        var results = new Dictionary<string, IReadOnlyList<ParityStepResult>>();
        var lines = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>>();
        foreach (var framework in frameworks)
        {
            var steps = new List<ParityStepResult>();
            var full = new List<IReadOnlyList<string>>();
            var log = new StepLog();
            foreach (var segment in script.Segments)
            {
                if (await Drive(framework, segment, steps, full, pageErrors, log) is not { } failure) continue;
                failures.Add($"{framework.Id} at '{log.Step}': {failure}");
                stopped.Add(framework.Id);
            }

            results[framework.Id] = steps;
            lines[framework.Id] = full;
            logs[framework.Id] = log.ToResult();
            refusals.AddRange(Refusals(framework, logs[framework.Id]));
        }

        var differences = new ParityComparison(results, lines, stopped).Differences();
        differences.AddRange(Oracle(frameworks.Where(framework => !stopped.Contains(framework.Id)), lines));
        differences.AddRange(pageErrors);
        return (new ParityResult(results, differences) { Failures = failures, Refusals = refusals, Browser = logs }, lines);
    }

    /// <summary>
    /// Drives one segment, and says why it stopped when a step could not be read. The steps after that one start from what
    /// it should have left, so they are not driven; the next segment starts from a page of its own, and is.
    /// </summary>
    private async Task<string?> Drive(Framework framework, ParitySegment segment, List<ParityStepResult> steps, List<IReadOnlyList<string>> full,
        List<string> pageErrors, StepLog log)
    {
        await using var context = await browser.NewContextAsync();
        await using var measured = await MeasuredPage.OpenAsync(context, NetworkProfile.Unthrottled, scripts, segment.Route, probeIntervalMs: 600);
        var calls = measured.WatchCalls();
        log.Listen(measured, calls);
        log.Step = $"{segment.Name}: the first working click";
        try
        {
            await measured.NavigateAsync(framework.Url(proxyPort, segment.Route.Path));
            await measured.WaitForFirstClickAsync(_limits.FirstClick);
            var page = new BenchBoardPage(measured.Page, scripts, calls, _limits.Answer);
            foreach (var step in segment.Steps)
            {
                log.Step = $"{segment.Name}: {step.Name}";
                await step.Gesture(page);
                var read = await page.ReadSettledAsync();
                steps.Add(new ParityStepResult(log.Step, Digest(read), read.Count, read.Take(30).ToArray()));
                full.Add(read);
            }

            log.Step = $"{segment.Name}: the page's circuit";
            calls.EnsureEveryCircuitIsRead();
        }
        catch (Exception problem) when (problem is UnansweredCallException or UnreadableCircuitException)
        {
            return problem.Message;
        }
        catch (Exception problem) when (problem is TimeoutException or PlaywrightException)
        {
            return OneLine(problem.Message) + StillWaiting(calls);
        }

        foreach (var error in measured.PageErrors) pageErrors.Add($"{framework.Id} {segment.Route.Path}: the page threw '{error.Split('\n')[0]}'");
        return null;
    }

    /// <summary>
    /// What the page asked for and did not get, each under the first step it was refused in. An entry that is no refusal is
    /// left out: the browser says one of a request it gives up as it leaves a page, and a second one of a stylesheet, a
    /// script or a preload it was refused.
    /// </summary>
    private static IEnumerable<string> Refusals(Framework framework, BrowserLog log) => log.FailedRequests
        .Where(request => request.IsRefused)
        .DistinctBy(request => (request.Request, request.Status))
        .Select(request => $"{framework.Id} at '{request.Step}': {request.Request} was {(request.Status is { } status ? $"answered with {status}" : $"refused: {request.Error}")}");

    private static string OneLine(string message) =>
        string.Join(' ', message.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// The call the page has waited for the longest, or nothing. A click that never works and a control that never comes
    /// are often a call with no answer, and the browser's own message says only that time ran out.
    /// </summary>
    private static string StillWaiting(PageCalls calls) => calls.Waiting().MinBy(call => call.Since) is { } call
        ? string.Create(CultureInfo.InvariantCulture, $" The page was still waiting for {call.Call}, after {(DateTimeOffset.UtcNow - call.Since).TotalSeconds:0.0} seconds.")
        : "";

    private static string Digest(IReadOnlyList<string> lines) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));

    /// <summary>
    /// What no framework's agreement with another can show: that they agree on the right thing. The list's
    /// first item is the generator's, and a valid entry's reference is the one the shared record computes.
    /// </summary>
    private static IEnumerable<string> Oracle(IEnumerable<Framework> frameworks, IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<string>>> lines)
    {
        var first = new DataGenerator().Items(100)[0];
        var expectedName = $"item-1-name={first.Name}";
        var reference = Receipt.Of(new FormEntry("Ada Lovelace", "ada@example.com", "36", "London", "United Kingdom",
            "Analytical Engines", "A message that is long enough", true)).Reference;
        var expectedConfirmation = $"confirmation=Thanks Ada Lovelace, your reference is {reference}";
        foreach (var framework in frameworks)
        {
            var all = lines[framework.Id].SelectMany(step => step).ToHashSet();
            if (!all.Contains(expectedName)) yield return $"{framework.Id}: the list never showed '{expectedName}', which the generator's seed gives";
            if (!all.Contains(expectedConfirmation)) yield return $"{framework.Id}: the form never showed '{expectedConfirmation}'";
        }
    }
}
